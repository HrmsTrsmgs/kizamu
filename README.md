# Kizamu

Kizamuは、作業の開始から終了までの時間をブラウザーで記録するアプリです。作業名や分類の入力を挟まずに記録を始められます。

## Windowsで開発を始める

**`開発環境セットアップ/開発環境をセットアップ.cmd` をダブルクリックしてください。** PowerShell 7、VS Code、Git、GitHub CLI（`gh`）、ripgrepを用意します。.NET 11 SDKとNode.jsを用意し、Blazor・ReactとAPIのビルド・テストを確認します。 [手動セットアップ](docs/development-environment.md)

## できること

1. Googleアカウントでログインします。
2. 「未指定」タブで「記録を開始」を押します。
3. 作業が終わったら「記録を終了」を押します。一覧で開始時刻、終了時刻、かかった時間を確認できます。

記録とプロジェクトはログインした利用者ごとに分かれます。既定の保存先はサーバーのメモリで、APIが再起動すると記録とプロジェクトは消えます。両APIでは、[SQLiteファイルを保存先に指定](#sqliteファイルへの保存)すると、再起動した後も使えます。画面でプロジェクトの登録とタブの切り替えはできます。時間の記録と一覧は、現在は「未指定」タブで使えます。

ログイン直後は一覧の読み込みが終わるまで待ってください。認証が切れたときは画面の案内に従ってログインし直します。通信に失敗して最新の状態が確認できないときは、ページを再読み込みしてください。

## 手元で試す

まずBlazorの画面とASP.NET CoreのAPIを組み合わせて起動します。

1. **準備する**。PowerShell 7と.NET 11 SDK（11.0.100以降）、現行の主要ブラウザーが必要です。ソースをクローンし、PowerShellでリポジトリのルートを開きます。
2. **Googleログインを設定する**。[Googleログインのローカル設定](#googleログインのローカル設定)に従い、画面とAPIに同じWebクライアントIDを指定します。
3. **起動する**。画面の設定を済ませ、API用の環境変数を設定した同じPowerShellで次を実行します。

```powershell
./scripts/Check-Blazor.ps1
```

スクリプトは画面とAPIをビルドして起動します。ブラウザーで <http://localhost:5214> を開きます。起動できないときは、ポート5213と5214が空いているか確認してください。確認が終わったらスクリプトを実行した画面でEnterを押すと停止します。

## Googleログインのローカル設定

1. Google CloudでWebアプリケーション用のクライアントIDを用意します。管理者から開発用のIDを受け取ることもできます。新しく作る場合は、[Googleの手順](https://developers.google.com/identity/gsi/web/guides/get-google-api-clientid)に従い、同意画面と「承認済みのJavaScript生成元」を設定します。生成元には `http://localhost` と、使う画面のURL（Blazorは `http://localhost:5214`、Reactは `http://localhost:5173`）を登録します。
2. 画面用の設定ファイルを作成します。`YOUR_GOOGLE_CLIENT_ID` は取得したID全体に置き換えてください。

   - Blazorでは `src/frontends/dotnet/blazor/Kizamu.Frontend.Blazor.Client/wwwroot/appsettings.json` を作成します。

     ```json
     {
       "Google": {
         "ClientId": "YOUR_GOOGLE_CLIENT_ID"
       }
     }
     ```

   - Reactでは `src/frontends/typescript/react/.env.local` を作成します。

     ```dotenv
     VITE_GOOGLE_CLIENT_ID=YOUR_GOOGLE_CLIENT_ID
     ```

3. APIを起動するPowerShellで、画面と同じIDを指定します。

   ```powershell
   $env:GOOGLE_CLIENT_ID = 'YOUR_GOOGLE_CLIENT_ID'
   ```

この環境変数は設定したPowerShellと、そこから起動するプロセスで有効です。新しいPowerShellでAPIを起動するときは再設定してください。画面用の設定ファイルはGitの追跡対象から除外されています。ログインにはWebクライアントIDだけを使います。

## 開発環境で起動する

### Blazor版を手動で起動する

[Googleログイン](#googleログインのローカル設定)を設定してから、リポジトリのルートで次を実行します。画面を配信するサーバーが `/api/` への通信をAPIへ中継します。

```powershell
# API用の環境変数を設定したPowerShellで実行
dotnet restore Kizamu.Blazor.slnx
dotnet run --project src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api --launch-profile http

# 別のPowerShellで実行
dotnet run --project src/frontends/dotnet/blazor/Kizamu.Frontend.Blazor.Server --launch-profile http
```

[画面](http://localhost:5214)を開きます。APIを直接確認する場合は、[稼働確認のURL](http://localhost:5213/api/health)を使えます。

画面を編集しながら確認する場合は、Blazor側の起動コマンドを `dotnet watch --project src/frontends/dotnet/blazor/Kizamu.Frontend.Blazor.Server --launch-profile http` に変えると、対応する変更を保存時に反映できます。

Visual Studio 2026 18.12以降（ASP.NETとWeb開発ワークロード）では `Kizamu.Blazor.slnx` を開き、`Blazor + ASP.NET Core` の共有起動プロファイルを選べます。この場合、`GOOGLE_CLIENT_ID` がVisual Studioを起動した環境でも利用できることを確認してください。VS Codeでは [Kizamu.code-workspace](Kizamu.code-workspace) を開くと全体を参照できます。

### Reactの画面やNodeのAPIを使う

ReactまたはNodeを使う場合はNode.jsとnpmも必要です。確認に使用されたバージョンはNode.js 24.18.0、npm 11.16.0です。リポジトリのルートで `npm ci` を実行し、使う画面とAPIに[Googleログインの設定](#googleログインのローカル設定)を行ってください。

| 使うもの | 起動方法 |
| --- | --- |
| Reactの画面 | APIを起動し、別のPowerShellで `npm run dev` を実行して <http://localhost:5173> を開く |
| NodeのAPI | API用の環境変数を設定したPowerShellで `npm run dev --workspace=kizamu-backend-node` を実行する |
| Reactの画面とASP.NET CoreのAPI | API用の環境変数を設定したPowerShellで `./scripts/Check-React.ps1` を実行する |

ASP.NET CoreとNodeはどちらも既定でポート5213を使います。いずれか一方を起動し、BlazorまたはReactの画面から接続してください。Googleログイン、一覧取得、記録の開始・終了、ログアウトと再ログインは、WindowsのChromeで2種類の画面と2種類のAPIの全4組を確認しています。確認したコードは `1163cd4` です。

## リポジトリ構成

| 場所 | 内容 |
| --- | --- |
| [src/frontends/](src/frontends/) | 言語・実行基盤ごとのクライアント。Blazorは `dotnet/blazor/`、Reactは `typescript/react/` |
| [src/backends/](src/backends/) | ログインした利用者の記録を開始・終了・取得するAPI |
| [src/domains/](src/domains/) | 作業記録の状態と作業時間の計算。ASP.NET CoreとBlazorは.NET版を、NodeとReactはTypeScript版を共用 |
| [src/libraries/web-ui/](src/libraries/web-ui/) | 画面のスタイルとGoogleログインボタンの描画を共用 |
| [tests/](tests/) | 各画面、API、作業記録モデルのテスト |
| [docs/](docs/) | [製品の考え方](docs/concept.md)、[設計上の判断](docs/decisions.md) |

.NETの実装は `Kizamu.<所属>.<技術>.<役割>` の名前で揃えています。たとえば、ASP.NET Coreの記録APIは `Kizamu.Backend.AspNetCore.Api`、Blazorの画面は `Kizamu.Frontend.Blazor.Client`、画面を配信する側は `Kizamu.Frontend.Blazor.Server` です。TypeScriptのパッケージは実装ごとに分け、依存関係のインストールはルートのnpm workspacesで行います。 Nodeバックエンドでは、ESLintがAPI、Application、Infrastructureの間で規則に反する静的importを検出します。

画面と記録APIをつなぐ仕組みは[設計上の判断](docs/decisions.md)にまとめています。記録の開始・終了には認証に加えて、対応ブラウザーが付ける `Sec-Fetch-Site: same-origin` が必要です。配信サーバーを構成する場合は、元のヘッダーを保ったままAPIに中継します。

## HTTP API契約

稼働確認、プロジェクトの一覧・登録、時間記録の一覧・開始・終了の契約は [contracts/openapi.yaml](contracts/openapi.yaml) に定義しています。生成した通信用DTOは、C#ではASP.NET CoreとBlazor、TypeScriptではNodeとReactで共用します。

契約を変更したら、リポジトリのルートで生成用ツールを復元し、DTOを更新します。生成したファイルは [src/api/](src/api/) にあります。

~~~powershell
dotnet tool restore
./scripts/Generate-ApiContracts.ps1
~~~

生成したDTOの契約テストは、ルートで次を実行します。事前に上記のツール復元とDTO生成、およびnpmの依存関係のインストールが必要です。

~~~powershell
node node_modules/typescript/bin/tsc --noEmit --strict --skipLibCheck tests/contracts/typescript/projectResponse.contract.ts
~~~

## ビルドと検証

BlazorとASP.NET Coreを確認する場合は、ルートで次を実行します。.NETのテストは `global.json` で指定されたMicrosoft.Testing.Platformで実行します。

```powershell
dotnet restore Kizamu.Blazor.slnx
dotnet build Kizamu.Blazor.slnx --no-restore
dotnet test --solution Kizamu.Blazor.slnx --no-build --no-restore --filter-not-trait "Category=Integration"
```

`Kizamu.AspNetCore.slnx` ではAPIと作業記録モデルを、`Kizamu.slnx` では全実装を扱えます。React・Node・共有TypeScriptコードも確認する場合は、ルートで次を実行します。

```powershell
npm ci
npm run lint
npm test
npm run build
npm run coverage
```

`npm run coverage` は4つのVitestテスト群を実行し、`.artifacts/coverage/` にNode、共有Domain、React、共通UIのHTMLレポートを出力します。各レポートには対応する製品コードだけが載り、テストから読み込まれなかった実行可能なコードも集計対象です。通常のテストだけを実行する場合は `npm test` を使います。

.NETのカバレッジを出力する例です。

```powershell
dotnet test --project tests/domains/dotnet/Kizamu.Domain.Tests --coverlet --coverlet-output-format cobertura --results-directory TestResults
```

SQLiteファイルを使うテストは通常実行から分けています。.NETでは保存先の結合テストでファイルを開き直した後の記録の復元を、APIの結合テストで別のホストを起動し直した後の記録とプロジェクトの復元を確認します。Nodeでは保存先とAPIの結合テストで、同じSQLiteファイルから作業記録を復元できることを確認します。

```powershell
dotnet test --project tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests --no-build --no-restore --filter-trait "Category=Integration"
dotnet test --project tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests --no-build --no-restore --filter-trait "Category=Integration"
npm run test:integration
```

### SQLiteファイルへの保存

ASP.NET Core APIを起動するPowerShellで、SQLiteの接続文字列を指定します。

```powershell
$env:ConnectionStrings__Kizamu = "Data Source=kizamu.db"
```

Node APIでは、起動するPowerShellでファイルのパスを指定します。

```powershell
$env:KIZAMU_DATABASE_PATH = "kizamu.db"
```

作業記録とプロジェクトがそのSQLiteファイルに保存されます。ファイルがなければ作成します。ASP.NET Coreでは保存先の利用時に未適用のEF Coreマイグレーションを適用し、Nodeでは初回利用時にTypeORMのsynchronizeでスキーマを同期するため、どちらも事前の初期化は不要です。

公開デモ向けに、APIごとのSQLiteファイルをAzure Filesに保存し、同じリソースグループ・アプリ名・共有を維持した再デプロイ後も保持する構成を実装しています。Azureへの初回配備と両APIのマウント、および両APIの再配備後の記録保持を確認済みです。制約とデータ破損のリスクは[配備手順](docs/deployment.md)を参照してください。

以前の版で作成した、マイグレーションの適用履歴がないSQLiteファイルの移行は後日対応します。新しいファイルを指定してください。

## 実装とリリースの方針

最初の製品版はBlazorの画面とASP.NET CoreのAPIを中心に開発しています。画面とAPIは個別にビルド・配備できます。実装の組み合わせや配備先を検討する場合は、[Azure共有デモの配備手順](docs/deployment.md)を参照してください。

### .NETの配布用ファイルを作る

ASP.NET CoreのAPIとBlazorの画面配信サーバーを、それぞれ別のフォルダーに出力します。

```powershell
dotnet publish src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api -c Release -o .artifacts/api-publish
dotnet publish src/frontends/dotnet/blazor/Kizamu.Frontend.Blazor.Server -c Release -o .artifacts/blazor-server-publish
```

Blazor側の出力にはブラウザー用のファイルも含まれます。実行する環境にはASP.NET Core Runtime 11が必要です。APIは `Kizamu.Backend.AspNetCore.Api.dll`、画面配信は `Kizamu.Frontend.Blazor.Server.dll` を、それぞれの出力先で `dotnet` に渡して起動します。

### Dockerでビルド・起動

WindowsではPowerShell 7とWSL 2（Ubuntu）、LinuxではPowerShell 7とDocker EngineおよびComposeを使います。WindowsでUbuntuとDockerの準備が必要な場合は `./scripts/Setup-Wsl.ps1` を実行します。

```powershell
./scripts/Build-Docker.ps1
./scripts/Start-Docker.ps1
```

<http://localhost:5214> で、コンテナが配信するBlazorの画面を開けます。Googleログインを含む記録操作を試す場合は [手元で試す](#手元で試す) を使ってください。コンテナは `./scripts/Stop-Docker.ps1` で停止します。

ReactとNodeのイメージを作る場合は `./scripts/Build-ReactNodeImages.ps1` を使います。両コンテナを一時的に起動して画面配信とAPI中継を確認するには `./scripts/Test-ReactNodeContainers.ps1` を実行します。

## 今後の開発

<details>
<summary>公開ベータ・MVP・MVP後の開発予定</summary>

- **公開ベータ**では、Googleアカウントでログインして、本人のプロジェクト指定・未指定の記録を開始し、進行中の記録を確認して、選んだ記録だけを終了できるようにします。API再起動によるデータ消失を事前に明示すれば、メモリ保存で公開できます。
- **MVP**では、記録とプロジェクトの永続保存、記録の手動追加・修正、後からの分類、プロジェクトの改名・アーカイブ、重複時間の均等按分、Kizamu所定のExcel形式での入出力を予定しています。均等按分は公開ベータの必須条件には含めません。
- **MVP後**は、履歴で選んだ重なりの時間配分を調整する機能を最初の目標とし、Kizamu所定のWord形式での入出力を予定しています。Clockifyへの終了済み記録の送信は、MVP後に検討します。

</details>

各段階の詳しい達成条件、作業項目、開発の進捗は [GitHub Project #1](https://github.com/users/HrmsTrsmgs/projects/1) で確認できます。

[Wordの標準ひな型](src/libraries/data-exchange/templates/KizamuData.docx)と[Excelの標準ひな型](src/libraries/data-exchange/templates/distribution/KizamuData.xlsx)には、作業記録の開始・終了日時とプロジェクト名の欄があります。画面からの入出力は開発中です。

## ライセンス

Kizamuは [MIT License](LICENSE) で公開しています。依存ライブラリには、それぞれのライセンスが適用されます。
