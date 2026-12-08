# Kizamu固有作業指示

## プロジェクトの目的

Kizamuを第三者がビルド、テスト、利用、レビューできるアプリケーションとして整備する。
機能数より、記録操作の軽さ、理解しやすいUI、責務分離、変更箇所の局所化、テスト可能性を優先する。
詳細な製品コンセプトは [製品コンセプト](../concept.md) を参照する。実装予定と着手順は GitHub Project #1 の対応項目で確認する。

## 製品設計

* 時間の記録操作と、分類、編集、管理、集計を別の関心事として扱う。
* 記録開始時にプロジェクト、作業分類、集計用属性などの入力を強制しない。
* 未分類でも記録でき、必要になった時点で後から整理できる設計を優先する。
* MVPでは作業種別をプロジェクトの違いだけで区別し、プロジェクト未指定も一つの既定の作業種別として扱う。
* MVPでは同じプロジェクトの記録を複数同時に開始せず、異なるプロジェクトの記録を同時に進行できることを基本要件とする。
* 異なるプロジェクトの記録開始や表示対象の切替によって、他の記録を自動終了しない。
* 終了は、対象の記録に対する明示的な操作として扱う。
* プロジェクト管理を毎回の時間記録の前提にしない。
* 記録画面を集計表や管理画面の一部として設計しない。
* プロジェクト配下の作業は、深さごとの意味を固定しない汎用的な作業ノードのツリーとして扱う。
* 標準UIは浅い階層を扱いやすくしてよいが、データ構造の深さを不必要に制限しない。
* 時間記録は末端に限らず、任意の作業ノードへ紐付けられる構想を維持する。
* 作業ノードはMVPへ含めず、ログインと利用者ごとのデータ分離より後に検討する。
* 登録プロジェクトをタブで切り替え、複数プロジェクトの記録状態を保ったまま行き来できることをKizamuの特徴として扱う。
* UIによって利用者の分類思想や管理方法を過度に規定しない。
* 管理できる仕組みは用意しても、管理そのものへ多くの手間を要求しない。

## 実装範囲と外部連携

* 必要になっていない画面、レイヤー、型、インターフェース、永続化を先行実装しない。
* 時間配分は補助機能であり、Kizamuの主機能として扱わない。
* ClockifyをKizamuの前提にせず、Clockifyのデータ構造を内部モデルとして採用しない。
* Clockify連携は、独立したKizamuが外部サービスとの相互運用性を持つものとして設計する。
* AsData連携では、Excel向けのSpreadsheetAsDataとDOCX向けのDocumentAsDataの両方を確認する。名前だけで対応形式やブラウザー実行への適合を判断せず、採用前に各実装、既存テスト、制約を確認する。DocumentAsDataによるDOCXのデータ読み書きと、PDFレンダリング・レイアウト計算を混同しない。
* AsDataを採用・更新するときは、各ライブラリ本体がその版向けに公開した利用手順やSkillがあれば参照する。採用版はKizamuの依存定義で、Kizamu固有の設定・変更と利用経路の検証はKizamuで管理する。
* 本体の改修・公開も必要なときは、本体側の作業項目とKizamuの導入・更新項目を公開可能な範囲で相互参照する。本体の公開を確認し、Kizamuでは採用版で利用経路を検証してから導入・更新を完了とする。
* MVPではKizamuで終了した記録だけをClockifyへ送信し、実行中の記録やClockifyからの取り込みは対象外とする。
* 同時記録では、Kizamuに残す元の時刻・按分割合と、Clockifyへ送る計上時間を区別する。仕様はIssue #53を参照する。
* ローカル保存、サーバー永続化、ログイン、ユーザー管理は、仕様が確定するまで追加しない。

## Domain・画面・テストの責務

* 利用者（`User`）、プロジェクト（`Project`）、作業記録（`TimeRecord`）は、現在の製品仕様で扱う業務概念として両言語の共有Domainに置く。認証は本人を特定し、Domainの利用者を業務操作につなぐ。両言語でモデルの意味と公開契約、対応するDomainテストを照合する。
* 認証済み利用者が本人の記録を扱うことは記録操作の基本契約である。`TimeRecordsByOwner` のように保存先の絞り込みをクラス名に持ち込んだり、本人を曖昧な `Owner` と呼んだりしない。利用者を指定して本人の記録を操作する文脈を作り、その後の開始・終了・一覧取得が公開操作から読めるようにする。
* C#とTypeScriptのApplicationでは、型名がDomainモデルやコレクションと紛らわしい場合、`Operation` や `Operations` など、実際の役割が分かる接尾辞を使う。
* 業務操作と画面の状態はDomainモデルを使って設計する。プロジェクト選択には `Project`、画面が保持する記録の終了には `TimeRecord` を渡す。識別子への変換は、HTTP要求や保存先での照合など必要な境界で行う。
* 画面の状態に通信用DTOを保持せず、通信境界でDomainのモデルへ変換する。DTOの生成・読み取りと通信形式への依存はAPI呼び出し処理へ閉じ込める。
* 画面は表示と入力イベントの接続を担う。Blazorでは画面の状態と操作をViewModelに置き、必要なViewModelがなければ追加する。ReactではReactやDOMに依存しない状態遷移・操作・非同期要求の制御をReducerや操作モジュールに置く。フックはReactへの接続、更新、購読やUI固有の副作用の寿命を担う。業務規則はDomain、通信とDTO変換は通信サービスが担う。機能数の少なさだけを理由に既存の責務分離を保留しない。
* テストの境界と準備は個人共通AGENTSのテスト方針、未導入時は [共通指示の参照版](common.ja.md#テストの設計と準備) に従い、Kizamuでは次の配置を使う。工程別のAPI設計とSkipの扱いは共通TDDの工程共通規則を参照する。

| 検証する内容 | 主なテスト対象 |
| --- | --- |
| 業務モデルの規則と状態遷移 | Domain |
| ユースケースによる操作の調整、保存への委譲と失敗時の結果 | Applicationの公開操作 |
| 選択対象、表示状態、操作可否、通信要求の制御と応答による状態更新 | BlazorのViewModel、ReactのReducer・操作モジュール |
| Reactへの接続、購読・更新とUI固有の副作用の寿命 | Reactのフック |
| HTTPの経路・形式とDTO変換 | InfrastructureやAPI境界 |
| 表示、入力、利用者の操作が内側の処理に届く代表的な接続 | Clientの画面・コンポーネント |

* ViewModelの公開操作やReducerの状態遷移で確かめられる仕様は、画面を描画せずに直接テストする。モックや準備が増えて可読性を落とす場合は、仕様を担う境界と主題に必要な観測を見直す。
* テストを削除・統合するときは、削除前後の行・分岐カバレッジを比較し、削除前に実行されていた各経路が残存テストで引き続き確認されることを個別に照合する。数値が同じでも失われる外部仕様や接続の検証がないことを確認する。型・公開契約や実際の呼び出し経路から到達不能と確認できる処理は削減するが、到達し得る未網羅分岐は削除せず、必要なテストを維持・補完する。 内部の全呼び出し元で必ず値を渡す引数やプロパティは必須の契約にし、テストの準備を省略するためだけの任意指定や既定値処理を残さない。
* BlazorとReactのテストで照合する前提・操作・期待結果は、[画面部品と状態の共用](#画面部品と状態の共用) に従う。
* 設計理由は [D003](../decisions.md#d003画面の状態はdomainで扱いdtoは通信境界で変換する) と [D008](../decisions.md#d008viewmodelと通信サービスを分け内側の仕様を直接テストする) を参照する。

## 画面部品と状態の共用

* タブの選択や記録の終了対象など、同じ意味の状態は持ち主を一つにする。部品は、その値に基づいて表示し、持ち主が提供する操作を呼ぶ。異なる意味の状態は、同じ `TimeRecord` で表せても区別する。操作欄に表示する進行中の記録と終了操作の対象は同じ記録とし、プロジェクト別の一覧は正式な関連付けから求める。正式な所属が未実装の場合に画面で所属を推測・仮割り当てしない。必要な非同期操作は要求対象を保持して結果を反映する。
* 共用する画面部品には、表示に必要な値と入力イベントに対応する操作を渡す。認証、通信サービスの生成、ViewModelとの接続は画面を組み立てる側が担う。部品を複数配置する場合は、見出しや入力欄の参照が部品ごとに対応するようにし、初期化・破棄と、製品上必要な差し替えは担当する境界で確認する。テストのためだけに認証済み初期値やサービスの一時不在・差し替えを製品の契約に設けない。
* 画面をまたいで同じ状態遷移や操作可否を使う場合は、その規則をViewModelやReducer・操作モジュールに置き、直接テストする。ログインした利用者の画面状態とログアウト時の状態の破棄など、画面から独立して検証できる寿命の規則も同様に扱う。画面側では表示、入力と代表的な接続を確認する。Reactへの接続とUI固有の副作用はフックの境界で確認する。
* BlazorとReactでは、確定済みの外部契約を同じ前提・操作・観測結果で確認する。実装の構成は各フレームワークの責務に合わせる。結果が食い違う場合は利用場面と確定済みの仕様を照合する。例えば一覧の目的が未確定なら、並び順を比較する前に一覧で確認する情報を確かめる。
* CSSやブラウザー向けJavaScriptを共用する場合は、特定のフレームワークに依存しないWeb UIライブラリを `src/libraries/web-ui/` に置き、対応するテストは `tests/libraries/web-ui/` で独立して実行できるようにする。設定取得やフレームワークとの接続は各クライアントで担い、利用側がライブラリを自身の配布物へ取り込む。片方の実装を切り出す場合にも責務が分かる名前を付ける。
* CSSを共用する場合は、対象のセレクターと適用範囲、読み込み順を確かめる。通常幅・狭幅とフォーカス表示を照合し、両実装がそれぞれビルド・配信できることを確認する。

## 開発環境と文書

### クラス・型・モジュールの命名と接尾辞

* クラス・インターフェース・record・型・モジュール・画面部品は、名前だけで対象と実際の責務が分かるように命名する。実装や名前空間を開かなければ役割を区別できない名前は避ける。
* 型名が長くなり、特に `And` などで直交する概念や独立した動作を列挙する必要がある場合は、責務の持ち過ぎの兆候として、状態・操作・変更理由を精査する。独立して意味を持ち別々に変わる責務は分離し、それらを協調させる処理は上位のモデルで扱う。 生成を担うFactoryに保存先の管理を兼ねさせず、独立した識別子生成と時刻取得を一つのProviderにまとめない。名前を短くするために曖昧な包括名へ変更したり、単語数だけで機械的に型を分割したりしない。
* Domainの型には `TimeRecord`、`Project`、`User` のように自然な業務概念そのものの名前を使う。保存条件や通信形式、すべての対象に成立する前提を業務モデルの名前に持ち込まない。
* Domainの外側の型は、原則として「対象・目的 + 責務を表す接尾辞」で命名する。次の表はKizamuにおける統一規則とし、同じ責務には同じ接尾辞を使う。名前は所属レイヤーだけではなく、型が実際に担う責務で決める。

| 責務 | 接尾辞 | 現行の例 |
| --- | --- | --- |
| 業務上の一つの操作の調整・実行 | `Operation` | 現行の記録操作は `Operations` に集約 |
| 関連する複数の操作をまとめた公開窓口 | `Operations` | `TimeRecordOperations` |
| 操作結果 | `Result` | `GetTimeRecordResult` |
| オブジェクトの生成 | `Factory` | `TimeRecordOperationsFactory` |
| 対象や機能の提供・取得 | `Provider` | `UserTimeRecordRepositoryProvider` |
| 業務対象の保存・取得 | `Repository` | `TimeRecordRepository` |
| フロントエンドから利用する外部サービスの契約 | `Gateway` | `TimeRecordGateway` |
| HTTPクライアント実装 | `ApiClient` | `TimeRecordApiClient` |
| HTTPエンドポイント | `Endpoint` | `EndTimeRecordEndpoint` |
| HTTP応答データ | `Response` | `TimeRecordResponse` |
| 型・モデル間の変換 | `Mapper` | `TimeRecordResponseMapper` |
| 認証・検証 | `Authentication` / `Verifier` | `TimeRecordEndpointAuthentication` / `GoogleIdTokenVerifier` |
| 画面または担当部分の状態と操作を一体として扱うモデル | `ViewModel` | `TimeRecorderViewModel`、`TimeRecordListViewModel` |
| Reducerの入出力など、状態そのものを表す値の型 | `ViewState` | `TimeRecorderViewState` |
| 状態値と操作を受け取り次の状態を返す純粋な処理・そのモジュール | `Reducer` | `timeRecordListReducer` |
| 表示専用データ | `ViewData` | `TimeRecordViewData` |
| 画面状態の遷移を指示する操作 | `ViewAction` | `TimeRecordListViewAction` |
| 画面向けの通知 | `ViewNotice` | `TimeRecorderViewNotice` |
| 画面のセッション | `ViewSession` | `RecordingViewSession` |
| 表示を担当する画面・部品 | `View` | `TimeRecordListView` |
| ダイアログ・パネル・タブ・操作部品 | `Dialog` / `Panel` / `Tabs` / `Controls` | `ProjectRegistrationDialog` / `TimeRecorderPanel` / `ProjectTabs` / `AuthenticationControls` |
| 状態や進行中の処理の追跡 | `Tracker` | `TimeRecordLoadTracker`、`TimeRecordEndTargetTracker` |
| 時間計測・定期更新 | `Timer` | `TimeRecordDurationRefreshTimer` |
| 対象の接続・結び付け | `Binding` | `TimeRecordGatewayBinding` |
| 描画処理 | `Renderer` | `GoogleSignInButtonRenderer` |
| 表示文字列等の整形 | `Formatter` | `TimeRecordTimesFormatter` |
| 状態・構造の検査 | `Inspector` | `AssemblyReferenceInspector` |
| 情報の読み取り | `Reader` | `HeadingReferenceReader` |
| 観測した情報の記録 | `Recorder` | `BackendRequestRecorder` |
| テスト環境・共通前提の準備 | `Fixture` | `SigningKeyFixture` |
| 拡張メソッドの集合 | `Extensions` | `RecordingServiceCollectionExtensions` |
| 例外 | `Exception` | `TimeRecordNotFoundException` |
| テストクラス | `Tests` | `TimeRecordLoadTrackerTests` |

* 画面のモデルをデータと動作という理由だけで `ViewState` と `ViewModel` の組へ分割しない。状態とその状態に固有の動作は、同じモデルまたは責務を担うモジュールにまとめる。独立した責務を持つモデルを抽出する場合は、担当する対象と操作が名前から分かるようにする。状態を管理・更新するクラスを `ViewState` と呼ばず、画面の状態と操作を担うモデルは `ViewModel` とし、他の責務は実際の役割で命名する。`ViewState` は状態を表す値の型に限る。Reactなどで純粋なReducerを採用する場合は、状態値と状態遷移の責務を同じモジュールにまとめ、Reducerを独立したViewModelの代用品として機械的に増やさない。
* 表の複数候補は異なる具体的な責務に対応する。例えば認証処理は `Authentication`、トークン等の妥当性を検証する型は `Verifier` とする。Repository自体は `Repository`、Repositoryを提供する型は `RepositoryProvider` とし、実装の方式を区別する必要がある場合は `InMemory` などを前置する。
* `Store`、`Sources`、`Connection`、`Session` などの語は、それだけでは責務が曖昧な場合に上表の役割名で具体化する。未規定の責務が必要になった場合は既存の役割名で表せるか確認し、表せなければ意味の異なる接尾辞を規約へ追加する。
* 同じ責務のC#とTypeScriptでは各言語の命名慣習（C#インターフェースの `I` 接頭辞、Reactフックの `use` 接頭辞等）を守った上で役割名を揃える。クラスとReducerのように表現形式が異なる場合も、担当する概念・責務を表す名前の部分は揃え、接尾辞は実際の役割に合わせる。ファイル名、対応するテストクラス名・テストファイル名、参照、責務コメントも整合させる。
* 既に `Dialog`、`Panel`、`Tabs` などで役割が明確なら、意味が重複する接尾辞を追加しない。型の追加・変更・リファクタリングの際には関連型も含めてこの規則との整合を確認する。短さより、名前から責務を正しく理解できることを優先する。

### プロジェクト構成と開発環境

* 単一リポジトリの最上位で `src/` と `tests/` を分け、それぞれを役割と実装技術で整理する。業務APIは `src/backends/<技術名>/`、フロントエンドは `src/frontends/<言語・実行基盤>/<クライアント>/`、共用可能なDomainは `src/domains/<言語・実行基盤>/` に置き、テストは対応する `tests/` 配下へ置く。各層の内部も認証、プロジェクト、作業記録などの機能・業務概念に沿って整理する。製品コードに対応する単体テストは、テストプロジェクト内でも責務ごとの階層をそろえる。複数の境界をまたぐテストや共有テスト補助は役割が分かる場所に置く。実装ごとに独立してビルド、テストできる構成を保つ。
* .NETの共有テスト補助は利用範囲ごとのクラスライブラリへ集約する。全.NETテスト共通は `tests/TestSupport/Kizamu.TestSupport.csproj`、ASP.NET Core固有は `tests/backends/aspnetcore/TestSupport/Kizamu.Backend.AspNetCore.TestSupport.csproj`、Blazor固有は `tests/frontends/dotnet/blazor/TestSupport/Kizamu.Frontend.Blazor.TestSupport.csproj` に置く。テスト実行プロジェクトから利用する補助ライブラリへの `ProjectReference` で共用し、製品プロジェクトからは参照しない。共通ライブラリは実装固有の製品プロジェクトに依存させない。
* MVPの第一実装はASP.NET CoreとBlazor WebAssemblyとする。まず既存の開始、終了、一覧、時間表示をBlazorへ移してから、残りのMVP機能へ進む。
* バックエンドの修正はASP.NET CoreとNodeを、フロントエンドの修正はBlazorとReactをセットで扱い、対応する実装とテストを確認する。片方を先に進めた場合、次の作業に移る前にもう片方の確認と必要な対応から始める。.NETの業務APIと画面配信サーバーの分離を維持し、Nodeも業務APIだけを担当する。
* 対応構成を限定した機能は、その範囲を優先する。WordとExcelの入出力（Issue #39・Issue #40）を全構成へ移植することはMVPの必須条件ではない。
* 実装間の互換性は言語非依存のHTTP API契約で扱う。共通契約を `contracts/openapi.yaml` に定義し、通信用DTOを各言語向けに生成する方針とする。生成物は `src/api/<言語・実行基盤>/` に置き、Domainとは分離する。未導入の契約や生成物を、構成整理のためだけに先行実装しない。
* API呼び出しコードの生成も検討対象とする。生成ツールは対象言語・ランタイムの進化への追随、機能対応の速度、拡張性、更新履歴、実際の生成結果で評価する。DTO生成への同意だけで呼び出しコード生成の採用を決めず、新しい依存関係を導入する前に確認する。
* 同じ業務ロジックが必要なら、ブラウザーで動作する.NETのDomainをASP.NET CoreとBlazorで、実行環境に依存しないTypeScriptのDomainをNodeとReactで共用してよい。ApplicationやInfrastructureの共用、全利用側への同じ内部モデルの強制、異なる言語間での直接ライブラリ参照は前提にしない。Domainを通信用DTOへ依存させない。
* .NETの実装固有プロジェクト名と名前空間は `Kizamu.<所属>.<技術>.<役割>` に揃える。ASP.NET Coreは `Kizamu.Backend.AspNetCore.Api`、`Application`、`Infrastructure`、Blazorは `Kizamu.Frontend.Blazor.Client`、`Server`、`Presentation`、`Infrastructure` とする。ClientとServerは同じUI実装内の対として扱い、業務APIをServerと呼んで混同しない。共用Domainは `Kizamu.Domain`、将来の通信用DTOは `Kizamu.Api.Contracts` として別の所属にする。
* npmパッケージ名は `kizamu-frontend-react`、`kizamu-backend-node`、将来の `kizamu-domain-typescript`、`kizamu-api-typescript` のように小文字のハイフン区切りにする。テスト実行プロジェクト名は.NETの `.Tests`、npmの `-tests` とし、`.esproj` 名もnpmパッケージ名に揃える。.NETの共有テスト補助ライブラリ名は `.TestSupport` とする。予定の名前を決めただけで空プロジェクトを作らない。
* フロントエンドはブラウザーだけを意味しない。画面配信・API中継サーバーはフロント側へ置き、業務APIとプロジェクトを分けて、独立した配置と近接した配置のどちらも可能にする。現在は別プロセスで起動する。Blazor ServerはYARPで `/api/...` を中継し、バックエンド実装を参照せず接続先URLだけを設定する。Reactも同じ責務分担とし、開発時はVite proxyを使う。公開用サーバーのAPI中継と、serve-handlerによる静的ファイルの配信は実装済みとして扱う。SSR・Autoへの変更はこの分離とは別に判断する。
* npmの製品・テストパッケージはルートのworkspacesで管理し、依存関係のインストールとlockfile更新はルートで行う。個別の `.esproj` で自動 `npm install` を実行してlockfileを分散させない。
* リポジトリの物理配置、Visual Studioのソリューション表示、公開時の組み合わせを別の関心事として扱う。
* 日常の開発、差分レビュー、デバッグ、テスト確認はVisual Studioを基本とする。ReactやNodeを含め、サーバーとクライアントの技術や組み合わせによってIDEを使い分けることを前提にしない。
* Visual Studio Codeでの作業も考慮する。ビルドとテストの本体は `dotnet` や `npm` のコマンドとして実行できるように保ち、IDE固有の設定はその操作を補助するものとする。別のIDEを使うために、製品のソースやビルド手順を二重に持たない。
* 業務APIがフロントの開発サーバーを起動するSPA proxy連携は使わず、IDEの複数プロジェクト起動等で組み合わせを管理する。ReactのVite proxyによるAPI中継は維持する。起動・配備の分離を理由に記録操作や画面表示を変えない。
* 各業務APIと各フロントエンドを独立したリリース単位とする。複数の.NETフロントエンドで使うライブラリは `src/frontends/dotnet/libraries/` に責務別に置く。共用の操作は `application/`、共用の通信実装は `infrastructure/` に置き、各クライアントから必要なプロジェクトを参照する。公開時は実装単体の成果物と利用者向けの組み合わせを区別し、最初はASP.NET CoreとBlazorの組み合わせを配布する方針とする。未実装の配布処理や未検証の組み合わせを利用可能と記載しない。
* 独自の複雑な起動基盤や将来用の共通ライブラリを作らない。
* ユーザーがPRの作成を指示した場合は、[共通のPR取り込み手順](common.ja.md#gitと作業ツリー)に従ってマージまで行う。ユーザーがPR作成まで、レビュー待ち、マージ保留を指定した場合は、その位置で止める。
* READMEの起動、ビルド、テスト、Lint手順は、実際に確認した構成と一致させる。
* 利用者向け文書と画面表示は日本語にし、プロダクトコードの識別子は各言語の標準的な英語命名規則に従う。テストコードの日本語識別子は、技術別指示に従って仕様の読みやすさを優先する。
* 未実装機能をREADMEや画面で利用可能なように見せない。
* 次の実装対象は GitHub Projectの対応項目と現在の実装を照合し、小さな単位で仕様を確定してから進める。
