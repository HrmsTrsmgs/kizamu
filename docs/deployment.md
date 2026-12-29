# Azure共有デモのCI/CD

現在の4画面・2 APIをGitHub ActionsとBicepで構成する。公開デモ向けにSQLiteをAzure Filesへ保存する構成を実装した。Googleログインに使用する既存のWebクライアントIDを4画面と2 APIへ渡す。Azureへの初回配備と両APIのマウントは確認済みである。2026-12-20に、公開デモのBlazorと両APIの各組み合わせで記録1件を開始・終了し、各APIを同じイメージとAzure Files共有で別revisionへ再配備した。旧API停止後、新APIのSQLiteでそれぞれ開始・終了時刻が一致する記録1件を確認した。Nodeでは読み取り専用で照合し、ミリ秒まで一致することを確認した。

## 構成と更新

- PRではnpmのlint・build・testと.NETのbuild・test、Bicepのコンパイルを実行する。コンパイル後、架空のIDによるローカルのスナップショット検証でDBパス・マウント・共有の構造を確認し、再デプロイ前後の共有IDと共有直下のSQLiteファイル名を照合し、マウント設定の条件を検査する。Azureでの動作検証ではない。
- mainへのpushとmainを選んだ手動実行では、検証成功後にAzureへデプロイする。
- GitHub Container Registry（GHCR）へ4種類のイメージをコミットSHAで発行する。匿名で4件のマニフェストを取得できたら、Azureの基盤とContainer Appsを配備する。
- ReactとBlazorの各イメージを二つの画面へ配置する。画面の接続先は環境変数で固定し、APIは各実装につき1サービスとする。
- 画面はHTTPSで公開し、APIのingressは環境内に限定する。画面の `/api` 中継は外部から利用できる。
- 最後に4画面のHTTP応答とAPI healthを確認する。失敗はworkflowの失敗となる。デプロイ全体の自動ロールバックは行わない。

ストレージアカウントはリソースグループIDから決定的に名前を生成し、StorageV2・Standard_LRSを使う。両APIにそれぞれ別のAzure Files SMB共有を用意し、各APIの `/data` にマウントして `kizamu.db` を保存する。4画面はこの共有を使わず、API間でもデータを共有しない。同じリソースグループ・アプリ名・共有を維持する再デプロイで保持する構成であり、リソースグループや共有を削除するとデータも失われる。ファイルのバックアップ・復元は任意で、今回の提供範囲外とする。

通常のデプロイは `azure-demo` Environmentを使用する。同時デプロイは1件に制限し、実行中のデプロイを新しいpushで中断しない。

## 設定ファイル

`infra/azure/demo.json` に配置先のリソース名、リージョン、各アプリのCPU・メモリ・最小レプリカ数を置く。現在のリソース名を指定しているため、既存URLを引き継ぐ。

環境を作り直す場合はこのJSONを変更する。GHCRの名前空間には `githubRepository` の所有者名を小文字にして使う。別のGitHub Environment名を選ぶときは、workflowの `environment` と `concurrency.group` も合わせる。

サブスクリプションID・テナントID・CI用IDと、既存のGoogle OAuth WebクライアントIDはGitHub Environmentの変数として設定する。パスワードや接続文字列をJSONへ書かない。テンプレートはIncrementalモードで配置し、対象グループ内の別リソースを削除しない。

## 初回セットアップ

PowerShell 7、Azure CLI、GitHub CLIを使用する。Azure CLIとGitHub CLIでは対象のサブスクリプションとリポジトリを操作できるアカウントでサインインする。

```powershell
az login
gh auth login
az bicep install --version v0.49.2

# Azure上の構成差分と、設定するGitHubの信頼条件を確認
./scripts/Initialize-AzureDemo.ps1 -Preview

# リソースとCI用の接続を設定
./scripts/Initialize-AzureDemo.ps1
```

初回の実行者には、対象グループの作成・リソース管理・ロール割り当てと、GitHub Environment・変数の設定権限が必要となる。初回セットアップは `Microsoft.Storage` を含む必要なAzureリソースプロバイダーを確認し、未登録なら登録完了まで待つ。既存環境でも永続化の初回デプロイ前に、登録権限のある実行者が初回セットアップを再実行する。`-Preview` は変更を行わず、未登録プロバイダーへの配備プレビューの成功は保証しない。

セットアップでは以下を設定する。

| 対象 | 権限・設定 |
| --- | --- |
| GitHub Actionsの配備ジョブ | `packages: write`。発行ステップの環境変数にのみ `GITHUB_TOKEN` を渡す |
| CI用のマネージドID | 対象リソースグループのContributor |
| CI用IDのフェデレーション | このリポジトリの `azure-demo` EnvironmentのOIDC subject |
| GitHub Environment | mainブランチのみ許可 |
| Environment変数 | `AZURE_CLIENT_ID`、`AZURE_TENANT_ID`、`AZURE_SUBSCRIPTION_ID` |

初回セットアップとは別に、同じGitHub Environmentへ `GOOGLE_CLIENT_ID` を手動で登録する。値には既存のGoogle OAuth WebクライアントIDを使う。Google側の承認済みJavaScript生成元には、`infra/azure/demo.json` の4画面に対応するHTTPSオリジンを登録する。1つのWebクライアントIDには複数のオリジンを登録できる。公開前に実際の4画面URLと登録内容を照合する。[Googleの設定手順](https://developers.google.com/identity/oauth2/web/guides/get-google-api-clientid)

画面のヘッダーに環境固有の注記を表示する場合は、同じGitHub Environmentの変数 `KIZAMU_ENVIRONMENT_NOTICE` に表示するプレーンテキストを設定する。未設定、空文字または空白のみの場合は表示しない。値は次回の画面イメージのビルド時にBlazorとReactへ組み込まれるため、変数の変更だけでは公開済みイメージに反映されない。既存イメージの再利用ではなく、新しいイメージをビルドして配備する。

通常のCI用IDにはロールを付与する権限を与えない。初回セットアップを繰り返しても、同じ対象への同じロールを重複作成しない。既存Environmentに異なるブランチ規則や保護設定がある場合は、上書きする前に停止する。

OIDC subjectはGitHubの現在設定から取得する。所有者・リポジトリIDを含む形式にも対応する。独自にカスタマイズしたsubjectは自動で変更しない。[GitHubのOIDC設定](https://docs.github.com/en/actions/how-tos/secure-your-work/security-harden-deployments/oidc-in-azure)、[subject形式](https://docs.github.com/en/actions/reference/security/oidc)

初回セットアップ後、workflowがmainへ入ると自動デプロイを開始できる。新規環境の6サービスは最初のデプロイで作成される。

## 公開イメージへの切り替え

1. 発行先は `ghcr.io/<owner>/<イメージ名>:<コミットSHA>`。APIは `kizamu-api` と `kizamu-node-api`、画面は `kizamu-web` と `kizamu-react`。公開前に同名パッケージの所有者・既存バージョンと、イメージの内容・履歴を確認する。画面に埋め込むGoogleクライアントIDと環境注記は公開される。秘密情報や個人データを含めない。
2. [GHCRの初回発行](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-container-registry)では新規パッケージは既定で非公開になる。この状態では匿名照合でジョブが停止し、Azureの配備は始まらない。公開を承認した4件だけGitHubの各パッケージの設定からPublicにする。[公開すると非公開には戻せない](https://docs.github.com/en/packages/learn-github-packages/configuring-a-packages-access-control-and-visibility)。
3. 同じSHAで下記の `-UseExistingImages` を実行すれば、再ビルドせずに照合から再開できる。6サービスの実行イメージ、4画面とAPIの疎通、ログイン、両APIの記録保持を確認する。復旧に使えるのは4件が公開済みのタグ。画面に組み込んだGoogleクライアントIDと配備時のIDも合わせる。
4. [Incrementalモード](https://learn.microsoft.com/en-us/azure/azure-resource-manager/templates/deployment-modes)では、以前のAzure Container Registry（ACR）や取得用IDは残る。ACRの費用は切り替えだけでは止まらない。旧revision、ほかの利用先、復旧に必要なイメージを確認し、旧権限・取得用ID・ACRの削除は別途判断する。リソースグループやファイル共有は削除しない。

## 手動デプロイとプレビュー

```powershell
# 現在のイメージを使って構成差分だけを確認
./scripts/Deploy-AzureDemo.ps1 -Preview

# 現在のソースをビルド・登録してデプロイ
./scripts/Deploy-AzureDemo.ps1 -ImageTag <コミットSHA>

# 登録済みのタグを再配置する。過去の版へ戻す場合も使用できる
./scripts/Deploy-AzureDemo.ps1 -ImageTag <登録済みのコミットSHA> -UseExistingImages

# 公開経路を再確認
./scripts/Test-AzureDemo.ps1
```

`-UseExistingImages` は4種類すべてのタグが存在することを先に確認する。現在のソースをそのタグで再ビルドしない。自動化導入前の、実装ごとに異なるタグの組にはこのコマンドをそのまま適用できない。

Windowsのイメージ作成と匿名照合にはWSLのUbuntu内のDockerを使い、`-Distribution` でディストリビューションを変更できる。LinuxではローカルのDockerを直接使う。手動で発行する場合は `GITHUB_ACTOR` と発行権限のある `GITHUB_TOKEN` を実行時に渡す。認証情報を設定ファイルや履歴に残さない。既存イメージの匿名照合は発行用の認証情報を使わない。

プレビューは変更するリソースとプロパティ名を表示し、設定値は表示しない。Azureが参照式を解決できず差を表示する場合があるため、プレビューだけで無変更を保証しない。初回の取り込みでは、画面の中継先が環境内FQDNのHTTPS URLへ揃う。

## ツール

Bicep CLI 0.49.2と公式Actionsを使用する。Actionsは確認したリリースのコミットSHAで固定する。

| Action | バージョン |
| --- | --- |
| actions/checkout | 7.0.1 |
| actions/setup-node | 7.1.0 |
| actions/setup-dotnet | 6.1.0 |
| Azure/login | 3.1.0 |

いずれもMITライセンス。アプリの実行時パッケージは追加しない。CIの.NET SDKは11.0.x、Node.jsは既存確認版24.18.0を使う。

## 現在の制約

全サービスはSingle active revision、最小0・最大1レプリカとし、アクセスがないと0台まで停止できる。ただし更新時に新旧revisionが一時的に並存し得るため、複数クライアント間の相互排他を保証しない。同時書き込みは避ける。

両APIのAzure Files SMBマウントには、サーバーへのバイト範囲ロック要求を送信しない `nobrl` を指定する。[MicrosoftのLinux向けAzure Files手順](https://learn.microsoft.com/en-us/azure/storage/files/storage-how-to-use-files-linux)は単一クライアントの用途でこのオプションを案内している。複数クライアントの同時書き込みでは相互排他を保証できず、SQLiteはネットワークファイルシステム上の同期・ロックの問題によってもデータが破損する恐れがある。この構成とリスクの許容は公開デモに限る。WALはネットワークファイルシステムに対応しない。両バックエンドのローカルで `PRAGMA journal_mode` が `delete` であることは確認済みだが、Azure Files上の安全性を保証するものではない。[SQLiteのネットワーク利用](https://sqlite.org/useovernet.html)、[WALの制約](https://sqlite.org/wal.html)、[Container Appsのストレージマウント](https://learn.microsoft.com/en-us/azure/container-apps/storage-mounts)

Googleログインは、ReactとBlazorの公開用イメージをビルドするときにクライアントIDを含め、両APIには配置時に `GOOGLE_CLIENT_ID` を渡す。IDが未指定または形式不正なら、Azureの変更を始める前にデプロイスクリプトを停止する。公開前にGoogle側の4画面の承認済みJavaScript生成元、公開環境でのログインと利用者別の操作を確認する。ページ・healthの検証だけではログインの動作を保証しない。自分用SQL Server実運用・カスタムドメイン・ポートフォリオのポータルサイトはこの構成の対象外である。
