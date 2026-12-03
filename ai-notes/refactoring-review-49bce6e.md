# Kizamu リファクタリングレビュー

**再調査後の修正単位は48件。** 初回42件に6件を追加し、既存12件を補足した。[第2回の調査結果と変更理由別の内訳](#second-review)

対象は `codex/readability-second-pass` の [`49bce6e`](https://github.com/HrmsTrsmgs/kizamu/commit/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd)。2026年12月2日に、この版の製品コード、テスト・テスト補助、スクリプト、ビルド・配備・静的検査設定を一行ずつ照合した。以下の42件は修正案。各項目の先頭のリンクが確認の起点で、続くリンクには同じ問題を持つ箇所のほか、既存の共通処理や移管先のテストも含む。すべての行番号はこのコミットに固定している。

## 優先して見直す箇所

1. [T18 通常起動の通信準備](#t18)。ログイン後に取得するプロジェクト一覧にも稼働確認用のオブジェクトが返る。通常起動を検証したいケースで、一覧の代役が正常応答の契約を満たしていない。各APIの前提を整えてからBearerの期待値を読む形にする。
2. [T03 プロジェクト登録のApplicationテスト](#t03)と[T06 Blazorの登録テスト](#t06)。モックや対象の構築を各テストの外へ出す。二重送信のケースなら「応答待ちにもう一度登録する」という順序、送信した名前と回数はケースから読めるようにする。
3. [R01 Reactの登録操作](#r01)。二重送信防止の実装はフックにある。判断を独立した操作へ移して直接テストし、フックには初回取得・再マウントと結果が画面状態に届く代表例を残す。
4. [T08 失敗後に維持する記録](#t08)。どの記録が選ばれるべきかをテスト入力と対にして書く。製品と同じ検索式で期待値を作ると、誤りがテストにも入り得る。

### テスト本文をどう変えるか

C#の `ProjectOperationsTests` では、readonlyの保存先モックを既にテストごとに作っている。対象の生成もコンストラクターにそろえると、登録ケースには次の操作と観測を残せる。ここでの `ShouldHaveReceivedProjectAddition` は、既存のMoq検証を包む**名前の案**。

```csharp
tested.Register("開発");

repository.ShouldHaveReceivedProjectAddition("開発", Times.Once());
```

名前と回数はテストが伝える仕様で、`It.Is<Project>(…)` はそれを観測する道具である。並行処理のケースでは、二つの操作を起こす順序や入力も仕様に関わる。テストの外へ出す部分は、完了通知の生成や結果の収集など、ケースを理解するために再現する必要がない手順に限る。

## 対象と件数

| 通読した範囲 | ファイル | 行 |
| --- | ---: | ---: |
| 製品と製品ディレクトリ内の設定（`src/`） | 185 | 5,231 |
| テストとテスト補助（`tests/`） | 179 | 12,745 |
| 開発・配備スクリプト（`scripts/`） | 18 | 704 |
| インフラ定義（`infra/`） | 4 | 208 |
| ルート、CI、その他のビルド・検査設定 | 19 | 848 |
| **合計** | **405** | **19,736** |

Git管理対象は434ファイル。上表にはEFのマイグレーションとスナップショットを含む。残る29ファイルはMarkdown文書27件、ライセンス、生成されたnpmロックファイル。文書は規約・契約・既存の検討内容の照合に使用した。

| 修正の種類 | 指摘 | 主な対象 |
| --- | ---: | --- |
| [T01 テストの準備・期待値・検証境界](#t01) | 22 | Application、HTTP・保存、ViewModel、フック、画面、スクリプトのテスト |
| [R01 製品コードの責務・重複・配置](#r01) | 10 | フロントエンドの状態と寿命、認証、API応答、保存先、Nodeのディレクトリ |
| [S01 開発スクリプト・配備設定](#s01) | 5 | Docker、Bicep、Azureの初期設定、CI |
| [C01 言語別の記法・コメント](#c01) | 5 | HTTP定数、LINQ、複数行の式、属性、XMLコメントとJSDoc |

同じ理由・手順で複数のファイルを直すものを1件と数えた。たとえば、複数行の代入11か所はまとめて1件。同じファイルに複数の項目がある場合は、変更理由と維持する仕様が異なる。

## テストの準備・期待値・検証境界

<a name="t01"></a>

### T01　プロジェクト登録のHTTP仕様を、署名・アプリ全体から切り離す

[app.test.ts 30・50・71・91・103・119行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/app.test.ts#L30)、[timeRecordEndpointTestSupport.ts 34行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/api/timeRecords/timeRecordEndpointTestSupport.ts#L34)、[RegisterProjectEndpointTests.cs 37行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/Endpoints/Projects/RegisterProjectEndpointTests.cs#L37)、[TimeRecordEndpointTestBase.cs 65行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/Endpoints/TimeRecords/TimeRecordEndpointTestBase.cs#L65)、[projectEndpoints.ts 13行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/api/projects/projectEndpoints.ts#L13)

- **現状**　Nodeでは登録・一覧・401・403の各ケースがアプリ全体を起動し、有効な資格情報を使うケースでは署名トークンも用意する。ASP.NETの一覧も別々の利用者の前提を二度の登録POSTで作る。HTTP形式を読みたい本文に別の操作と準備の成否が入る。
- **修正**　Nodeはプロジェクトのエンドポイントを直接登録するテスト群を作り、テストごとに検証器と保存先を用意する。通常のJSON本体と送信処理はローカル補助へ。利用者、送るヘッダーの値・欠落、要求と返却JSONのAssertは本文に置く。一覧の前提は両言語とも本人と別人の保存先にそれぞれ用意する。Nodeの拒否ヘッダー値は既存の同じ表を認証テスト共用へ移す。ASP.NETではGETのケースをGET用のGetProjectsEndpointTestsを新設して移す。
- **維持する仕様と確認方法**　実アプリで登録して同じ利用者のGETへ届く接続例を残す。未認証・不正トークン・各originのケース、本人だけの一覧、Createdの識別子と名前を対応付ける。データごとに署名検証をやり直す必要はない。

<a name="t02"></a>

### T02　ASP.NETの認証付きテスト基盤を認証と作業記録の準備に分ける

[RegisterProjectEndpointTests.cs 15・89行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/Endpoints/Projects/RegisterProjectEndpointTests.cs#L15)、[TimeRecordEndpointTestBase.cs 16・51・65・93・123行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/Endpoints/TimeRecords/TimeRecordEndpointTestBase.cs#L16)

- **現状**　プロジェクトのテストがTimeRecordEndpointTestBaseとその入れ子の署名鍵型を継承し、しかもAuthorizationとSec-Fetch-Siteを新しい送信コードでも設定している。
- **修正**　署名鍵・テスト用ホスト・HTTP送信・ヘッダーの組み立てをAPIテスト共有に置く。送信にはJSON本文を渡せるようにし、記録の時計・保存済み記録・記録専用URLは作業記録側に置く。プロジェクト側は登録要求を意味する薄い補助を用いる。
- **維持する仕様と確認方法**　欠落ヘッダーは送信しない。1テストごとの保存先と時計、署名鍵の共有範囲、request・client・factoryの破棄、期限切れや別利用者の指定を保つ。

<a name="t03"></a>

### T03　Applicationのプロジェクトテストで対象生成とモックの構文を本文から外す

[ProjectOperationsFactoryTests.cs 12行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application.Tests/Projects/ProjectOperationsFactoryTests.cs#L12)、[ProjectOperationsTests.cs 16・27・36・71行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application.Tests/Projects/ProjectOperationsTests.cs#L16)、[projectOperations.test.ts 5・16・27行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/application/projectOperations.test.ts#L5)、[projectOperationsFactory.test.ts 5行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/application/projectOperationsFactory.test.ts#L5)

- **現状**　C#は複数のケースで同じrepositoryからProjectOperationsを作り直す。Factoryテストは利用者と保存先を結ぶ仕様よりMoqの設定とVerifyが目立つ。TSも同じ前提を各ケースで別々に組み立てる。
- **修正**　C#はreadonlyのtestedをコンストラクターで作り、記録保持が必要なケースだけ同じ保存先モックに追加を保持する設定を与える。Setup/Verifyは状態を示す設定名とShouldHaveReceived…形式の検証名へ移し、名前「開発」とTimes.Once()は呼び出しに出す。TSも対応するdescribeのbeforeEachに保存先とtestedを置き、個別の一覧・利用者はケースで指定する。
- **維持する仕様と確認方法**　入力名と登録操作、返却値、保存の引数と回数、二件のIDの相違が読めること。Factoryは本人に対応する保存先を使ったことを引き続き観測する。

<a name="t04"></a>

### T04　保存先の提供契約を、保存データを通して検証する

[InMemoryUserProjectRepositoryProviderTests.cs 15・24行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/Projects/InMemoryUserProjectRepositoryProviderTests.cs#L15)、[inMemoryUserProjectRepositoryProvider.test.ts 5・14行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/infrastructure/projects/inMemoryUserProjectRepositoryProvider.test.ts#L5)、[InMemoryUserTimeRecordRepositoryProviderTests.cs 31行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/InMemoryUserTimeRecordRepositoryProviderTests.cs#L31)、[inMemoryUserTimeRecordRepositoryProvider.test.ts 31行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.test.ts#L31)、[IUserProjectRepositoryProvider.cs 5行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/Projects/IUserProjectRepositoryProvider.cs#L5)、[userProjectRepositoryProvider.ts 4行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/userProjectRepositoryProvider.ts#L4)、[InMemoryUserProjectRepositoryProvider.cs 7行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure/Projects/InMemoryUserProjectRepositoryProvider.cs#L7)、[inMemoryUserProjectRepositoryProvider.ts 5行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/infrastructure/projects/inMemoryUserProjectRepositoryProvider.ts#L5)

- **現状**　Project用ProviderだけがC#のBeSameAs／TSの参照等価で保存先インスタンスを固定する。TimeRecord側は同じIDで保存結果を読み取れることを観測している。参照一致だけなら、異なる利用者に同じデータを見せる別インスタンスでも分離テストを通る。
- **修正**　本人の保存先でプロジェクトを登録し、同じIDで作り直したUserから読めることを確認する。別利用者にも異なるプロジェクトを用意し、各一覧が本人のものだけを含むことを直接比較する。プロジェクトと利用者の対応は本文で読めるようにする。
- **維持する仕様と確認方法**　Applicationの契約は利用者ごとの登録・一覧、具象Providerのコメントは同じ保存先を提供すると記載している。既存の具象Providerの参照一致は一つの別ケースに保ち、利用者分離の保証だけを参照の違いに委ねない。

<a name="t05"></a>

### T05　並行更新の試験から結果収集の実装を外す

[TimeRecordRepositoryContractTests.cs 119・122・125・132行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/TimeRecordRepositoryContractTests.cs#L119)

- **現状**　並行した二つの終了が一つだけ成功するという仕様の間に、二つのConcurrentBag、Record.Exceptionと例外の振り分けが入る。
- **修正**　同じIDへ二つの終了時刻で並行更新するローカル補助を設け、成功した記録と例外を名前付きタプルで返す。本文は二つの時刻を明示して補助を呼び、成功一件・例外の型と件数・保存された終了記録を直接検証する。
- **維持する仕様と確認方法**　実行自体は並行のままとし、どちらの時刻が勝つかは固定しない。契約テストのすべての実装で同じAssertが走ることを確かめる。

<a name="t06"></a>

### T06　プロジェクト登録と一覧のBlazorテストで、応答設定と呼び出し検証を共用する

[ProjectRegistrationViewModelTests.cs 18・45・120・186・203行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/Projects/ProjectRegistrationViewModelTests.cs#L18)、[ProjectTabsViewModelTests.cs 18・32・73行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/Projects/ProjectTabsViewModelTests.cs#L18)、[AppTests.cs 375・383行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/AppTests.cs#L375)、[ProjectGatewayMocks.cs 12行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/TestSupport/ProjectGatewayMocks.cs#L12)

- **現状**　ProjectGatewayMocksがあるのに、AppとProjectTabsでGetProjectsAsyncの代役とVerifyが別実装になり、ProjectRegistrationにはMoqのSetup、SetupSequence、Verifyが本文に残る。登録失敗の4ケースでも同じダイアログを毎回本文で作る。
- **修正**　Blazor TestSupportのProjectGatewayMocksへ、一覧の応答・登録の保留や失敗・特定の呼び出しを観測する既存用途だけをまとめる。一覧の検証はShouldHaveReceivedListRequest、登録は引数とTimesを受ける名前にする。登録失敗の共通前提は狭いテストグループのコンストラクターへ。既定の検証対象はtestedとする。
- **維持する仕様と確認方法**　送る名前、返る別名のProject、応答を完了する時点、2回の登録順と期待回数は本文に残す。再試行では1回目だけ失敗し2回目は成功する順を示す。

<a name="t07"></a>

### T07　タブのReducerテストでは読み手に必要な状態だけを入力として示す

[projectTabsReducer.test.ts 40・66・86・115行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/projects/projectTabsReducer.test.ts#L40)、[projectRegistrationReducer.test.ts 28行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/projects/projectRegistrationReducer.test.ts#L28)

- **現状**　選択維持・キャンセル・登録・末尾追加のテストに、入れ子のregistration、初期値の展開、ダイアログの開閉を表す構造リテラルが繰り返し現れる。選択維持なら名前と選択対象の関係の方が重要である。
- **修正**　「入力済みの登録ダイアログ」の状態を作るローカル準備を置き、入力名を引数へ。既存一覧や選択中のProjectが結果を左右するケースではその値を本文で上書きする。準備は直接stateを作り、検証するReducerで期待値を生成しない。
- **維持する仕様と確認方法**　projectRegisteredやdialogCancelledの呼び出し、選択参照、追加順、登録後の閉じた状態と下書きの期待値は本文に残す。同名の別インスタンスを使うケースを保つ。

<a name="t08"></a>

### T08　記録操作失敗時の期待値を製品と独立に指定する

[timeRecorderViewModel.ts 102行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/presentation/timeRecords/timeRecorderViewModel.ts#L102)、[timeRecorderViewModel.test.ts 193・244・254・262行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/timeRecords/timeRecorderViewModel.test.ts#L193)

- **現状**　Reactのパラメーター化テストは、失敗後に維持すべきactiveRecordを、製品と同じ records.find(record => record.isRecording) で計算している。期待値を読む人は製品の選択処理をもう一度実行して考える必要がある。
- **修正**　開始ケースの期待対象をnull、終了ケースの期待対象を「記録」と、既存の2行のケース表に直接書く。認証失敗と通常失敗のAssertはその値を比較する。
- **維持する仕様と確認方法**　確定一覧、対象、操作禁止、再取得・開始・終了の呼び出し回数を従来どおり検証する。失敗させる操作と登録前の記録はケース表で対応を読める。

<a name="t09"></a>

### T09　複数の記録操作で同じ再ログイン画面を繰り返し検証する範囲を絞る

[ReauthenticationFlowTests.cs 53・69・86行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/ReauthenticationFlowTests.cs#L53)、[ReauthenticationFlow.test.tsx 53・74行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/ReauthenticationFlow.test.tsx#L53)、[TimeRecorderViewModelTests.cs 249・267・287行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/TimeRecords/TimeRecorderViewModelTests.cs#L249)、[timeRecorderViewModel.test.ts 112・244行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/timeRecords/timeRecorderViewModel.test.ts#L112)、[TimeRecorderViewTests.cs 67行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecorderViewTests.cs#L67)、[AuthenticatedTimeRecordsView.test.tsx 118行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/components/timeRecords/AuthenticatedTimeRecordsView.test.tsx#L118)

- **現状**　一覧・開始・終了ごとに画面全体で同じ認証案内、ボタン、タブの消失を検証する。一方、操作ごとの認証失敗は両言語の記録ViewModelが直接検証している。
- **修正**　入口ごとに通知経路を照合して、一覧の初期化経由と開始／終了に共通の操作経由はそれぞれ代表例を残す。各Gateway操作に認証エラーを返した状態と保持する記録はViewModelへ。親が再認証通知で画面を閉じる表示・Googleログイン入口の確認は共通する経路につき一度にする。
- **維持する仕様と確認方法**　通常の通信失敗との差、再ログイン時の新しいトークンと案内解除、前セッションからの遅い失敗を保つ。旧テストのどの表示・コールバックが残るか表で対応付けてから削る。

<a name="t10"></a>

### T10　BlazorのHTML日時の変換規則を変換関数で検証する

[HtmlDateTimeExtensions.cs 9行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Client/TimeRecords/HtmlDateTimeExtensions.cs#L9)、[TimeRecordTimesView.razor 40行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Client/TimeRecords/TimeRecordTimesView.razor#L40)、[TimeRecordTimesViewTests.cs 55・69・81行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecordTimesViewTests.cs#L55)、[htmlDateTime.ts 7行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/components/timeRecords/htmlDateTime.ts#L7)、[htmlDateTime.test.ts 6行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/components/timeRecords/htmlDateTime.test.ts#L6)、[TimeRecordTimesView.test.tsx 29行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/components/timeRecords/TimeRecordTimesView.test.tsx#L29)

- **現状**　HTMLのdatetimeとして妥当な表記、元と同じ日時点、小数秒4桁目以降の切り捨てを、BlazorではすべてbUnitで2個のtime要素を描画して調べている。文字列を決めるのはToHtmlDateTimeAttributeである。
- **修正**　C#は同じ入力を拡張メソッドへ直接渡すテストへ移す。+09:00を含む表記、開始・終了の値、日またぎ直前に丸め上げない入力を明記する。画面テストには異なる開始・終了がそれぞれ正しいtimeのdatetimeに入ることと、進行中は終了要素がないことを残す。
- **維持する仕様と確認方法**　入力のオフセットを保つC#とUTCを使うTSの既存表記を維持する。画面側から全ての属性Assertを消すと、開始と終了の取り違えが検出できなくなる。

<a name="t11"></a>

### T11　Reactの公開サーバーテストから、バックエンド起動と配信ファイルの準備を外す

[productionServer.test.ts 11・13・30・97・111・125行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/productionServer.test.ts#L11)

- **現状**　API中継のテストがHTTPサーバーのlisten・ポート取得・closeをすべて記述し、JS／CSS配信のケースはHTML取得と参照の探索を繰り返す。
- **修正**　テスト内で作るバックエンドの寿命をローカル補助にまとめ、仕様に関わる返却ステータスとパスは入力・Assertで示す。JS／CSSは対象資産のURLをHTMLから求める準備を共用し、PNGデータは意味のあるfixture名へ。
- **維持する仕様と確認方法**　メディアタイプ、非空本文、画像の全バイト、クエリの保持を本文に残す。成功・例外の両方でテスト用サーバーだけを閉じる。

<a name="t12"></a>

### T12　プロジェクト登録の要求・応答を検証するテストで共通のHTTP観測を利用する

[ProjectApiClientTests.cs 44・155行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure.Tests/Projects/ProjectApiClientTests.cs#L44)、[HttpMessageHandlerMocks.cs 24行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/TestSupport/HttpMessageHandlerMocks.cs#L24)、[projectApiClient.test.ts 40・115行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/infrastructure/projects/projectApiClient.test.ts#L40)、[timeRecordApiClient.test.ts 105行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/infrastructure/timeRecords/timeRecordApiClient.test.ts#L105)

- **現状**　C#のCaptureRegistrationRequestは共通Handlerと同じProtected().Setup("SendAsync", …)を別記し、TSではURL・メソッド・Bearerヘッダーの抽出をプロジェクトと作業記録で繰り返す。
- **修正**　C#は既存のHttpMessageHandlerMocksに要求とCancellationTokenを受ける応答設定を追加し、登録テストではrequest破棄前に本文を取得する。TSはfetchの1回分からHTTPメソッド・URL・ヘッダーを読む補助をReactの通信テスト内で共用する。期待値とAssertは呼び出し側に残す。
- **維持する仕様と確認方法**　呼び出し回数、GET既定、POSTのContent-Type、BearerとJSON名を独立した値で比較する。テスト用の要求観測を製品の要求生成に依存させない。

<a name="t13"></a>

### T13　認証付きJSON通信の失敗判定を担当関数の境界で検証する

[AuthenticatedJsonApiClient.cs 15行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure/Authentication/AuthenticatedJsonApiClient.cs#L15)、[authenticatedJsonApiClient.ts 15行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/infrastructure/authentication/authenticatedJsonApiClient.ts#L15)、[ProjectApiClientTests.cs 69・133行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure.Tests/Projects/ProjectApiClientTests.cs#L69)、[TimeRecordApiClientTests.cs 193・207・221・233行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure.Tests/TimeRecords/TimeRecordApiClientTests.cs#L193)、[projectApiClient.test.ts 88・149行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/infrastructure/projects/projectApiClient.test.ts#L88)、[timeRecordApiClient.test.ts 105・131行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/infrastructure/timeRecords/timeRecordApiClient.test.ts#L105)、[Kizamu.Frontend.Blazor.Infrastructure.csproj 1行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure/Kizamu.Frontend.Blazor.Infrastructure.csproj#L1)

- **現状**　401とその他の非成功ステータスを区別する一つの判断を、一覧・開始・終了・プロジェクト登録を通して繰り返しテストする。共通通信関数を直接読む人は、エラーの契約を多数の操作テストから集める必要がある。
- **修正**　ReactではrequestAuthenticatedJsonを直接呼ぶ。C#のAuthenticatedJsonApiClientはinternalで、Infrastructure.csprojに対応テストへの公開指定はない。既存の公開クライアントの代表操作へ失敗表をまとめる。各操作のメソッド・URL・要求本文・異なる終了IDの拒否・必須JSONの欠落は個別の責務として残す。
- **維持する仕様と確認方法**　401は再認証、他のエラーは通常エラー、C#はStatusCodeも観測する。成功本文を用意した失敗、各クライアントへのエラー伝播の接続、デシリアライズ失敗も保つ。公開範囲をテストだけのために広げない。

<a name="t14"></a>

### T14　TimeRecordの等価性テストに、所属プロジェクトの前提を明記する

[TimeRecord.cs 6・50行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/domains/dotnet/Kizamu.Domain/TimeRecord.cs#L6)、[TimeRecordTests.cs 63・72・82・91行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/domains/dotnet/Kizamu.Domain.Tests/TimeRecordTests.cs#L63)

- **現状**　現在のテスト名は識別子・開始・終了の3値で等価性が決まるように読めるが、テストの比較対象はいずれも所属なしである。基準版のDomainソースで4条件を実行した。3値が同じ場合、両方所属なし／同じProject参照なら等しく、片方だけ所属あり／同じプロジェクトIDでも別のProject参照なら等しくなかった。
- **修正**　既存4ケースを「両方とも所属なし」のグループまたは明示したテスト名にし、何だけを変えたかを伝える。==を直接検証する目的は維持する。所属ありの等価性を公開仕様として固定するには、プロジェクトIDか参照かの合意が別途必要となる。
- **維持する仕様と確認方法**　この整理は現在の4ケースの命名と配置まで。値等価性を変更したり、今回の実験結果を承認済み仕様として追加したりしない。

<a name="t15"></a>

### T15　SQLiteの準備とマイグレーション試験の名前を実際の操作に合わせる

[TimeRecordDatabaseMigrationTests.cs 13・15・20行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/TimeRecordDatabaseMigrationTests.cs#L13)、[TimeRecordDatabaseTests.cs 12・27・42行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/TimeRecordDatabaseTests.cs#L12)、[TemporarySqliteDatabaseFile.cs 6行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/TemporarySqliteDatabaseFile.cs#L6)

- **現状**　「初期マイグレーション」のテストは対象バージョンを指定せずMigrate()を呼ぶため、この版では後続の利用者ID追加も適用する。接続文字列を設定する準備は隣のテストにもあり、同名のOpenDatabaseは接続設定までしか行っていない。
- **修正**　テスト名とコメントを「空のSQLiteファイルに現行のマイグレーションを適用すると未終了の記録を保存できます」に合わせる。接続先を設定済みのDbContextを作る操作を共有し、メモリ用のOpenConnection・EnsureCreatedは専用準備へ。
- **維持する仕様と確認方法**　マイグレーション試験では空ファイル、Migrate、未終了記録の保存を本文から追えるようにする。別の利用者IDの試験では書き込み側を閉じ、別のコンテキストで読み戻す順序を保つ。メモリ接続の寿命とファイルのusing範囲を維持する。

<a name="t16"></a>

### T16　認証・画面部品のテストで同じ描画準備を使う

[AuthenticationControlsTests.cs 90行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/Authentication/AuthenticationControlsTests.cs#L90)、[GoogleSignInButtonMock.cs 16行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/GoogleSignInButtonMock.cs#L16)、[HealthStatusViewTests.cs 18・33行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/Health/HealthStatusViewTests.cs#L18)、[ProjectRegistrationDialog.test.tsx 10・115行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/components/projects/ProjectRegistrationDialog.test.tsx#L10)、[AuthenticatedTimeRecordsView.test.tsx 57・118・144行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/components/timeRecords/AuthenticatedTimeRecordsView.test.tsx#L57)

- **現状**　Blazorは描画失敗だけGoogleボタンのMoqを本文で作り直し、接続状態の表示テストではDIとViewModel生成が本文にある。Reactは同じ登録ダイアログの既定propsが二か所にあり、認証済み画面用の描画補助はログアウトしか差し替えられず、別のケースがJSX全体を再記述している。
- **修正**　Blazorは既存GoogleSignInButtonMockに描画失敗の設定を寄せ、応答を受け取る接続状態表示の準備をローカルに置く。Reactはダイアログの既定propsをテストごとに作る関数にまとめ、認証済み画面の補助は実際に差し替えるtimeRecords・通知先を受ける。
- **維持する仕様と確認方法**　失敗の種類、応答を完了させる時点、通知する相手、渡した記録サービスの同一性、二つのダイアログという条件は本文に残す。モックの履歴を別テストへ流さない。

<a name="t17"></a>

### T17　Reactの登録応答で同じID転記を重ねて検証するケースを整理する

[projectApiClient.test.ts 13・26・194行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/infrastructure/projects/projectApiClient.test.ts#L13)、[ProjectApiClientTests.cs 33・58行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure.Tests/Projects/ProjectApiClientTests.cs#L33)

- **現状**　ReactではbeforeEachの「開発／development」を最初のテストが同じ値で再設定してIDだけ確認する。後の登録テストは入力「開発」と異なる応答「登録済み／registered」を実際のProjectと厳密比較しており、ID転記も既に観測している。
- **修正**　同じ登録成功の2ケースを、入力と異なる応答名・IDのProject全体をtoStrictEqualで確認するケースにまとめる。HTTPの返却を設定する場所は一つにし、期待するProjectは本文へ。
- **維持する仕様と確認方法**　登録IDの欠落・null・数値による拒否、GETの順序、POSTのJSON本体は独立して残す。C#の名前だけの応答例はID省略時の別経路を通るため同じ理由で消さない。

<a name="t18"></a>

### T18　通常起動テストのモックを、実際に呼ばれる各APIの正常応答に合わせる

[startup.test.tsx 26・31・43・53行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/startup.test.tsx#L26)、[projectApiClient.ts 12行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/infrastructure/projects/projectApiClient.ts#L12)、[healthApiClient.ts 6行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/infrastructure/health/healthApiClient.ts#L6)、[useProjectTabs.ts 18行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/presentation/projects/useProjectTabs.ts#L18)

- **現状**　テストのfetchは作業記録GET以外にすべてhealth用のオブジェクトを返す。ログインで同時に呼ぶプロジェクト一覧もこれを受け取り、Bearerを確認したい正常系で配列検査に失敗する。
- **修正**　起動準備で /api/health に稼働状態、/api/time-records と /api/projects にそれぞれ空配列を返す。対象パス別のテスト用応答を読み取れるヘルパーへ移し、画面初期化とログイン操作の境界を明示する。同じfilter/mapでBearerを取り出す2か所は、記録一覧への送信履歴を返すローカル関数にまとめる。
- **維持する仕様と確認方法**　2回のログインで作業記録要求へ渡す各BearerのAssertを本文に残す。テストの前提だけを整え、製品のJSON検証や認証の振る舞いを変更しない。

<a name="t19"></a>

### T19　HTTP応答は必須JSON項目を省略可能呼び出しなしで検証する

[app.test.ts 80・86行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/app.test.ts#L80)、[RegisterProjectEndpointTests.cs 22・45行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/Endpoints/Projects/RegisterProjectEndpointTests.cs#L22)

- **現状**　Nodeのプロジェクト一覧は件数を確認した後も projects[0]?.name.should… としており、存在必須の要素の形が読みづらい。C#のプロジェクト登録成功テストはJSONの契約も確認するが名前にJSONがない。
- **修正**　Nodeは配列件数と、単一要素が名前「開発」と空白でない文字列IDを持つことを必須の構造として表す。型引数はJSONの実行時検証として扱わない。C#は登録テスト名にJSONを明記し、IDと名前がJSON内のどのキーかをAssertに残す。一覧ケースの移動はプロジェクトHTTPテストの分離に含める。
- **維持する仕様と確認方法**　空配列、欠落ID、空白だけのID、異なる名前なら検出できること。余分なキーを拒否する保証までは新設しない。

<a name="t20"></a>

### T20　記録の開始・終了に不要な準備を狭いグループに置く

[EndTimeRecordEndpointTests.cs 55・57・80行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/Endpoints/TimeRecords/EndTimeRecordEndpointTests.cs#L55)、[endTimeRecordEndpoint.test.ts 23・110行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/api/timeRecords/endTimeRecordEndpoint.test.ts#L23)、[TimeRecordOperationsFactoryTests.cs 26行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application.Tests/TimeRecords/TimeRecordOperationsFactoryTests.cs#L26)、[timeRecordOperationsFactory.test.ts 23行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/application/timeRecordOperationsFactory.test.ts#L23)、[RecordingViewSessionTests.cs 24・40行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/RecordingViewSessionTests.cs#L24)、[TimeRecorderViewModelTests.cs 130行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/TimeRecords/TimeRecorderViewModelTests.cs#L130)、[timeRecorderViewModel.test.ts 163行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/timeRecords/timeRecorderViewModel.test.ts#L163)

- **現状**　不在IDを終了するASP.NETのケースは既存記録を用意した上で未使用の終了時刻まで設定する。Factoryは利用者ごとの記録と保存先の設定手順を展開し、セッションとViewModelでも既存の準備を手書きする箇所がある。
- **修正**　不在ID試験で残したい「別の記録がある」は記録の保存だけで用意する。二人分のFactory準備は利用者と本人の記録の対応を引数で見せ、保存先作成を補助へ。RecordingViewSessionTestsの前のセッションをテストごとに作る共通準備にし、初回一覧が主題でない終了テストは両言語の既存「初回一覧を読み込む」を利用する。
- **維持する仕様と確認方法**　他人・不在・終了済みの区別、終了時刻が期待値の場合の時計、二つのセッションそれぞれの操作と遅延応答の順序は本文に残す。Nodeの記録中だけを集めたdescribeは別条件の2ケースへ広げない。

<a name="t21"></a>

### T21　PowerShellのテスト用プロセスとリスナーの準備をケース本文から外す

[FrontendCheck.Tests.ps1 4・18・33・42・68行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/scripts/FrontendCheck.Tests.ps1#L4)、[Wait-HealthEndpoint.Tests.ps1 35・42行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/scripts/Wait-HealthEndpoint.Tests.ps1#L35)

- **現状**　FrontendCheck.Testsにはログ用プロセスの構築・パス組み立てと、二ポートの確保・片方を解放するまでの準備が、検証する操作と同じトップレベルに続く。別のシナリオの変数も見えてしまう。
- **修正**　ログ付き起動、ポート占有、手動表示を独立したテスト関数にし、ログ用一時領域や占有ポートを用意する処理だけをローカル補助にする。必須となる終了済みプロセスと実行中プロセスの区別を名前で示す。
- **維持する仕様と確認方法**　Start-LoggedCheckServer、どちらのポートが使用中か、両方を解放するタイミング、終了コードと出力・画面URLの期待値をテスト本文に残す。例外時も生成元のfinallyで自身の資源を解放する。

<a name="t22"></a>

### T22　フロントエンド起動試験の期待値をシナリオ表から読めるようにする

[Check-Frontends.Tests.ps1 199・211・226・237・265・277・295・299・345・365行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/scripts/Check-Frontends.Tests.ps1#L199)

- **現状**　ケースの実行部からはAssert関数名しか見えず、特にDLL問い合わせ順、診断の内容、異常終了時の後始末を何と比べるかが複数の関数内で再計算される。
- **修正**　起動・部分失敗・開始前の失敗ごとに、期待する問い合わせ先・開く画面・診断内容・停止対象を既存のシナリオ表か直近のケースで示す。絶対パスの組み立てや収集は補助に残し、比較箇所に実際の観測値と期待値を渡す。製品の分岐を期待値側で再実装しない。
- **維持する仕様と確認方法**　React／Blazorの違い、React固有の事前確認2件、子の終了コード・標準出力と標準エラーの扱い、後片付けを保つ。プロセスを作る側のfinallyは維持する。

## 製品コードの責務・重複・配置

<a name="r01"></a>

### R01　Reactのプロジェクト登録要求を、Reactから独立した公開操作にする

[useProjectTabs.ts 15・57行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/presentation/projects/useProjectTabs.ts#L15)、[projectRegistrationReducer.ts 59行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/presentation/projects/projectRegistrationReducer.ts#L59)、[projectTabsReducer.ts 54行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/presentation/projects/projectTabsReducer.ts#L54)、[useProjectTabs.test.ts 61・81・105・121行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/projects/useProjectTabs.test.ts#L61)、[projectRegistrationReducer.test.ts 28行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/projects/projectRegistrationReducer.test.ts#L28)、[useTimeRecorder.ts 9行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/presentation/timeRecords/useTimeRecorder.ts#L9)

- **現状**　二重送信防止、Gateway呼び出し、通常失敗と認証切れの区別、再試行を許す時点がuseProjectTabs内部のrefとコールバックに入っている。そのため、入力を保持するかだけを調べる場合にもrenderHookとactが必要になる。
- **修正**　登録操作を行うPresentationモジュールを1フックインスタンスにつき一つ用意する。呼び出し時の入力名、Gateway、既存Reducerへ通知する結果を扱い、進行中の印をfinallyで解除する。入力名・一覧・選択の正本は既存Reducerに保つ。二重送信と再試行は操作の直接テストへ、失敗後の入力・開閉・エラー種別・未追加は担当Reducerへ移す。
- **維持する仕様と確認方法**　異なる名前で返したサーバーのProjectが一覧へ届くことを一例で接続確認する。応答待ちの再描画、再マウントによる下書き・一覧・選択の破棄はフックで確認する。クリックや登録のたびに操作モジュールを作り直さない。

<a name="r02"></a>

### R02　Blazorの一覧取得失敗の判断をプロジェクトのPresentationに集約する

[App.razor 55・63・81行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Client/App.razor#L55)、[ProjectTabsViewModel.cs 37・55行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Presentation/Projects/ProjectTabsViewModel.cs#L37)、[ProjectTabsViewModelTests.cs 18行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/Projects/ProjectTabsViewModelTests.cs#L18)、[AppTests.cs 192・204・220行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/AppTests.cs#L192)

- **現状**　一覧を取得して成功状態を設定する側はProjectTabsViewModelだが、HttpRequestExceptionの場合だけ未確認と決める処理はApp.SignInにある。結果の扱いを読むのにRazorとViewModelの両方をたどる。
- **修正**　一覧用の失敗分類をPresentationの公開操作で観測できるようにする。現行のLoadAsyncの例外契約と呼び出し元を確認し、必要なら画面向け操作を別に設ける。PresentationにHTTP型が流れ込む場合はGatewayの境界で既存と同じ失敗だけを分類する。認証切れは該当セッションを失効させる側へ通知する。
- **維持する仕様と確認方法**　通常通信失敗、認証切れ、既存の対象外例外、再入時の同一要求を区別する。遅れた前利用者の応答は前のタブ状態にだけ作用すること、画面には適切な案内が一度表示されることを残す。

<a name="r03"></a>

### R03　新旧ログインセッションを判別する状態遷移を画面から移す

[App.razor 50・78・89行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Client/App.razor#L50)、[RecordingViewSession.cs 9行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Presentation/RecordingViewSession.cs#L9)、[App.tsx 30・44行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/App.tsx#L30)、[AuthenticatedTimeRecordsView.tsx 30行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/components/timeRecords/AuthenticatedTimeRecordsView.tsx#L30)、[AppTests.cs 120行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/AppTests.cs#L120)、[ReauthenticationFlowTests.cs 141行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/ReauthenticationFlowTests.cs#L141)、[ProjectListSignInFlow.test.tsx 47行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/ProjectListSignInFlow.test.tsx#L47)、[ReauthenticationFlow.test.tsx 121行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/ReauthenticationFlow.test.tsx#L121)

- **現状**　Reactは記録Gatewayを使って失効通知元を照合し、BlazorはRecordingViewSessionへの参照を照合する。ログイン、ログアウト、古い通知の扱いがそれぞれ画面にあり、一覧・記録・登録のケースが画面全体の試験になっている。
- **修正**　各クライアントのPresentationに、現在のセッション、再認証表示に必要な状態、ログイン・ログアウト・失効通知をまとめる。Reactでは現在の二つのstate更新と更新順を先にケース表に写す。Blazorでは現行の二重ログイン抑止を保つ。BlazorのRecordingViewSessionは等値演算子を上書きしないclassなので、現行の同一セッション判定は session != expiredSession で表せる。Viewはトークンや通知の受け渡しと描画を担当する。
- **維持する仕様と確認方法**　現在の通知、古い通知、ログアウト、再ログインを各実装で直接検証する。ログインボタンと案内・記録画面の切替を代表ケースとして残す。両実装で観測結果が違う組合せをこの移動で統一しない。

<a name="r04"></a>

### R04　Nodeのプロジェクトと作業記録で、認証後に操作へ渡す処理を共用する

[projectEndpoints.ts 14・21・39行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/api/projects/projectEndpoints.ts#L14)、[timeRecordEndpoints.ts 92行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/api/timeRecords/timeRecordEndpoints.ts#L92)、[bearerAuthentication.ts 18行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/api/authentication/bearerAuthentication.ts#L18)、[startTimeRecordEndpoint.test.ts 11行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/api/timeRecords/startTimeRecordEndpoint.test.ts#L11)

- **現状**　projectEndpointsのGETとPOST、timeRecordEndpointsの内部関数が、本人の解決→不明なら401→本人の操作へ、という同じ判断を持つ。変更時には経路をまたいで認証の扱いをそろえる必要がある。
- **修正**　APIのauthentication内に本人確認後に処理を呼ぶ関数を置く。既存getAuthenticatedUserにBearerの解析を任せ、成功側にUserを渡す。各経路は自分のFactoryとHTTPの結果を記述する。
- **維持する仕様と確認方法**　プロジェクトGET・POSTと記録POSTには現行の同一オリジン判定を先に適用する。記録GETは現在の経路のまま。401、403の優先順、検証器の例外の伝播、成功時のステータスとJSONを保つ。

<a name="r05"></a>

### R05　ASP.NETの認証済み操作Providerで本人解決を一度定義する

[AuthenticatedProjectOperationsProvider.cs 16行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure/Projects/AuthenticatedProjectOperationsProvider.cs#L16)、[AuthenticatedTimeRecordOperationsProvider.cs 16行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure/TimeRecords/AuthenticatedTimeRecordOperationsProvider.cs#L16)、[EndpointAuthentication.cs 7行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api/Endpoints/Authentication/EndpointAuthentication.cs#L7)、[AuthenticatedTimeRecordOperationsProviderTests.cs 35・49行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/AuthenticatedTimeRecordOperationsProviderTests.cs#L35)

- **現状**　2つのProviderが同じ検証器をawaitし、同じnull分岐の後で異なるFactory.Forを呼ぶ。トークンから本人用の操作を選ぶ手順が複製されている。
- **修正**　Infrastructureの認証部分に「トークンを検証して本人の操作を作る」処理を一つ置き、各Providerは対象のFactory.Forを渡す。既存の型付き公開入口、DIの寿命、HTTP側の401変換は維持する。
- **維持する仕様と確認方法**　有効なら対応する本人の操作、無効ならnull、検証器の障害は従来どおり伝播することと、2種のFactoryへの接続を照合する。

<a name="r06"></a>

### R06　プロジェクトの外向きJSONで公開する項目をAPI境界に置く

[GetProjectsEndpoint.cs 20行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api/Endpoints/Projects/GetProjectsEndpoint.cs#L20)、[RegisterProjectEndpoint.cs 22行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api/Endpoints/Projects/RegisterProjectEndpoint.cs#L22)、[ASP.NET/ProjectResponse.cs 6行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api/Endpoints/Projects/ProjectResponse.cs#L6)、[ASP.NET/TimeRecordResponseMapper.cs 8行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api/Endpoints/TimeRecords/TimeRecordResponseMapper.cs#L8)、[projectEndpoints.ts 23・41行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/api/projects/projectEndpoints.ts#L23)、[projectOperations.ts 14行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/projectOperations.ts#L14)

- **現状**　C#は登録と一覧で同じIdとNameの転記を別々に持つ。NodeはDomainのProjectを直接sendし、公開項目がDomainの列挙可能なプロパティに依存する。
- **修正**　C#は既存Mapperlyの型別変換の例に合わせ、登録結果・取得結果からProjectResponseへ変換する入口をまとめる。NodeはAPI内の小さな変換で現在のnameとidだけを返し、一覧にも同じ変換を使う。既存のJSON表現を独立にテストする。
- **維持する仕様と確認方法**　登録結果の必須IDと一覧結果のnullableなIDは別契約として保つ。既存のステータス、プロパティ名、一覧順、各実装でnull／省略される条件、具体化のタイミングを確認する。

<a name="r07"></a>

### R07　Nodeの利用者別保存先を取得・初期化する判断を一つにする

[inMemoryUserProjectRepositoryProvider.ts 14行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/infrastructure/projects/inMemoryUserProjectRepositoryProvider.ts#L14)、[inMemoryUserTimeRecordRepositoryProvider.ts 15行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.ts#L15)、[userProjectRepositoryProvider.ts 10行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/userProjectRepositoryProvider.ts#L10)、[inMemoryUserTimeRecordRepositoryProvider.test.ts 31行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.test.ts#L31)、[inMemoryUserProjectRepositoryProvider.test.ts 5行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/infrastructure/projects/inMemoryUserProjectRepositoryProvider.test.ts#L5)

- **現状**　プロジェクト・記録が別々にMapの検索、初回生成、IDによる登録を行う。プロジェクト側では一人分の配列とリポジトリの実装まで検索処理に入っている。
- **修正**　Node Infrastructure内に、既存のMap・利用者ID・初回生成関数を受け取る小さな共通処理を置く。プロジェクト保存先の生成は独立した関数へ。Mapは機能・Providerインスタンスごとに持ち、記録側は既存のRepositoryを生成する。
- **維持する仕様と確認方法**　同じIDでの継続、異なる利用者と別アプリ間の隔離、一覧のコピーと登録順、初回だけの生成を確かめる。C#は既にConcurrentDictionary.GetOrAddで同じ意味を直接表している。

<a name="r08"></a>

### R08　NodeのApplicationと対応テストを業務ごとの階層にそろえる

[projectOperations.ts 6行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/projectOperations.ts#L6)、[timeRecordOperations.ts 11行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/timeRecordOperations.ts#L11)、[projectRepository.ts 4行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/projectRepository.ts#L4)、[timeRecordRepository.ts 7行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/timeRecordRepository.ts#L7)、[projectOperationsFactory.ts 6行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/projectOperationsFactory.ts#L6)、[timeRecordOperationsFactory.ts 6行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/timeRecordOperationsFactory.ts#L6)、[userProjectRepositoryProvider.ts 5行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/userProjectRepositoryProvider.ts#L5)、[userTimeRecordRepositoryProvider.ts 5行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/userTimeRecordRepositoryProvider.ts#L5)、[databaseTimeRecordRepository.ts 5行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/infrastructure/databaseTimeRecordRepository.ts#L5)、[projectOperations.test.ts 5行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/application/projectOperations.test.ts#L5)、[timeRecordOperations.test.ts 21行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/application/timeRecordOperations.test.ts#L21)、[Node/eslintBoundaries.test.ts 14行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/architecture/eslintBoundaries.test.ts#L14)、[projectOperationsFactory.test.ts 5行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/application/projectOperationsFactory.test.ts#L5)、[timeRecordOperationsFactory.test.ts 16行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/application/timeRecordOperationsFactory.test.ts#L16)、[Node/databaseTimeRecordRepository.integration.test.ts 7行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/databaseTimeRecordRepository.integration.test.ts#L7)、[Node/databaseTimeRecordRepository.integration.test.ts 6行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/infrastructure/timeRecords/databaseTimeRecordRepository.integration.test.ts#L6)

- **現状**　Application直下にプロジェクトと作業記録の2組のOperations・Factory・Repository・ユーザー別Providerが混在する。InfrastructureにはtimeRecords階層があるがDB用Repositoryはその外にある。
- **修正**　NodeのapplicationにprojectsとtimeRecordsを設け、各4モジュールを対応する側へ移す。Applicationの単体テストを同じ構造へ、DB用Repositoryとその単体の契約テストを作業記録の階層へそろえる。アプリ全体・複数インスタンス経路を扱う統合テストは入口を明記して残す。
- **維持する仕様と確認方法**　import/export、ESMの.js指定、ESLintの許可・違反例のサンプル、Vitestでの発見、通常・integration・Skipの分類を保持する。パッケージ境界と他クライアントの配布構成は維持する。

<a name="r09"></a>

### R09　Reactの配信サーバーで、経路選択とAPI中継を分ける

[server.mjs 8・14・20行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/server.mjs#L8)、[productionServer.test.ts 11・79行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/productionServer.test.ts#L11)

- **現状**　HTTPサーバー生成のコールバックが、静的ファイルの設定、転送先解決、HTTP／HTTPSの選択、ヘッダー転送、ストリーム、上流エラー応答を一度に扱う。
- **修正**　既存のAPI転送ブロックを同じモジュール内の名前付き処理にし、サーバーの本文では/api/の判定とどちらへ渡すかを読めるようにする。静的配信は既存のserve-handlerに任せる。
- **維持する仕様と確認方法**　上流に渡すmethod・path・query・Host、本文のストリーム、上流status／headers、現行の502を保つ。静的ファイル・ルートのクエリ・成果物の配信も既存試験で照合する。

<a name="r10"></a>

### R10　BlazorのGoogleボタン描画を早期returnで読めるようにする

[AuthenticationControls.razor 39・47・49・61行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Authentication/AuthenticationControls.razor#L39)、[AuthenticationControlsTests.cs 27・78・90行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/Authentication/AuthenticationControlsTests.cs#L27)

- **現状**　OnAfterRenderAsyncが「未ログイン→描画が必要→描画→JS例外→再描画」を多重のifに入れている。描画を試みる条件が二段に分かれている。
- **修正**　冒頭で「ログイン中、または描画不要なら戻る」とまとめ、その後にフラグ解除、描画、例外時の案内を順に並べる。OnParametersSet・ログアウトから描画を予約するタイミングは維持する。
- **維持する仕様と確認方法**　同じ状態での再描画は1回、再ログイン入口が必要な場合は再描画、JS例外時に案内を表示することを確認する。

## 開発スクリプト・配備設定

<a name="s01"></a>

### S01　公開用イメージ名と配備先の対応を一つの表にする

[Deploy-AzureDemo.ps1 19・28・37行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Deploy-AzureDemo.ps1#L19)、[Publish-AzureImages.ps1 41・48行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Publish-AzureImages.ps1#L41)、[Common.ps1 15行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/azure/Common.ps1#L15)

- **現状**　4イメージのリポジトリ名が既存イメージ確認・タグ付きURL組み立て・ビルド／pushの各所にあり、プレビューでは同じ種別から別のアプリキーを引いている。
- **修正**　Azureスクリプトが共用するデータとして、種別、リポジトリ名、Dockerfile、プレビューで問い合わせる既存アプリ、クライアントIDをビルド引数に使うかを4行で定義する。各処理は必要な列だけ読む。
- **維持する仕様と確認方法**　タグあり、既存イメージ、タグなしプレビューの3経路で、現行と同じ4参照が同じ配備先へ入ることをダミーコマンドで比較する。実配備もpushも検証の前提にしない。

<a name="s02"></a>

### S02　Bicepの4つの公開画面をクライアント別の共通設定で定義する

[apps.bicep 19・32・40・48・56・82行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/infra/azure/apps.bicep#L19)、[Test-AzureDemo.ps1 8行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Test-AzureDemo.ps1#L8)

- **現状**　Blazorの2構成、Reactの2構成で、それぞれ同じimage・port・external・env・proxyKeyを二重定義する。公開URLにも同じ4構成を改めて列挙している。
- **修正**　BlazorとReactごとの共通値をまとめ、4件の配備定義には画面の設定名と接続先バックエンド名を明示する。公開URLはその公開画面の定義から現在と同じ順に生成する。
- **維持する仕様と確認方法**　アプリ名、モジュール名と展開順、内部API 2件・公開画面4件、2×2の中継先、各画面固有のスケール値を照合する。Bicepのコンパイル結果と構成値を比較する。

<a name="s03"></a>

### S03　Docker実行環境の選択とビルドパスの変換を共用する

[Build-ReactNodeImages.ps1 6・13・21行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Build-ReactNodeImages.ps1#L6)、[Test-ReactNodeContainers.ps1 3・10・31行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Test-ReactNodeContainers.ps1#L3)、[Publish-AzureImages.ps1 20・28行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Publish-AzureImages.ps1#L20)、[Invoke-DockerCompose.ps1 10行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Invoke-DockerCompose.ps1#L10)

- **現状**　WindowsならWSL、その他はネイティブDockerという分岐とルートパスの変換が、ローカルビルド・コンテナ確認・Azure公開に繰り返される。ビルド対象2件はローカルと確認用でも重なる。
- **修正**　共通化するのはホストに対応したパス解決とDocker起動の部分。各入口が指定するディストリビューション・タグ・ビルド対象・エラー文を明示的に渡す。Azureの一時認証ディレクトリと標準入力、Composeのroot指定はその用途の入口に残す。
- **維持する仕様と確認方法**　引数・終了コード・標準出力の伝播、認証設定の寿命、途中失敗時の既成資源だけの後片付けを比較する。片方のローカルイメージを作った後に次が失敗する場合も保つ。

<a name="s04"></a>

### S04　Azure初期設定を、事前の照合と個別の設定操作として読めるようにする

[Initialize-AzureDemo.ps1 29・40・60・68・75・85・91行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Initialize-AzureDemo.ps1#L29)

- **現状**　初期設定のトップレベルにOIDC subjectの解決、既存Environmentの規則検査、プレビュー、Environment準備、Azure資源と権限、変数登録が連続し、途中までどの情報が読み取り専用か追いにくい。
- **修正**　subjectの解決とEnvironmentの検査を値を返すローカル関数にする。プレビューの分岐を本文に残し、その後の環境準備・権限設定・変数登録を名前のついた処理として順に読む形にする。
- **維持する仕様と確認方法**　既存環境・404・それ以外の失敗を区別し、現行の許容条件、途中停止、プレビュー時の照会・変更の境界、実行順序を代役で確認する。

<a name="s05"></a>

### S05　CIの検証用と配備用でBicepの指定版を共用する

[ci-cd.yml 34・65行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/.github/workflows/ci-cd.yml#L34)

- **現状**　同じワークフローのverifyとdeployがv0.49.2を個別に埋め込むため、片方だけ更新できてしまう。
- **修正**　ワークフロー内にBicepのバージョンを一度定義し、別ランナーで実行する2つのinstallステップから参照する。
- **維持する仕様と確認方法**　両ジョブが同じ値を解決し、検証は2テンプレートをbuildし、配備ジョブは従来の成功条件で実行されることを確認する。

## 言語別の記法・ドキュメントコメント

<a name="c01"></a>

### C01　リポジトリ内で意味名にできるHTTPステータスをそろえる

[server.mjs 20行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/server.mjs#L20)、[timeRecordEndpoints.integration.test.ts 35・52行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/timeRecordEndpoints.integration.test.ts#L35)、[productionServer.test.ts 19・40・82・93・106・120・134行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/productionServer.test.ts#L19)、[Initialize-AzureDemo.ps1 46行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Initialize-AzureDemo.ps1#L46)、[Test-AzureDemo.ps1 16行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Test-AzureDemo.ps1#L16)、[Test-ReactNodeContainers.ps1 68・73・78行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Test-ReactNodeContainers.ps1#L68)、[Wait-HealthEndpoint.ps1 12行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Wait-HealthEndpoint.ps1#L12)

- **現状**　Node実行環境のテストや中継で200・201・502を直接記述し、PowerShellでも200・404が残る。同じリポジトリの隣の境界ではステータス名を使う。
- **修正**　Node環境では既に利用中のnode:http2の定数を使う。PowerShellでは既存の[int][System.Net.HttpStatusCode]の対応メンバーを使う。ブラウザ用Reactの認証クライアントは401にローカルな意味名を付けており、それだけのためにNode依存を持ち込まない。
- **維持する仕様と確認方法**　数値を返すAPIと文字列になり得るCLIの値は現行の比較結果を維持する。Skipの永続化テストは解除しない。

<a name="c02"></a>

### C02　C#の一覧の投影・絞り込みを読みやすいクエリにそろえる

[GetProjectsEndpoint.cs 20行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api/Endpoints/Projects/GetProjectsEndpoint.cs#L20)、[ProjectApiClient.cs 24行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure/Projects/ProjectApiClient.cs#L24)、[TimeRecorderViewModel.cs 34行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Presentation/TimeRecords/TimeRecorderViewModel.cs#L34)、[ProjectOperationsTests.cs 41・54行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application.Tests/Projects/ProjectOperationsTests.cs#L41)、[TimeRecorderPanelTests.cs 64行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecorderPanelTests.cs#L64)、[ProjectApiClientTests.cs 95行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure.Tests/Projects/ProjectApiClientTests.cs#L95)

- **現状**　Projectsの一覧にSelect→ToArrayを入れ子にした箇所や、プロジェクトIDのWhereをコレクション式に一行で埋めた箇所がある。
- **修正**　複数の役割が重なった投影と絞り込みはfrom／where／selectを別行にし、必要な境界でだけ配列化する。テストの短い投影は期待値を読む利点があるか個別判断する。
- **維持する仕様と確認方法**　取得順・具体化・null比較を維持する。ToDomainのようにメソッドグループ一つで十分に明確な箇所に、新しい一時変数を作らない。

<a name="c03"></a>

### C03　C#の複数行の代入・引数の境界をそろえる

[DatabaseTimeRecordRepository.cs 47行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure/TimeRecords/DatabaseTimeRecordRepository.cs#L47)、[ProjectApiClient.cs 22・35・39行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure/Projects/ProjectApiClient.cs#L22)、[RegisterProjectEndpointTests.cs 91行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/Endpoints/Projects/RegisterProjectEndpointTests.cs#L91)、[InMemoryUserTimeRecordRepositoryProviderTests.cs 55行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/InMemoryUserTimeRecordRepositoryProviderTests.cs#L55)、[TimeRecordRepositoryContractTests.cs 110行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/TimeRecordRepositoryContractTests.cs#L110)、[GoogleSignInButtonRendererTests.cs 32行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/GoogleSignInButtonRendererTests.cs#L32)、[ProjectRegistrationDialogTests.cs 99行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/Projects/ProjectRegistrationDialogTests.cs#L99)、[TimeRecordListViewTests.cs 42行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecordListViewTests.cs#L42)、[ProjectRegistrationViewModelTests.cs 23行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/Projects/ProjectRegistrationViewModelTests.cs#L23)

- **現状**　手書きの.csを構文木で確認すると、この11か所の初期化子では複数行の右辺の最初の式が = と同じ行にある。とくにawait呼び出しや生成式に続く初期化子では、インデントが何に掛かるか読み取りにくい。
- **修正**　対象を触る単位で = の直後を改行し、右辺全体を1段下げる。引数列を分けるときは開き括弧直後で改行し、オブジェクト初期化子は生成式にそろえる。単純な1行式は維持する。
- **維持する仕様と確認方法**　式の評価順、usingによる寿命、値の型とMoqの式木を維持する。既存の書式整備と重なる箇所は同じ変更として扱う。

<a name="c04"></a>

### C04　属性付きrecordでJSON属性と各引数を同じ行に対応付ける

[ProjectRegistrationRequest.cs 7行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure/Projects/ProjectRegistrationRequest.cs#L7)、[Blazor/ProjectResponse.cs 8行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure/Projects/ProjectResponse.cs#L8)、[HealthEndpointTests.cs 35行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/Endpoints/Health/HealthEndpointTests.cs#L35)

- **現状**　JsonRequiredを付けたrecordの引数が型宣言と同じ行にあり、ProjectResponseではIDと名前のどちらが必須なのかを追いにくい。
- **修正**　開き括弧の直後を改行し、一行につき一つの引数を書く。propertyへの属性と対象の引数は同じ行に置く。
- **維持する仕様と確認方法**　プロパティ名、順序、属性のターゲットおよびJSONの欠落・nullの扱いを保つ。

<a name="c05"></a>

### C05　IntelliSenseで役割を確認できるよう、欠けたXMLコメントとJSDocを補う

[ASP.NET/AssemblyReferenceInspectorTests.cs 7・10行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/AssemblyReferenceInspectorTests.cs#L7)、[Domain/eslint.config.js 6・7・8行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/domains/typescript/eslint.config.js#L6)、[React/eslint.config.js 8・9行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/eslint.config.js#L8)、[server.mjs 6・7・8・14・15・16行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/server.mjs#L6)、[GoogleSignInButton.tsx 16行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/components/authentication/GoogleSignInButton.tsx#L16)、[render-google-button.js 1・2・3行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/libraries/web-ui/render-google-button.js#L1)、[Node/eslintBoundaries.test.ts 6・17・26・37行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/architecture/eslintBoundaries.test.ts#L6)、[GoogleSignInButton.test.tsx 52行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/components/authentication/GoogleSignInButton.test.tsx#L52)、[startup.test.tsx 5・8・53・66・67・70・73・74行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/startup.test.tsx#L5)、[render-google-button.test.ts 2・70・74・75行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/libraries/web-ui/render-google-button.test.ts#L2)

- **現状**　C#のAssemblyReferenceInspectorTestsの型とテストメソッドにはXMLコメントがない。TS・JS側でも、配信サーバーの転送先、共有Googleボタンの状態、ログイン試験のコールバック、境界検査の結果など、エディターに説明が出ない宣言がある。
- **修正**　C#は型に依存検査の目的、メソッドに検出すべき直接依存を書く。TS・JSは各リンクにある宣言へJSDocを付ける。特に共有Googleボタンは初期化の寿命・通知先の切替・古い応答を識別する値を、起動テストはどの要求とログイン回の値を扱うかを記す。別項目で移動・削除する宣言は移動後の配置で確認する。
- **維持する仕様と確認方法**　基準版ではC#の上記2宣言と、TS・JSの9ファイルで名前のある37宣言を特定した。同じ行の分割代入や型リテラルの各メンバーも含む。修正後は型検査とテストに加え、対象シンボルに対応する説明を確認する。

## 検証と適用順

- 先に[T02 認証付きHTTPの共通準備](#t02)を整えると、[T01 プロジェクト経路](#t01)で、ヘッダーの有無・要求・JSONの期待値を見せたまま準備を短くできる。[T18 正常応答の代役](#t18)は独立して進められる。
- [R01 登録操作](#r01)・[R02 一覧の失敗判断](#r02)・[R03 セッション失効](#r03)は、担当する境界で旧テストと同じ入力・操作順・期待結果を確認してから、[T09 画面側の重複](#t09)を整理する。行・分岐カバレッジは移管前後を比べ、HTTP・画面への代表的な接続が実際に残ることを確かめる。
- [T14 TimeRecordの等価性](#t14)は、基準版のDomainソースを使い.NET SDK 11.0.100で4条件を実行した。識別子・開始・終了が同じとき、両方とも所属なしと同じProject参照は等しく、片方だけ所属ありと同じIDの別Project参照は等しくなかった。所属ありの新たな等価性仕様を決める場合は別途判断する。
- 上記以外の修正案は、ソース、対応テスト、呼び出し元の静的な照合に基づく。C#の複数行の初期化子はRoslynの構文木、TS・JSのコメントはコンパイラがシンボルに対応付ける説明も使って確認した。基準コミットのCIではverifyとdeployが成功した。今回の差分はレビュー文書のみで、全テスト・ビルド・カバレッジの再計測は行っていない。テスト削除時の網羅性は実装時に測定する。[基準版のCI](https://github.com/HrmsTrsmgs/kizamu/actions/runs/46718616152/job/142897519867)
- 判定には、Kizamuの技術別指示と既存のテスト規約を使用した。上記の指摘は既存規約の適用と、その具体的な実装案として扱う。[Kizamu固有の指示](../docs/ai-instructions/kizamu.md)・[テストの記述方針](../docs/testing-style.md)

<a name="second-review"></a>

## 第2回の全行レビュー

同じ基準版 `49bce6e` の405ファイル・19,736行を再度通読し、既存の指摘と実装・テスト・呼び出し元を照合した。初回42件に独立した修正6件を加え、修正単位は計48件。既存12件には対象行と手順を補った。テスト24件、製品コード11件、スクリプト・配備設定7件、記法・コメント・静的診断6件。別に、テスト補助の動作差1件と依存宣言の検討事項1件を記録した。

### 同じ理由の指摘をまとめた件数

同じ手順を別の場所にも適用する場合は同じ番号に追記した。下表では各番号を主な変更理由で一度だけ数える。例えばT23はテスト準備、T24は保証する境界の整理に含む。

| 主な変更理由 | 修正単位 | 該当項目 |
| --- | ---: | --- |
| 確認したい仕様に関係しない準備を本文から外し、各テストの前提を独立させる | 13 | [T02](#t02)、[T03](#t03)、[T05](#t05)、[T06](#t06)、[T07](#t07)、[T11](#t11)、[T12](#t12)、[T15](#t15)、[T16](#t16)、[T18](#t18)、[T20](#t20)、[T21](#t21)、[T23](#t23) |
| 結果を決める公開境界で検証し、上位には固有の接続を残す | 7 | [T01](#t01)、[T04](#t04)、[T09](#t09)、[T10](#t10)、[T13](#t13)、[T17](#t17)、[T24](#t24) |
| テスト名と期待値から外部仕様が読み取れるようにする | 4 | [T08](#t08)、[T14](#t14)、[T19](#t19)、[T22](#t22) |
| 同じ理由で変わる処理・設定を一度だけ定義する | 10 | [R04](#r04)、[R05](#r05)、[R06](#r06)、[R07](#r07)、[S01](#s01)、[S02](#s02)、[S03](#s03)、[S05](#s05)、[S06](#s06)、[S07](#s07) |
| 判断と状態を担当する型・処理へ集め、呼び出し元の流れを読めるようにする | 7 | [R01](#r01)、[R02](#r02)、[R03](#r03)、[R09](#r09)、[R10](#r10)、[R11](#r11)、[S04](#s04) |
| 実装とテストを対応する機能のディレクトリへ置く | 1 | [R08](#r08) |
| 言語・ツールの規約に合わせ、意図を宣言・コメントに明示する | 6 | [C01](#c01)、[C02](#c02)、[C03](#c03)、[C04](#c04)、[C05](#c05)、[C06](#c06) |
| **合計** | **48** | |

### 追加する修正

<a name="t23"></a>

#### T23　ポート設定のテストを実行元の `HOST` から独立させる

- **現状**　2ケースは `PORT` だけを指定し、`listen` に渡るホストも `localhost` と比較する。製品は `HOST` を尊重するので、開発環境の値だけで同じテストが失敗する。
- **修正**　このファイルの `beforeEach` に `vi.stubEnv('HOST', undefined)` を置く。既存の `afterEach` が元の環境を復元する。本文の表には `PORT` 未設定なら5213、`5313` を指定すれば5313という対応を残す。ホストの指定自体は既存の起動テストが実プロセスで検証している。
- **確認**　基準版の同じ2ケースを実行し、`HOST` が存在しないと2件成功、`HOST=127.0.0.1` では2件ともホスト名の比較で失敗した。両条件ともポートは期待値どおりだった。修正後は両条件で各2件が通ることを確認する。 [serverConfiguration.test.ts 22行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/serverConfiguration.test.ts#L22)、[serverConfiguration.test.ts 52行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/serverConfiguration.test.ts#L52)、[server.ts 8行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/server.ts#L8)、[serverStartup.test.ts 19行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/serverStartup.test.ts#L19)

<a name="t24"></a>

#### T24　取得済みの記録一覧を誰が確定するかに合わせてテストを整理する

- **現状**　.NETとNodeのApplicationテストは、代役に最初から二つの別の配列を用意して2回の取得結果を比較する。これで分かるのは返却データの切り替わりまでで、同一の保存内容が後から変わった際に、どのコードが最初の一覧を保つかは表せていない。
- **修正**　.NETでは既存の `保存済みの一覧を用意する` に1件を持つ可変の `List<TimeRecord>` を渡し、最初の `GetRecords()`、同じリストへの2件目の追加、次の `GetRecords()` の順を本文に書く。最後に両方の返却配列を独立した期待値と照合する。NodeのApplication側は「毎回 `all()` を呼び、その回の応答を返す」という名前・検証にする。追加・更新後の取得済み配列の独立性は既存の保存契約テストに集約する。
- **確認**　.NETの `All` は保存順の列挙を提供し、Applicationが返却配列を具体化する。Nodeでは `all()` 自身が取得時点の配列を返し、Applicationは委譲する。初回に1件、次回に2件、Node保存先で更新しても最初の配列は取得時点の値、という各観測を担当境界に残す。 [TimeRecordOperationsTests.cs 136行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application.Tests/TimeRecords/TimeRecordOperationsTests.cs#L136)、[TimeRecordOperationsTests.cs 154行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application.Tests/TimeRecords/TimeRecordOperationsTests.cs#L154)、[TimeRecordOperations.cs 40行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordOperations.cs#L40)、[ITimeRecordRepository.cs 15行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/ITimeRecordRepository.cs#L15)、[decisions.md 213行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/docs/decisions.md#L213)、[timeRecordOperations.test.ts 118行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/application/timeRecordOperations.test.ts#L118)、[timeRecordOperations.ts 49行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/timeRecordOperations.ts#L49)、[timeRecordRepository.ts 20行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/timeRecordRepository.ts#L20)、[timeRecordRepositoryContract.ts 57行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/infrastructure/timeRecords/timeRecordRepositoryContract.ts#L57)

<a name="r11"></a>

#### R11　Blazorの作業時間で、時計を読む条件をPresentationの表示処理に置く

- **現状**　Razorの一つの `<span>` 内で、時計を読む条件、Domainの `DurationAt` 呼び出し、日本語への書式変換を重ねている。「終了済みなら時計を読まない」という表示側の判断を確認するために、現在はbUnitで画面を描画する。
- **修正**　既存の `TimeRecordTimesFormatter` に記録と `TimeProvider` を受ける作業時間表示用の入口を設ける。終了時刻があればそれを基準にし、記録中だけ現在時刻を読み、時間差は `TimeRecord.DurationAt`、文字列化は既存の `FormatDuration(TimeSpan)` に任せる。Razorにはその表示値の出力を残す。既存タイマーの生成・破棄を移す必要はない。
- **確認**　偽時計を使い、終了済みで読み取り0回、記録中で現在時刻に対応する文字列、90分59秒から1秒進めると表示が変わることを直接照合する。画面側には指定欄への描画とタイマーによる再描画・停止を残す。時間差の式をPresentationに再実装しない。 [TimeRecordTimesView.razor 22行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Client/TimeRecords/TimeRecordTimesView.razor#L22)、[TimeRecord.cs 66行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/domains/dotnet/Kizamu.Domain/TimeRecord.cs#L66)、[TimeRecordTimesFormatter.cs 17行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Presentation/TimeRecords/TimeRecordTimesFormatter.cs#L17)、[TimeRecordTimesViewTests.cs 96行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecordTimesViewTests.cs#L96)、[TimeRecordTimesViewTests.cs 112行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecordTimesViewTests.cs#L112)、[TimeRecordTimesViewTests.cs 125行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecordTimesViewTests.cs#L125)、[TimeRecordTimesFormatterTests.cs 21行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/TimeRecords/TimeRecordTimesFormatterTests.cs#L21)

<a name="s06"></a>

#### S06　AzureとGitHubのCLIへ渡す一時JSONの寿命を一か所で管理する

- **現状**　`Invoke-GitHubBody` と `Invoke-AzureTemplate` が、それぞれランダム名の作成、JSONの書き込み、CLI呼び出し、`finally` での削除を持つ。ファイル形式・削除手順を確認するときに2実装を読む必要がある。
- **修正**　既存の `scripts/azure/Common.ps1` に、データ・既存の変換深度・処理を受け取る一時JSON用の補助を置く。作成したパスを処理へ渡して `finally` で自分が作ったファイルだけを削除する。GitHubの本文（深度10）とAzureの `parameters` の包み方（深度20）、`--input` と `--parameters`、preview分岐、コマンド固有の出力処理は呼び出し側に残す。
- **確認**　CLIの代役で、実行中にUTF-8のJSONを読めること、成功時・例外時の双方で使用後に一時ファイルが消えること、例外と従来の標準出力が呼び出し側へ届くことを照合する。外部の環境を変更せずに確認できる。 [Initialize-AzureDemo.ps1 19行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Initialize-AzureDemo.ps1#L19)、[Initialize-AzureDemo.ps1 69行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/Initialize-AzureDemo.ps1#L69)、[Common.ps1 25行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/azure/Common.ps1#L25)、[Common.ps1 35行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/azure/Common.ps1#L35)

<a name="s07"></a>

#### S07　Ubuntuセットアップでパッケージの導入判定を一度だけ記述する

- **現状**　Docker本体を確認する分岐と競合パッケージを探すループが、`dpkg-query` の成否・出力から「導入済み」を決める同じパイプラインを持つ。
- **修正**　このシェルスクリプト内にパッケージ名を一つ取る `is_package_installed` を置く。元のクエリ、標準エラーの扱い、`install ok installed` の判定をそこへ移す。本文は `docker-ce` がないときだけ競合一覧を順に見る形にする。
- **確認**　コマンドを代役にし、Docker導入済み、Docker未導入で競合あり、どちらも未導入の3条件で、終了コード、後続のセットアップへ進む条件、処理順を比べる。実際にパッケージをインストールする必要はない。 [setup-wsl-ubuntu.sh 14行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/setup-wsl-ubuntu.sh#L14)、[setup-wsl-ubuntu.sh 16行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/setup-wsl-ubuntu.sh#L16)、[setup-wsl-ubuntu.sh 21行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/setup-wsl-ubuntu.sh#L21)、[setup-wsl-ubuntu.sh 30行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/scripts/setup-wsl-ubuntu.sh#L30)

<a name="c06"></a>

#### C06　作業記録の変換で、結果型に含めない `Project` をMapperlyに明示する

- **現状**　ReleaseでApplicationをビルドした際、`TimeRecord.Project` に対応する出力がないという `RMG020` が開始・終了・取得の3変換で発生した。現在の3結果型は識別子と時刻だけを公開しており、同じマッパーは `IsRecording` など他の意図した非対応項目を既に列挙している。
- **修正**　現在の3結果型への各変換に、既存の記法で `[MapperIgnoreSource(nameof(TimeRecord.Project))]` を明示する。Domainの所属やHTTPの応答を増減させず、対象メンバーだけに理由を限定する。
- **確認**　Applicationを非増分でビルドし、今回観測した3件の `RMG020` が消えることを確認する。開始・終了・一覧の識別子、時刻、順序とHTTPの既存JSONは対応するテストで比較する。 [TimeRecordResultMapper.cs 11行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordResultMapper.cs#L11)、[TimeRecordResultMapper.cs 16行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordResultMapper.cs#L16)、[TimeRecordResultMapper.cs 21行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordResultMapper.cs#L21)、[TimeRecord.cs 50行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/domains/dotnet/Kizamu.Domain/TimeRecord.cs#L50)、[StartTimeRecordResult.cs 8行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/StartTimeRecordResult.cs#L8)、[EndTimeRecordResult.cs 9行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/EndTimeRecordResult.cs#L9)、[GetTimeRecordResult.cs 9行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/GetTimeRecordResult.cs#L9)

### 既存項目への追記

- **[T01](#t01)**　Nodeの記録永続化テストは、本人を返すために具象のGoogle検証器を作ってから `verify` を差し替えている。`createApp` が受け取る `IdTokenVerifier` を満たす代役を準備し、アプリ再作成の前後に同じ利用者を返す。本文には記録開始、最初のアプリの終了、新しいアプリでの取得、ID・時刻・一覧の照合を残す。永続化待ちの `test.skip` は継続する。 [timeRecordEndpoints.integration.test.ts 12行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/timeRecordEndpoints.integration.test.ts#L12)、[timeRecordEndpoints.integration.test.ts 43行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/timeRecordEndpoints.integration.test.ts#L43)、[app.ts 18行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/app.ts#L18)、[app.test.ts 13行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/app.test.ts#L13)

- **[T02](#t02)**　C#の有効期限の直前・一致・直後と期限欠落のテストでも、クラス共通の署名鍵と公開鍵用 `HttpClient` を受け取る。実際には署名検証済みペイロードと時計を渡した別の検証器を使う。この4入力を署名用フィクスチャに依存しないグループへ移し、鍵とクライアントの生成・破棄を署名付き入力のグループに閉じる。期限の差 `-1 / 0 / +1` tick と、期限を省いたペイロードは本文またはケース表で明示する。 [GoogleIdTokenVerifierTests.cs 22行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/Authentication/GoogleIdTokenVerifierTests.cs#L22)、[GoogleIdTokenVerifierTests.cs 87行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/Authentication/GoogleIdTokenVerifierTests.cs#L87)、[GoogleIdTokenVerifierTests.cs 103行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/Authentication/GoogleIdTokenVerifierTests.cs#L103)、[GoogleIdTokenVerifierTests.cs 143行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/Authentication/GoogleIdTokenVerifierTests.cs#L143)

- **[T03](#t03)**　Nodeのプロジェクト用Factoryテストの保存先には `add` しかない。`for: vi.fn()` が型を失い、製品の `ProjectRepository` に必須の `all()` が欠けても通る。既存のプロジェクト用テスト準備を両テストから使える位置に置き、`add`・`all` は `ProjectRepository` の各シグネチャ、`for` は `UserProjectRepositoryProvider['for']` で型付けする。本人を渡す操作、保存された名前、要求回数は本文で検証する。記録側に型付きの実例がある。 [projectOperationsFactory.test.ts 9行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/application/projectOperationsFactory.test.ts#L9)、[projectRepository.ts 9行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/application/projectRepository.ts#L9)、[projectOperations.test.ts 78行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/application/projectOperations.test.ts#L78)、[timeRecordOperationsFactory.test.ts 11行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/application/timeRecordOperationsFactory.test.ts#L11)、[createTimeRecordRepositoryMock.ts 5行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/test/createTimeRecordRepositoryMock.ts#L5)

- **[T06](#t06)**　Blazorの作業記録でも一覧の保留応答を返す `Setup(...).Returns(response)` が画面テスト2ファイルで一致し、失敗応答の設定も重なる。記録用の既存 `TimeRecordGatewayMocks` に保留応答と例外を渡す設定を置く。遅い応答を完了する時点と例外の種類はケース側に残す。T09でケースを減らした後も共用される設定だけを移す。 [ReauthenticationFlowTests.cs 167行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/ReauthenticationFlowTests.cs#L167)、[ReauthenticationFlowTests.cs 179行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/ReauthenticationFlowTests.cs#L179)、[TimeRecorderViewTests.cs 109行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecorderViewTests.cs#L109)、[TimeRecorderViewTests.cs 117行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecorderViewTests.cs#L117)、[TimeRecordGatewayMocks.cs 20行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecordGatewayMocks.cs#L20)

- **[T08](#t08)**　Blazorの時刻表示とReactの時刻フックでは、実装と同じフォーマッターで期待値を計算する。日本時間の表示例は `2026/08/01 18:00` と `2026/08/01 19:30`、分の境界で変わる表示は `1時間30分` と `1時間31分` と直接書く。終了後に時計を進めても表示が変わらないことや、開始と終了の欄の取り違えを引き続き検出する。書式の詳細な表は専用テストに残す。初回T08で挙げた `records.find(...)` があるのは認証エラーのケースだけで、通常失敗のケースは既に一覧を直接比較している。 [TimeRecordTimesViewTests.cs 44行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecordTimesViewTests.cs#L44)、[TimeRecordTimesViewTests.cs 96行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecordTimesViewTests.cs#L96)、[useTimeRecordTimes.test.ts 47行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/timeRecords/useTimeRecordTimes.test.ts#L47)、[useTimeRecordTimes.test.ts 68行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/timeRecords/useTimeRecordTimes.test.ts#L68)、[TimeRecordTimesFormatterTests.cs 14行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/TimeRecords/TimeRecordTimesFormatterTests.cs#L14)、[formatTimeRecordTimes.test.ts 17行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/timeRecords/formatTimeRecordTimes.test.ts#L17)、[timeRecorderViewModel.test.ts 254行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/timeRecords/timeRecorderViewModel.test.ts#L254)、[timeRecorderViewModel.test.ts 262行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/presentation/timeRecords/timeRecorderViewModel.test.ts#L262)

- **[T09](#t09)**　Blazorの初回ログインのBearerテストは、再ログインテストの最初の要求までと入力・経路・期待値が同じ。「初回は最初のトークン、ログアウトを挟んだ次回は新しいトークンを送る」という一連の接続テストにまとめる。各GETが1回であること、再描画を待ってから次のトークンを渡す順序は本文に残す。2回とも同じトークンを送る変更を検出できることを確かめる。 [GoogleSignInFlowTests.cs 36行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/GoogleSignInFlowTests.cs#L36)、[GoogleSignInFlowTests.cs 48行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/GoogleSignInFlowTests.cs#L48)、[GoogleSignInFlowTests.cs 55行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/GoogleSignInFlowTests.cs#L55)

- **[T11](#t11)**　React配信サーバーとNode業務APIのテストは別々の `waitForListeningUrl` を持つ。受け付けるストリーム、行が確定する条件、期限と診断文が違う。Reactの起動準備を切り出すときは15秒の期限、終了時の診断とプロセスツリーの後始末を維持する。Node側の5秒、標準出力の完結行、標準エラーの独立した診断は直接テスト済み。両者をそのまま置き換えると挙動が変わる。分割出力の実測は末尾に記す。 [productionServer.test.ts 178行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/productionServer.test.ts#L178)、[productionServer.test.ts 229行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/productionServer.test.ts#L229)、[waitForListeningUrl.ts 8行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/test/waitForListeningUrl.ts#L8)、[waitForListeningUrl.test.ts 13行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/test/waitForListeningUrl.test.ts#L13)

- **[T16](#t16)**　Reactのプロジェクト一覧と記録の再認証の画面試験は、同じログインボタンをDOMに生成し、描画時のコールバックを利用する。ボタンの取り付けと直近のコールバックの取得をテスト用補助にまとめる。クリックを確認する例はクリックを残し、別トークンを通知する例は値とログアウト順を本文に置く。Google SDKの呼び出し形式を通す通常起動の代役はその契約に合わせて残す。 [ProjectListSignInFlow.test.tsx 131行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/ProjectListSignInFlow.test.tsx#L131)、[ProjectListSignInFlow.test.tsx 147行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/ProjectListSignInFlow.test.tsx#L147)、[ReauthenticationFlow.test.tsx 38行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/ReauthenticationFlow.test.tsx#L38)、[ReauthenticationFlow.test.tsx 97行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/ReauthenticationFlow.test.tsx#L97)、[startup.test.tsx 65行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/startup.test.tsx#L65)

- **[T19](#t19)**　Nodeのプロジェクト登録応答には `expect(project.id)`、一覧には `expect(projects[0]?.id)` が残る。親のJSON要素から `should.have.property` で必須キーの存在、文字列型と空白以外の文字を検証する。同じ規約を使うWeb UIテストでは、描画先のDOM参照を比較する1行だけ `expect` を使う。モックの呼び出し引数配列から `should.have.property('0', container)` とすれば、DOMノード側へのgetter追加なしで同一参照を検証できる。同じ見た目の別ノードで失敗することを確認する。 [app.test.ts 68行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/app.test.ts#L68)、[app.test.ts 88行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/app.test.ts#L88)、[render-google-button.test.ts 56行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/libraries/web-ui/render-google-button.test.ts#L56)、[vitest.config.ts 9行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/libraries/web-ui/vitest.config.ts#L9)

- **[T20](#t20)**　C#とTSの「プロジェクト付きの記録」では、同じ `開発`・ID・開始時刻で終了前の記録を各2回作っている。「開発に属する記録を復元したとき」という前提をこの2ケースで共有し、C#は内側クラスのコンストラクター、TSは既存の `beforeEach` に `tested` を用意する。グループ名と生成式から所属をたどれ、各本文では復元直後の所属と `End` 後の所属を別々に読めるようにする。C#の終了済み記録の経過時間テストにも、同じ開始・終了時刻の既存フィクスチャを使える。 [TimeRecordTests.cs 22行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/domains/dotnet/Kizamu.Domain.Tests/TimeRecordTests.cs#L22)、[TimeRecordTests.cs 151行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/domains/dotnet/Kizamu.Domain.Tests/TimeRecordTests.cs#L151)、[timeRecord.test.ts 15行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/domains/typescript/timeRecord.test.ts#L15)、[timeRecord.test.ts 30行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/domains/typescript/timeRecord.test.ts#L30)

- **[R01](#r01)**　ReactのReducerは通常失敗と認証切れを表す二つの真偽値を必ず一組で更新する。登録操作を分ける際は、内部に「エラーなし／登録失敗／要再認証」の一値を持ち、画面が読む二つの値をそこから導く。開く・名前変更では現在値を維持し、キャンセル・登録成功で初期化する。一覧取得の認証エラーも同じ通知経路を通る。通常失敗から認証切れへの切替と、閉じた後の状態をReducerで照合し、フックの呼び出し側が使う契約を保つ。 [projectRegistrationReducer.ts 4行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/presentation/projects/projectRegistrationReducer.ts#L4)、[projectRegistrationReducer.ts 63行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/presentation/projects/projectRegistrationReducer.ts#L63)、[projectTabsReducer.ts 62行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/presentation/projects/projectTabsReducer.ts#L62)、[useProjectTabs.ts 23行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/presentation/projects/useProjectTabs.ts#L23)、[AuthenticatedTimeRecordsView.tsx 30行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/src/components/timeRecords/AuthenticatedTimeRecordsView.tsx#L30)、[ProjectRegistrationViewModel.cs 42行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/blazor/Kizamu.Frontend.Blazor.Presentation/Projects/ProjectRegistrationViewModel.cs#L42)

- **[S05](#s05)**　Node APIとReact配信の各Dockerfileで、同じ `node:24.18.0-bookworm-slim` と `WORKDIR /app` が1イメージ内の3ステージに繰り返される。各ファイル内に名前付きのベースステージを作り、ビルド・公開依存取得・実行の各ステージから継承する。各製品は個別に更新できる。イメージごとに実行ユーザー、開発依存の分離、成果物、起動コマンド、ポートを比較する。 [Dockerfile 1行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/Dockerfile#L1)、[Dockerfile 10行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/Dockerfile#L10)、[Dockerfile 17行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/node/Dockerfile#L17)、[Dockerfile 1行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/Dockerfile#L1)、[Dockerfile 13行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/Dockerfile#L13)、[Dockerfile 21行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/frontends/react/Dockerfile#L21)

### 別途扱う事項

- **Reactテスト補助の分割出力**　両方の起動待ち関数を基準版のソースから取り出し、標準出力に `http://localhost:52`、次のイベントで `13\n` を流した。Node側は改行まで待ってポート5213を返し、React側は最初の断片だけでポート52を返した。これはテスト補助が接続するポートを変え得る。製品サーバーの障害や実起動時の発生頻度までは確認していない。修正する場合はこの入力をReact側の回帰テストにし、現行の標準エラーからの検出・タイムアウト・診断の契約を個別に確かめる。T11の準備の抽出だけで同時に挙動を変えない。 [productionServer.test.ts 241行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/frontends/react/productionServer.test.ts#L241)、[waitForListeningUrl.ts 44行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/test/waitForListeningUrl.ts#L44)、[waitForListeningUrl.test.ts 33行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/tests/backends/node/test/waitForListeningUrl.test.ts#L33)

- **Newtonsoft.Jsonの直接使用**　C#の `GoogleIdentityPayload` はNewtonsoft.Jsonの属性・型を直接使う。Infrastructureのプロジェクトには直接参照がなく、今回の復元結果では `Google.Apis.Core 1.78.0` 経由で `Newtonsoft.Json 13.0.4` が解決された。Googleの検証器へ渡す型と自作コンバーターの両方で必要になる。明示参照を採用する場合は、現在解決している版、配布・ライセンスの影響、更新責任を確認してから依存追加の了承を取る。参照設定の変更は今回の修正件数に含めていない。 [GoogleIdentityPayload.cs 2行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure/Authentication/GoogleIdentityPayload.cs#L2)、[GoogleIdentityPayload.cs 20行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure/Authentication/GoogleIdentityPayload.cs#L20)、[Kizamu.Backend.AspNetCore.Infrastructure.csproj 16行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure/Kizamu.Backend.AspNetCore.Infrastructure.csproj#L16)、[Directory.Packages.props 5行](https://github.com/HrmsTrsmgs/kizamu/blob/49bce6eff8a1fb1d52b4c45dc919fe7ed8074dfd/Directory.Packages.props#L5)

### 今回の確認結果

- 基準版でNodeのApplication、保存契約、起動待ちの4ファイル23件と、Reactのプロジェクトタブ・時刻フックの2ファイル19件が成功した。別に、Nodeのポート設定は `HOST` 未設定で2件成功、`127.0.0.1` 指定と空文字指定ではそれぞれ同じ2件がホスト名の比較で失敗した。このテストが期待している既定値を使うには、環境変数が存在しない状態を用意する。

- .NETのReleaseビルドを伴う対象テストは `TimeRecordOperationsTests` 9件と `TimeRecordTimesViewTests` 11件が成功した。その過程で確認したMapperlyの警告3件をC06に記した。

- インストール済みのVitest 4.1.10で、1秒異なる `Temporal.Instant`、1分異なる `Temporal.Duration`、異なる日時点を持つ親オブジェクトは `should.deep.equal` と `should.toStrictEqual` の双方で不一致になった。同一日時点を表す別インスタンスは双方で一致した。日時の比較を一律に書き換える理由は確認されなかった。T19の引数配列の比較も、同一DOMノードで成功し、別ノードと引数欠落で失敗することを確認した。

- 本調査で変更したのはレビュー一覧のみ。全テスト・全ビルド・全Lint・行／分岐カバレッジの再測定は行っていない。期待値の移管または削除を実施する際に、旧ケースの入力・順序・期待値と行・分岐を移管先と照合する。

## コミット単位の再編案

48件の詳細指摘を、同じ変更意図で差分をまとめて読める22件のコミット候補に再編する。各行の既存番号は一度だけ割り当てた。該当するすべてのファイルで同じ整理を実施し、テストの期待値・操作の順序・既存の公開契約を保持する。異なる言語や独立した製品の間で無理に共用コードを作る必要はない。

| コミット単位 | 指摘番号 | まとめる変更 |
| --- | --- | --- |
| 1. テストの共通準備とモックの整理 | [T03](#t03)、[T05](#t05)、[T06](#t06)、[T07](#t07)、[T15](#t15)、[T16](#t16)、[T20](#t20) | 生成・状態設定・結果収集を共通セットアップや補助へ移す。各ケースに確認操作と期待結果を残す。 |
| 2. 起動・結合テストの前提準備と後始末 | [T11](#t11)、[T18](#t18)、[T21](#t21)、[T23](#t23) | 起動用データ・環境変数・テストプロセスを準備側に集約する。 |
| 3. テスト名と期待値・アサーションの明確化 | [T08](#t08)、[T14](#t14)、[T19](#t19)、[T22](#t22) | 製品から独立した期待値、必須項目、前提条件を直接読めるようにする。 |
| 4. サーバーのHTTPテストの責務と認証準備 | [T01](#t01)、[T02](#t02) | 認証とHTTP契約の確認に必要な境界へ検証を移し、共通の要求準備を利用する。 |
| 5. クライアントのHTTP通信テストの責務と重複 | [T12](#t12)、[T13](#t13)、[T17](#t17) | 要求観測・認証失敗の試験・プロジェクト応答変換を対応する境界で検証する。 |
| 6. 保存先とApplicationのテスト責務 | [T04](#t04)、[T24](#t24) | 利用者別の保存データと取得済み一覧の独立性を担当する契約で検証する。 |
| 7. Reactのプロジェクト登録操作とReducerの責務 | [R01](#r01) | Reactから独立した登録操作に移し、その直接テストとフックの接続を整理する。 |
| 8. ログインセッションと再認証の責務 | [R02](#r02)、[R03](#r03)、[T09](#t09) | 一覧取得失敗とセッション失効の状態をPresentationへ移し、画面側の重複試験を整理する。 |
| 9. 日時・作業時間表示の責務 | [T10](#t10)、[R11](#r11) | 日時変換と時計を読む判断を直接検証できる境界へ移す。 |
| 10. 認証後の本人用操作の共通化 | [R04](#r04)、[R05](#r05) | 各バックエンド内で同じ本人確認・操作選択の手順をまとめる。 |
| 11. API・Applicationのマッピングの意図の明示 | [R06](#r06)、[C06](#c06) | プロジェクト応答の変換をまとめ、作業記録結果の意図した非対応項目を宣言する。 |
| 12. Nodeの利用者別保存先の初期化の共通化 | [R07](#r07) | 保存先の検索と初回生成をまとめる。 |
| 13. Nodeの製品・テストのディレクトリ構成 | [R08](#r08) | 機能別の階層と対応するテスト配置をそろえる。 |
| 14. 複数の処理を持つ本体の構造化 | [R09](#r09)、[R10](#r10)、[S04](#s04) | 経路選択、描画条件、初期設定の各処理を本体から順に読める構造にする。 |
| 15. Azure配備のイメージ・公開画面設定の重複削減 | [S01](#s01)、[S02](#s02) | イメージとアプリの対応・同じクライアントの設定をそれぞれ一箇所に定義する。 |
| 16. Docker実行とパス変換の共通化 | [S03](#s03) | ホストの違いを吸収する既存処理を共有する。 |
| 17. ビルド・配備構成内のバージョン等の重複削減 | [S05](#s05) | CI内のBicep指定版と各Dockerfile内のベースステージを共通化する。 |
| 18. スクリプト補助処理の共通化 | [S06](#s06)、[S07](#s07) | 各スクリプトの一時JSON処理と導入済み判定を、それぞれ同一の補助にまとめる。 |
| 19. HTTPステータスの定数化 | [C01](#c01) | 同じ意味を持つ数字を既存の意味名にそろえる。 |
| 20. C#のクエリ構文の整理 | [C02](#c02) | 投影・絞り込みの句と具体化の記法を統一する。 |
| 21. C#の複数行記述・インデントの統一 | [C03](#c03)、[C04](#c04) | 代入、引数列、属性付きrecordの改行とインデントをまとめて直す。 |
| 22. XMLコメント・JSDocの補完 | [C05](#c05) | 説明の欠けた宣言をまとめて補う。 |

実施順は依存関係を考慮する。Nodeの階層移動を先に行う場合はリンクの基準版から移動先を追う。T02はT01と一緒に整え、R01・R02・R03は対応するテスト移管も同じコミットで検証する。T06・T07・T09の補助処理は移管後も使うものに限定する。書式とコメントの一括整理は構造変更後に行う。各コミット候補の検証範囲・カバレッジは元の詳細指摘を引き継ぐ。

別途扱う事項に記載した起動待ち補助の動作差と依存宣言の検討事項は22件に含めない。T18・T23は基準版のテスト準備で見つかった問題の修正を含む。製品の仕様変更は含めない。

### 実施計画（22作業）

[GitHub Project](https://github.com/users/HrmsTrsmgs/projects/1) に `Kizamu: 全行レビュー 01/22` から `22/22` までの下書きを登録した。状態の正本はProject。次の実施順を各項目のタイトルと本文に入れ、上表のコミット番号と対応させた。

| 実施順 | 上表の番号 | 工程 |
| --- | --- | --- |
| 01～06 | 13 → 4 → 10 → 11 → 12 → 6 | バックエンドの階層、HTTP検証の基盤、認証・マッピング・保存先とテストの整理 |
| 07～10 | 5 → 7 → 8 → 9 | クライアント通信、登録操作、セッション、日時表示の責務と検証の整理 |
| 11～14 | 1 → 14 → 2 → 3 | テスト共通準備、本体の構造化、起動準備、期待値の整理 |
| 15～18 | 15 → 16 → 17 → 18 | 配備設定、Docker、ビルド構成、スクリプト共通処理 |
| 19～22 | 19 → 20 → 21 → 22 | 定数、クエリ構文、複数行の書式、コメントの一括整理 |

先にコードの配置と責務を決め、最終的に残るテストに対して共通準備・期待値を整理する。各作業を1コミットで区切り、既存の個別指摘の完了条件を照合する。対象・関連テスト、ビルド、静的検査、変更箇所の行・分岐・条件のカバレッジを確認し、旧テストの保証の移管を照合する。実装時に基準版以降の変更も確認し、既に修正済みの箇所は根拠と取り込み先を記録して重複変更を避ける。PRは作業のまとまりに応じて作成し、mainへの取り込みを確認してProjectの項目を完了とする。

今回の計画は、上表の48指摘を割り当てた22作業に対応する。別途扱う事項は従前の検討対象として維持する。
