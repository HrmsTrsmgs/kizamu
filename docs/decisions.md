# 仕様・設計判断と継続開発の記録

個人開発で、時間やチャットをまたいでも判断の理由を復元するための記録です。既存の仕様・テストへ参照を置き、重要な理由だけを補います。

## 情報の置き場所

| 情報 | 記録先 |
| --- | --- |
| 製品の目的・概念 | [concept.md](concept.md) |
| MVPの範囲・制約・暫定的な順序 | [roadmap.md](roadmap.md) |
| AIの作業記録の入口 | [ai-notes/README.md](../ai-notes/README.md) |
| 作業単位、着手前の質問 | [実装計画](../ai-notes/mvp-implementation-plan.md) |
| APIや画面の具体的な振る舞い | [既存テスト](../tests/)。説明が必要な仕様だけ既存文書へ補います |
| 重要な判断の理由・採用しなかった案 | このファイル |
| 上記へまだ収まらない未確定の検討事項 | [開発候補](../ai-notes/development-candidates.md)。Skipテストや計画の質問と重複させません |
| 中断・再開のための短い作業状況 | 実装計画の [現在の次作業](../ai-notes/mvp-implementation-plan.md#現在の次作業) |
| 起動方法・現在の実装状況 | [README](../README.md) |

## 軽量な運用

必要な仕様を、その作業へ着手するときに質問します。利用者が何を操作し、何が起きればよいかを先に確かめ、実装方式の提案と区別します。未確定事項が結果を左右するなら、その部分は合意を得てから進めます。

重要な仕様や設計判断が決まった作業単位で、既存の記録を更新します。些細な命名や、テストだけで十分に読める具体例まで判断記録に増やしません。主チャットは中断時に「現在の次作業」を更新し、再開時にGitの状態と照合します。工程担当には既存TDDに従って必要な確定情報だけを渡します。全工程用の仕様書、チャット全文、別の作業台帳は作りません。

記録の状態は次のように区別します。

* **確定**：開発者が合意した仕様・判断。根拠となる指示や文書を添えます。
* **確認済みの事実**：コード、テスト、履歴、実行結果から分かる現状。意図した仕様とは限りません。
* **提案・推測**：AI等による案や解釈。開発者の合意なしに確定へ変えません。
* **未確認**：期待仕様、動作、理由などが確認できていないもの。確認すべき点を示します。

判断は「状態、決めたこと、理由、採用しなかった案と理由、根拠」を短く残します。過去の理由が確認できなければ「理由は未確認」と書き、後付けしません。変更時は旧判断を置き換えたことと理由を残し、現行仕様の正本も更新します。仮の順序・保留・却下を同じ意味で扱いません。

参考としたAWSの説明は [AI-DLCの概要](https://aws.amazon.com/blogs/devops/building-with-ai-dlc-using-amazon-q-developer/) と [作業に合わせた適用範囲](https://awslabs.github.io/aidlc-workflows/guide/workflow-profiles/) です。今回採るのは、対話による仕様の明確化、人による判断、文脈の保存、作業量に応じた手順の調整です。既存の [TDD](ai-instructions/tdd.md) と [工程間の情報境界](ai-instructions/tdd-orchestration.md) を継続し、工程やツール一式の導入は行いません。

## D001：単一リポジトリで実装技術ごとに配置する

* 状態：確定。配置は実装済み。
* 決定：物理配置と命名の正本は [READMEのリポジトリ構成](../README.md#リポジトリ構成)。`src/` と `tests/` を最上位で分け、その下を役割・実装技術で分けます。VSの論理表示とリリース時の組み合わせは別に扱います。
* 理由：同じ製品の別実装を比較・拡張し、組み合わせを管理するためです。各言語の命名習慣を保ちながら、実装の所属と役割を識別できるようにします。
* 採らなかった案：実装ごとのマルチリポジトリは今回不採用。別々のNuGetライブラリ等を独立公開する構成と、同一製品の互換実装を持つ今回の構成を区別するという会話上の判断です。
* 根拠：開発者との配置・命名の議論、`cc48124`、`e89f7cc`、`74549e9`、[Kizamu固有指示](ai-instructions/kizamu.md)。
* 具体化（2026-11-26、開発者との合意）：各業務APIと各フロントエンドを独立したリリース単位とする。片方の実装だけを知る保守担当者や片方だけのフォークを想定し、ブラウザー向けの共通コードは利用する実装を参照しないWeb UIライブラリへ置く。CSSとGoogleログインボタンの描画を共用し、各クライアントの配布物へ取り込む。CSS等の複製は同じ規則の二重保守になるため、共通化を維持する。`shared` という相対的な名前は利用実装が一つになった場合に意味が分かりにくいため、役割名 `web-ui` を採用する。独立したライブラリの公開・バージョン管理は必要性が具体化した時点で判断する。現行の構成は[README](../README.md#リポジトリ構成)に記す。

## D002：MVPの第一実装をASP.NET CoreとBlazorにする

* 状態：確定。既存の記録機能はBlazorへ移植済み。
* 決定：第一実装と別実装の時期は [READMEの実装とリリースの方針](../README.md#実装とリリースの方針) に従います。
* 理由：Blazor版も公開したいという開発者の希望に沿って第一実装を変更し、移植後はMVP機能の追加へ進むためです。
* 採らなかった案：Reactを第一実装のまま進める案は変更しました。当初はReactの追加開発とNode導入をMVP後の検討へ保留しましたが、2026-11-05にNode導入を前倒ししました（D007）。当時は既存Reactの追加機能開発を保留しましたが、後に両実装を組として扱う方針へ更新しました（D008）。
* 根拠：開発者との第一実装変更の議論、`b9e12af`、[ロードマップの現在の到達点](roadmap.md#現在の到達点と当面の順序)。

## D003：画面の状態はDomainで扱い、DTOは通信境界で変換する

* 状態：確定。.NETの共有DomainをBlazorから参照する修正は実装済み。2026-11-06に指示されたNodeとReactのTypeScript Domain共用と不変クラス化も実装・検証済みで、最終差分レビュー待ち。
* 決定：BlazorのAPI呼び出し処理が通信DTOを `TimeRecord` へ変換し、画面はそのDomainモデルを保持します。Domainから通信DTOへの依存は作りません。
* 理由：画面状態を通信形式から分離し、業務モデルとして扱うためです。開発者が画面によるDTOの直接保持を設計上の問題として指摘し、修正を指示しました。
* プロジェクト選択（2026-11-09）：登録一覧と選択APIではDomainの Project を受け渡す。先行した SelectProject(Guid?) 案は、登録された業務対象を表すモデルなしに識別子形式を利用側へ持ち込んでいたため撤回。名前を持つ最小の Project を導入し、SelectProject(Project?) へ変更した。nullは未指定を表し、選択処理自体は未実装。識別子や同名の扱いはこの変更では確定しない。根拠は開発者の設計修正指示とProjectTests、ViewModelテスト。
* 採らなかった案：画面でDTOをそのまま状態として保持し続ける案は不採用。INPC・INCCの採用やモデルの同一性管理は、この修正で確定したことには含めません。
* TypeScriptの共有（2026-11-06）：`src/domains/typescript/` のモデルと必要な処理をNodeとReactの両方から利用します。React内だけにDomainを置く今回の整理は、共有化まで含めるよう開発者が変更を指示しました。C#側と同じく、実行環境に依存しない業務モデルを共用するためです。当初はHTMLの `datetime` 属性に使う元表記をReact側に保持しました。`da16155` 以降は、受信したISO表記をReact側に保持し、HTMLの `datetime` 属性はDomainの日時点から生成します。HTTP DTOやHTML固有の情報は共有Domainへ持ち込みません。
* 共有化に伴う依存（2026-11-06承認）：既存の `temporal-polyfill 1.0.2`（MIT）を共有DomainとNodeの実行時にも利用します。日時APIを自作せず既存のライブラリを共通利用するための追加先変更です。Node配布物とlockfileの依存構成が変わりますが、新しい種類・バージョンの外部ライブラリは増やしません。
* TypeScriptモデルの形式（2026-11-06指示）：共有 `TimeRecord` は不変クラスとし、記録のデータと開始・終了操作を一つにまとめます。終了操作は元の記録を変更せず新しいインスタンスを返します。現在すでにある業務概念をまとめ、C#側との対応を追いやすくするためです。先行した「Readonlyの型＋独立した開始・終了関数」も有効な形式ですが、今回はC#との対応を優先して変更します。Reactの関数コンポーネント推奨を、Domainのクラスまで避ける理由とはしません。DTOは型定義、画面状態はフック／Reducer、通信サービスはオブジェクトとし、この時点では独立した期間計算を純粋関数のまま維持しました。
* 経過時間（2026-11-20変更）：終了済みなら終了時刻、記録中なら指定した基準時刻までを計る判断は記録自身に属するため、C#・TypeScriptとも `TimeRecord` の `DurationAt`／`durationAt` にまとめます。現在時刻の取得と画面への書式設定は表示側が担います。
* 根拠：開発者の修正指示、`d2adae0`、[TimeRecordApiTests](../tests/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure.Tests/TimeRecords/TimeRecordApiClientTests.cs)、[TimeRecordTests](../tests/domains/dotnet/Kizamu.Domain.Tests/TimeRecordTests.cs)。

## D004：Clockifyへは終了済み記録だけを送る

* 状態：MVP方針として確定。連携機能は未実装。
* 決定：対象範囲はロードマップの [Clockify連携](roadmap.md#ステップ7-clockify連携) を参照します。
* 理由：実行中の記録を送ると、Clockify側でも終了操作を求める使い方になり得るためです。Kizamu側の操作で完結できる範囲から始めます。
* 採らなかった案：実行中記録の送信、Clockifyからの取り込み、時間按分はMVPで扱いません。将来の連携範囲は保留であり、恒久的な却下ではありません。
* 根拠：開発者とのClockify送信対象の議論、[ロードマップのClockify連携](roadmap.md#ステップ7-clockify連携)。

## D005：MVPの作業種別はプロジェクトの違いで区別する

* 状態：MVP方針として確定。プロジェクト登録と複数同時記録は未実装。
* 決定：プロジェクト未指定も一つの作業種別とし、同じ種別の同時進行は一件とします。仕様の正本は [記録操作](concept.md#記録操作) です。
* 理由：作業ノードを含めないMVPで、後に導入する作業の概念と矛盾しない識別を行うためです。同一作業の複数同時開始は、具体的なユースケースが挙がらずUI設計も複雑になるとして見送りました。
* 採らなかった案：同じプロジェクト内の異なる作業の識別を、作業自体の概念より先に導入する案は不採用。作業ツリーはMVP後へ保留します。
* 根拠：開発者とのMVPの作業種別・同時記録の議論、[ロードマップ](roadmap.md)。

## D006：継続開発のための軽量AI-DLC運用

* 状態：確定。記録構成と初期記録は開発者のレビュー承認済み。
* 決定：仕様とテストの既存の記録先を維持し、この判断記録と既存TDDで予定していた開発候補を補います。作業状況は実装計画の「現在の次作業」に集約します。
* 配置の更新（2026-11-05）：AIの作業計画・引継ぎと未確定候補は `ai-notes/`、人間向けの仕様・開発文書と長期の判断理由は `docs/`、作業指示は `docs/ai-instructions/` に分けます。記録の用途を区別するための保管方針変更です。作業中のため旧配置を維持する扱いは、開発者から作業終了と移動開始の指示を受けて終了しました（保留条件の削除：`d641fb8`）。文書を複製せず移動し、記録先一覧と参照元を同時に更新します。
* 理由：断続的な個人OSS開発で、過去の理由と次の着手点を復元する負担を減らすためです。
* 採らない案：全工程用の成果物、判断ごとの別ファイル、チャット全文の保存、導入を理由とするコードのリファクタリングは、今回の目的に対して負担が大きいため追加しません。
* 根拠：開発者の軽量AI-DLC導入依頼、既存のTDDと開発文書。

## D007：フロントの配信・中継と業務APIを独立したサーバーにする

* 確認日・状態：2026-11-05、確定。
* 決定：Node導入を前倒しし、その前に.NETのサーバーを分離します。Blazor Serverが画面配信とYARPによる `/api/...` の中継を担い、ASP.NET Coreの業務APIはフロントを参照・配信・起動しません。APIの接続先はフロント側の設定で選びます。Reactも同じ責務分担としますが、公開用の配信・中継サーバーは未実装です。
* 理由：フロントとバックをソース上だけでなく起動・配備単位として独立させ、Blazor/ReactとASP.NET/Nodeを組み合わせるためです。ブラウザーから見える接続先は一つに保ちます。
* 変更した旧方針：業務APIへBlazorの静的配信を同梱する構成、およびSSR・Autoを採用するまでフロント用サーバーを作らない方針を置き換えます。SSR・Auto自体を採用したわけではありません。
* 採らなかった案：Nodeの業務APIへ静的配信を追加する案は責務分離に反するため撤回。ブラウザーから別URLのAPIへ直接接続してCORSを設定する案も比較しましたが、クライアント側の接続先を固定し、中継先の切替をサーバー側へ閉じ込める方式を選びました。
* 依存：新Blazor Serverに `Yarp.ReverseProxy 2.3.0`（Microsoft提供、MIT）を追加することを了承済み。別のプロキシ専用プロセスを増やさず、フロント用Server内で利用します。
* Node側の依存：`kizamu-backend-node` に `fastify 5.12.8`（MIT）を追加することを了承済み。既存のTypeScript・Vitest基盤とFastifyのHTTPテスト機能を利用します。静的配信の `@fastify/static` は追加していません。
* 根拠：開発者とのサーバー独立性・CORS・リバースプロキシの比較と、.NET側の分離を先に行う指示。[YARP公式説明](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/yarp/getting-started?view=aspnetcore-10.0)。

## D008：ViewModelと通信サービスを分け、内側の仕様を直接テストする

* 確認日・状態：2026-11-05、方針は確定。適用は小さな確認単位で進め、実装済みの範囲は [現在の次作業](../ai-notes/mvp-implementation-plan.md#現在の次作業) を参照します。
* 決定：ASP.NET・Node・Blazor・React全体を対象に、変更理由に応じた責務分離を進めます。特にViewModelと通信サービスを分け、画面状態・操作のテストがHTMLやHTTPに依存しない境界を作ります。通信DTOは境界内で変換し、内側へ持ち込みません。仕様はできるだけ責務範囲の狭いテストに集約し、画面・HTTP固有の振る舞いと代表的な接続は確認します。モック等の準備でテストの可読性を損なわず、既存仕様の検証を失わないようにします。
* 理由：開発者は、HTTP通信を含むテストとHTMLに依存するテストでは、仕様以外の準備・検証が増えて可読性が落ちると指摘しました。できるだけ多くを責務範囲の狭いテストで確認し、不要な結合を避けるため、細かくレイヤーを分けます。ただしモックの多用により可読性が落ちては本末転倒です。
* 具体化（2026-11-09、開発者指示で確定）：可読性を保てる最小の結合でテストし、独立した仕様の混在を避ける。ViewModel導入時に状態仕様を内側へ移すこと、初期処理は準備内容が読み取れる場合に共通化すること、SkipもAPI設計と実行可能な本体・期待値を備えてから完成扱いにすることを共通規則へ明記する。画面側に重複テストを残して件数を増やす進め方、名前だけの空Skipをテスト済みのように扱う進め方は採らない。Kizamuでの責務の配置は [固有指示](ai-instructions/kizamu.md#domain画面テストの責務)、現在の実装状況は [現在の次作業](../ai-notes/mvp-implementation-plan.md#現在の次作業) を参照する。
* プロジェクト分割：開発者は、依存方向を守るためにプロジェクト単位で分離する利点を挙げ、必要に応じて自動テストや別ツールによる検証も検討する方針を示しました。Blazorでは画面、Presentation、HTTPを分離しました（`9c58bda`）。ASP.NETでは既存のApi／Application／Infrastructureと共用Domainを維持し、内側の仕様テストと参照検査を整理しました（`8b523fd`）。検査できる範囲はREADMEを参照します。
* Reactへの適用指示（2026-11-06）：責務はC#側へなるべく揃えつつ、Reactに推奨されない部分は実装形式を変えてよいと開発者が指示しました。役割を揃えることと、クラス・DI基盤・プロジェクト数をそのまま移植することを区別します。具体的な分割と実装形式は各差分でレビューします。
* Reactの実装形式（差分レビュー待ち）：状態と操作はカスタムフックと純粋なReducerに分け、Reactの状態更新へ自然につなぎ、ロジックをHTMLなしで確認できる形にしました。クラス型ViewModelやDIコンテナは追加しません。参照した公式説明は [カスタムフック](https://react.dev/learn/reusing-logic-with-custom-hooks) と [Reducerの純粋性・単独テスト](https://react.dev/learn/extracting-state-logic-into-a-reducer) です。React内の責務境界は既存ESLintで検査します。DomainをNodeと共用するパッケージ分離はD003を参照します。
* Nodeへの適用（2026-11-08、PR #7を先行ブランチへマージ済み）：開発者のレイヤー分離指示により、HTTPをApi、記録操作と依存契約をApplication、状態保持・実時刻・ID生成をInfrastructureへ分けました。終了対象の選択をHTTPなしでテストするためです。既存のnpmパッケージ内でモジュールを分け、共有Domainと既存の起動入口を利用しています。構成と検証範囲は [README](../README.md#リポジトリ構成) を参照します。
* 対応実装の修正方針（2026-11-08、確定）：バックエンドはASP.NET CoreとNode、フロントエンドはBlazorとReactを組として確認します。片方を先に進めた場合の再開順序は [Kizamu作業指示](ai-instructions/kizamu.md#開発環境と文書) に従います。修正が一方だけで完了扱いになることを避けるための開発者指示です。
* 採らなかった案：小規模であることだけを理由にViewModelや通信サービスの分離を保留する案は採りません。一方、資料の区分を各実装へ一律に揃えたり、現在の責務がない空の層や別プロジェクトを増やす方針ではありません。
* 根拠：開発者の全実装を対象とする指示と、ViewModel・通信サービスの分離指示。[AI駆動TDD原稿の第3章](https://github.com/HrmsTrsmgs/study-materials/blob/main/AI%E9%A7%86%E5%8B%95TDD/%E5%85%A8%E6%96%87%E6%9C%80%E6%96%B0%E7%89%88.md)（2026-11-05確認）は責務の区分とプロジェクト分割を区別しています。

## D009：終了対象をIDで取得し、再終了では終了時刻を更新する

* 確認日・状態：2026-11-08、方針確定。ASP.NETのID検索はa4f0ce3に保存済み。Nodeの再終了テストはb991f90に保存済み。
* 決定：Webから受け取ったIDでApplicationが保存済みの記録を取得し、Domainの記録オブジェクトを終了します。終了済み記録への再要求では終了時刻を更新し、他の記録は変更しません。
* 理由：内部では記録オブジェクトを中心に扱い、両バックエンドの対象の取得方法を揃えるという開発者の指示によります。再終了の扱いも、開発者がNodeの現行動作へ揃える方針を選択しました。
* 検討した別案：最初の終了時刻を保持する案も確認しました。開発者は再要求時の時刻で更新する案を選択しました。
* 根拠：開発者のASP.NETをNodeへ揃える指示と、再終了時刻の選択回答。確定仕様は [ロードマップ](roadmap.md#ステップ1-プロジェクト単位の複数同時記録)、実装の確認は両バックエンドのApplication単体テストを参照します。

2026-11-20に、開発者は対象が見つからない終了要求を異常系として扱う方針を選びました。値なしを返す案も検討しました。終了操作を完了できなかったことを明示するため、両バックエンドのApplicationは専用例外で通知します。HTTPでは対象不在を既存の不明IDと同じ404に変換します。両バックエンドのApplicationとHTTPのテストで確認しました。

## D010：画面用の更新APIはFetch Metadataで同一オリジンを検証する

* 確認日・状態：2026-11-11、方針とGreen差分を開発者が了承。
* 決定：D007の同一オリジン構成を維持し、ASP.NET CoreとNodeの開始・終了APIは `Sec-Fetch-Site: same-origin` の要求だけを操作前に許可します。他の値や欠落は403で拒否します。GETの一覧とhealthは対象外です。公開時はHTTPS、ローカル開発はlocalhost、利用環境はFetch Metadata対応の現行主要ブラウザーを前提とします。
* 理由：APIの接続先変更を中継設定へ閉じ込め、画面の公開URLをAPI側の許可リストへ同期する依存と、UIが独自ヘッダーを付ける通信契約を増やさないためです。CORSの許可設定とは独立して、HTTP境界で更新を拒否します。
* 中継との契約：元のFetch Metadataを保持し、追加・書き換えずに転送します。情報が失われた場合も更新を拒否します。この契約を満たす必要はありますが、特定のプロキシ製品やバックエンド実装を相互参照しません。これはブラウザー経由の更新制約であり、認証を実装したことにはなりません。
* 検討した別案：ブラウザーからAPIへ直接接続してCORSを許可する案は、画面専用APIという今回の前提に対し、APIの外向き接続先と画面の許可オリジンの対応管理が増えます。Origin照合は画面URLをAPI設定へ持たせる必要があります。独自ヘッダー方式はUIとAPIの通信契約が増え、中継側のCORS許可にも防御が依存するため、今回は採用しません。
* 根拠：開発者の同一オリジン構成とFetch Metadata検証への実装指示。[OWASPのFetch Metadata対策](https://cheatsheetseries.owasp.org/cheatsheets/Cross-Site_Request_Forgery_Prevention_Cheat_Sheet.html#fetch-metadata-headers)、[MDNのSec-Fetch-Siteの説明](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Sec-Fetch-Site)。動作仕様は [ASP.NET Coreの開始APIテスト](../tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/Endpoints/TimeRecords/StartTimeRecordEndpointTests.cs#L54) と [ASP.NET Coreの終了APIテスト](../tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/Endpoints/TimeRecords/EndTimeRecordEndpointTests.cs#L81) と [Nodeの開始APIテスト](../tests/backends/node/api/timeRecords/startTimeRecordEndpoint.test.ts#L35) と [Nodeの終了APIテスト](../tests/backends/node/api/timeRecords/endTimeRecordEndpoint.test.ts#L53) で確認します。

## D011：画面テストにMoqを使用する

* 確認日・状態：2026-11-11、開発者が導入を指示。差分はレビュー待ち。
* 決定：Blazor Client.TestsにMoq 4.21.0（BSD-3-Clause）を追加し、画面向けViewModelの代役と呼び出し検証に使用します。
* 理由：画面とViewModelの境界で操作の委譲を確認し、呼び出し回数を記録する代役の自作を避けるためです。
* 影響：テストプロジェクトの復元・ビルドにMoqと推移依存のCastle.Coreが加わります。製品の実行時依存や配布物には追加しません。
* 検討した別案：呼び出し回数を持つ手書き代役は今回作成しましたが、開発者の指示によりMoqへ置き換えました。
* 根拠：開発者の導入指示、[NuGetのMoq 4.21.0](https://www.nuget.org/packages/Moq/4.21.0)。

## D012：記録操作の結果が未確認なら一覧の再取得で復旧する

* 確認日・状態：2026-11-11、開発者が実装差分のコミットと次工程への進行を了承。初回一覧の遅延応答で未確認状態が解除される指摘は、2026-11-12に修正し差分レビュー待ち。
* 方針：開始・終了の通信失敗を知らせて一覧を再取得することは、開発者が選択済みです。その再取得も失敗した場合は、最後に確認した一覧を残し、最新状態が未確認であることと再取得操作を表示します。
* 実装での具体化：未確認の間は開始・終了をViewModel／hookで抑止します。手動の再取得に成功したら一覧と終了対象を更新して操作を戻し、再失敗したら未確認の状態を維持して再試行できるようにします。再取得中の追加操作も抑止します。再取得した一覧で既知の記録が終了済みと確認できたら、別のタブに切り替えていても元のタブの終了対象から解除します。BlazorとReactを組として対応します。
* 理由：通信失敗だけではサーバーで操作が完了したか判断できません。古い状態のまま開始・終了を繰り返すことを避け、一覧の取得で現在の状態を確認してから操作を再開するためです。
* 比較した案：古い一覧を表示したまま開始・終了も許可する案に対し、今回は状態を確認するまで操作を止める実装方針としました。初回読み込み失敗の扱いや自動リトライは、この変更の対象にしません。
* 根拠：開発者による「失敗を知らせて一覧を再取得する」の選択回答と、今回の復旧対応を進める指示。振る舞いは [Blazor ViewModelのテスト](../tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/TimeRecords/TimeRecorderViewModelTests.cs) と [Reactの要求と復旧のテスト](../tests/frontends/react/presentation/timeRecords/timeRecorderViewModel.test.ts)、[フックとの接続テスト](../tests/frontends/react/presentation/timeRecords/useTimeRecorder.test.ts)、表示と委譲は両画面のテストを参照します。

## D013：公開サービス向けユーザー管理をMVPで優先する

* 確認日・状態：2026-11-12、公開形態と優先順位は確定。当面のベータ版の認証方針はD014で具体化した。保存方式は別途検討。検証ライブラリの採用・追加はD014で了承済み。
* 決定：誰でも登録できるWebサービスとして公開し、ユーザー管理を残るMVP機能より先に進める。MVPの範囲は [ロードマップ](roadmap.md#優先工程u-登録認証と利用者ごとのデータ分離)、作業分割と未決事項は [実装計画](../ai-notes/mvp-implementation-plan.md#優先工程u-公開サービス向けのユーザー管理) を参照する。
* 理由：開発者から公開に向けてユーザー管理を早める指示があり、公開形態への回答で「誰でも登録できるWebサービス」が選ばれたため。
* 変更した旧方針：単一利用者のローカル利用をMVPとし、認証・利用者ごとのデータ分離をMVP後に置く順序を変更する。認証製品、依存パッケージ、サーバーの配備先を採用した判断ではない。
* 根拠：開発者のユーザー管理優先・計画作成の指示と公開形態への回答。この判断時点では記録は両業務APIの共有メモリにあり、認証と所有者は未実装だった。現在の認証境界はD014を参照。

## D014：ベータ版はGoogleのIDトークンで本人を識別する

* 確認日・状態：2026-11-12、当面の認証方針とログアウトの制約、検証ライブラリの採用・追加を開発者が了承。両バックエンドのトークン検証器はGreen完了、開発者が差分のコミットを了承。その後、両画面と両記録APIへの認証接続、メモリ内の記録の所有者別分離を実装した。実機で確認した組み合わせは [README](../README.md) を参照。永続化の方式は別途検討。
* 決定：利用者向けの範囲は [ロードマップの優先工程U](roadmap.md#優先工程u-登録認証と利用者ごとのデータ分離) を参照する。Googleで本人を識別し、各自の記録を分離する最小構成から始める。Kizamuで氏名・メールアドレス・パスワードを管理する機能は設けない。
* 2026-11-25、両業務APIで、利用者を指定すると本人の作業記録を操作できる形にした。当初Applicationに置いた `User` は、作業記録を持つ人を表すため、両言語のDomainに置く。GoogleのIDトークンから本人を特定する処理は認証側が担う。これにより開始・終了・一覧取得のたびに識別子を渡す必要がなくなり、HTTPを通さずに利用者間の記録の分離を確認できる。 [ASP.NET Coreの記録操作](../src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordOperations.cs) · [Nodeの記録操作](../src/backends/node/application/timeRecordOperations.ts)
* 2026-11-25、Applicationの型名がDomainモデルやコレクションと紛らわしい場合に、実際の役割を示す接尾辞を使う方針を開発者が了承した。旧名 `TimeRecords` は作業記録のコレクションに読め、C#では同名の名前空間と区別するために型エイリアスが必要だった。開始・終了・一覧取得を担う型を両業務APIで `TimeRecordOperations` に改名した。 [Kizamuの命名規約](ai-instructions/kizamu.md#domain画面テストの責務)
* 認証境界：画面で得たGoogleのIDトークンをメモリに保持し、API要求ごとに中継を通して送る。両業務APIが署名・発行元・対象アプリ・期限を検証して本人を特定する。サーバー側に利用者ごとのセッション状態は保存しない。所有者には検証済みの識別情報を使い、画面からの利用者IDだけを信用しない。識別子と業務データの保存形式は別途決める。
* 依存（追加了承済み）：.NET Infrastructureへ `Google.Apis.Auth 1.78.0`、Nodeバックエンドへ `google-auth-library 11.3.4`（ともにApache-2.0）を実行時依存として追加する。Google公式の検証処理を使用するため。推移依存が配布物へ加わり、公開鍵の取得・更新には外部通信を使う。開発者はこの影響の提示後に追加を了承した。
* 今回の作業範囲：開発者の指示により、認証・利用者別分離は既存のメモリ構成のまま進める。永続ディスクを使えることは確認したが、保存方式の決定やDB導入の了承ではない。永続化は別途検討する。AIが先行して提案したSQLiteの選定は、今回の認証作業の前提から外す。
* ログアウトの境界：画面のトークンを消去して認証が必要な操作を止める。既にコピーされた有効なトークンは期限まで受け付け得る。サーバー側での即時失効を保証する従来のU2案は、このベータ版の範囲から外す。
* 理由：仮機能として実装を簡単にし、独自のユーザー情報管理を避け、本人識別と利用者ごとの記録分離を優先したいという開発者の指示による。ログイン維持の利便性より実装の簡単さを優先する。
* 検討した別案：サーバー側セッションとCookieによるログイン管理、Firebase Authentication等を介する方式も比較した。当面はトークンの失効管理や別の利用者管理サービスを増やさず、上記の制約を受け入れる方式を選んだ。将来の変更を禁止する判断ではない。
* 根拠：開発者のGoogleのみ・初回ログインで利用開始・ユーザー情報管理を避ける指示と、画面メモリ保持／即時失効なしの提案への了承。[GoogleのIDトークン検証手順](https://developers.google.com/identity/gsi/web/guides/verify-google-id-token) は署名・発行元・対象・期限の検証と、本人識別へのsubの利用を案内している。

## D015：一覧に補う記録は開始した順に追加する

* 確認日・状態：2026-11-24、開発者から両実装で揃える順序の選択を委ねられ、Blazorの既存動作を採用してReactに反映した。
* 決定：一覧取得中の更新を合成するとき、応答に含まれない記録は、各IDが更新に最初に現れた順に最新値を一件ずつ末尾へ追加する。A開始、B開始、A終了の順なら、Aの終了済み記録、Bの未終了記録の順になる。応答に含まれる記録は応答順で表示し、同じIDの取得中の更新を値に反映する。
* 理由：記録を開始したときの並びを保ち、終了の更新後も同じ位置で記録を追えるようにする。Reactが採っていた最終更新順では、この場合に終了したAがBの後ろに移動する。
* 根拠：開発者の順序統一の指示と、[BlazorのViewModelテスト](../tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/TimeRecords/TimeRecorderViewModelTests.cs#L898)、[ReactのReducerテスト](../tests/frontends/react/presentation/timeRecords/timeRecorderViewState.test.ts#L217)。

## D016：ASP.NET Coreの作業記録の応答変換にMapperlyを使う

* 2026-11-24に導入を決定し、ASP.NET Core APIで開始・終了・一覧のユースケース結果をHTTP応答用のDTOへ変換する処理に適用した。
* DTOのコンストラクターに同じ項目の転記を書く案と比較した。同名項目の対応付けをビルド時に生成し、対応が見つからない項目をビルド時の診断で追えるようにする。開始応答の終了時刻は `null` を明示する。 [変換の宣言](../src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api/Endpoints/TimeRecords/TimeRecordResponseMapper.cs)
* `Riok.Mapperly` 4.3.1（Apache-2.0）をASP.NET CoreのAPI・ApplicationとBlazorのInfrastructureのビルド時依存にする。両アプリのRelease公開物でMapperlyの実行時依存がゼロであることを確認した。 [パッケージ](https://www.nuget.org/packages/Riok.Mapperly/4.3.1) · [公式の導入手順](https://mapperly.riok.app/docs/getting-started/installation/)
* 応答の値と開始応答の `endedAt: null` は既存のHTTPテストで確認した。 [開始APIのテスト](../tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/Endpoints/TimeRecords/StartTimeRecordEndpointTests.cs)
* コンストラクター呼び出しを毎回書く費用と、共通項目の変更時に見直す箇所を減らすため、同じ方針をApplicationの開始・終了・一覧の結果と、BlazorでのHTTP応答からの記録復元にも適用した。開始結果は識別子と開始時刻を持ち、終了結果は操作で確定した終了時刻を受け取る。 [Applicationの変換](../src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordResultMapper.cs) · [Blazorの変換](../src/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure/TimeRecords/TimeRecordResponseMapper.cs)

## D017：Nodeの作業記録の応答変換にTypeSugarを使う

* 2026-11-24、開始・終了・一覧APIの応答変換をAutoMapperからTypeSugarへ移す。返す項目は `TimeRecordResponse` で定義し、同名の `id` の転記を生成する。日時のミリ秒3桁の書式と、進行中の終了時刻を `null` にする規則は `compute` で指定する。 [応答変換](../src/backends/node/api/timeRecords/timeRecordResponse.ts)
* AutoMapperを試した `c9ef993` では、モデル名と同名項目の対応を個別に登録していた。TypeSugarはコンパイラーが持つ型から対応を生成するため、応答の型と固有の変換規則を読めばよい。 `@typesugar/mapper` と `@typesugar/transformer` の0.1.1（MIT）をNodeの開発依存として固定する。 [対応付けの公式例](https://www.npmjs.com/package/@typesugar/mapper) · [Nodeの依存定義](../src/backends/node/package.json)
* Vitestで変換を別に行う試行では応答の識別子が欠けた。HTTPテストは既存の `pretest` で生成したNodeのマッパーを読み込み、本番と同じ変換を検証する。 [Vitest設定](../tests/backends/node/vitest.config.ts) · [開始APIのテスト](../tests/backends/node/api/timeRecords/startTimeRecordEndpoint.test.ts#L24)

## D018：作業記録の応答には endedAt を必須とする

* 2026-11-26、開発者が了承。一覧・開始の HTTP 成功応答は `endedAt` を含み、記録中は `null` を明示する。欠落は応答契約違反として扱う。
* Blazor では欠落も `null` として記録中に見えていた。欠落を受け入れる従来の読み取りを改め、既に欠落を拒否する React と揃えた。終了応答は指定した記録と終了時刻を引き続き確認する。 [Blazorの通信テスト](../tests/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure.Tests/TimeRecords/TimeRecordApiClientTests.cs)
