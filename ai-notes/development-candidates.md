# 未確定の開発候補

ここは仕様書や実装の約束ではありません。[進行手順の「不足と検討事項の記録」](../docs/ai-instructions/tdd-context/run.md#不足と検討事項の記録) に従い、既存テスト、理由と解除条件付きのSkipテスト、実装計画の質問との重複を確認して記録します。候補一覧をGreen・Refactor担当の入力へ渡しません。

各項目は、対象、観測や発言の根拠、提案・推測、未確認事項だけを短く残します。合意後は仕様の正本やテストへ移し、この項目には移動先と結果を残します。既存計画で扱っている保存方式、プロジェクト属性、異常系などの質問は [MVP実装計画](mvp-implementation-plan.md) を参照します。

## C001：クライアント全体でDomainの変更を感知する

INPCは `INotifyPropertyChanged`、INCCは `INotifyCollectionChanged` を指します。

* 状態：方式・適用範囲は未確定。機能未実装。
* 発言として確認済み：開発者は「クライアント全体でのドメイン変更の感知」を基本機能として考えたいと述べ、DomainでのINPC・INCC利用にも価値があるという案を提示しました。
* コード上の事実：現在の [TimeRecord](../src/domains/dotnet/Kizamu.Domain/TimeRecord.cs) はINPCを実装していません。[TimeRecorder](../src/frontends/blazor/Kizamu.Frontend.Blazor.Client/TimeRecords/TimeRecorderView.razor) は終了応答に応じて画面の記録を差し替えています。これは現状の観測であり、今後の仕様を確定する根拠とはしません。
* AIの提案：同じ記録の状態を共有し、通知の購読と各UIの再描画の接続を共通化する案があります。採用は未決定です。
* 必要になった際に確認すること：どの変更をどの表示へ伝えるか、モデルの同一性をどこで管理するか、DomainへのINPC・INCC導入範囲、MVP内の優先順位。

## C002：デスクトップ版を別のフロントエンドとして並べる

* 状態：候補。技術、着手時期、リリース範囲は未確定。
* 発言として確認済み：開発者は、Blazor・React等と並列にデスクトップ版を置く案を提示し、共有Domainへの影響を検討しています。
* 確認済みの方針：[現行ロードマップ](../docs/roadmap.md#mvpに含めないもの) ではデスクトップアプリ化はMVP対象外です。今回の議論だけで、その範囲や開発順序を変更したとは扱いません。
* AIの提案：同列のフロントエンドとして配置し、.NET技術を選ぶ場合は共有Domainを利用する案です。
* 必要になった際に確認すること：対象OS、UI技術、Web版との共用範囲、バックエンドへの接続方法、着手時期。空プロジェクトは作りません。

## C003：Reactの一覧取得で古い応答を反映する範囲

* 状態：2026-11-28に判断済み。接続先の一時不在・差し替え自体を製品契約から除く。実際のログアウトと再ログイン・画面の破棄時に旧応答が新しい画面に混ざらないことは維持する（[D019](../docs/decisions.md#d019mvpの記録操作と保存契約を必要な範囲に絞る)）。以下は調査当時の経緯。
* コード上の事実：抽出した [useTimeRecorder](https://github.com/HrmsTrsmgs/kizamu/blob/eab248ad38c0952dfff97b72287bf884665e5757/src/frontends/react/src/presentation/useTimeRecorder.ts) の一覧取得は、元のコンポーネントと同様、アンマウントやサービス切替後の旧応答を区別するガードを持たない。Refactor中に追加したガードは新しい競合制御になるため、今回から外した。
* AIの提案：サービス切替後に古い一覧で上書きしないよう、応答を反映する寿命を決める案がある。現行の組み立てではサービスは固定であり、製品での発生条件・利用場面・期待挙動は未確認。必要になった際に再現と仕様を確認し、採用するなら別のRedから扱う。実装許可ではない。

* 2026-11-28の追調査：現行Reactには認証済みサービスの一時不在・差し替えに対応する処理とテストがあるが、通常起動の組み立ては引き続き固定のサービスを用いる。ログアウトや画面破棄時の結果隔離とは区別して、[C004](#c004mvpで扱うエッジケースの必要性を再評価する) の項目2 で再検討する。

## C004：MVPで扱うエッジケースの必要性を再評価する

* 確認日・状態：2026-11-28、調査・判断済み。12種類の削減を採用し、[D019](../docs/decisions.md#d019mvpの記録操作と保存契約を必要な範囲に絞る) に決定を反映した。両業務API・両画面の実装と検証を完了し、開発者がコミットを了承した。項目6は保存先を常に取得する契約、7は正式なプロジェクト別一覧を前提とした状態の共用（正式な関連付けまでは未指定のみに限定）、8は再終了をエラーにする案、9はキャンセル時の入力破棄を採用した。以下は `ea6bf98` を対象とした変更前の調査記録であり、未合意と記した箇所は当時の状態を表す。
* 対象：追跡対象のC#、Razor、TypeScript、JavaScript、PowerShellの254ファイル（製品・スクリプト125、テスト・補助129）、画面HTML・共用CSS、製品コンセプト・ロードマップ・判断記録と導入履歴。製品側の処理と全テストの対象を照合し、候補のテスト本文、実際の起動・利用経路を確認した。生成物と依存ロックは対象外。実機操作・テスト再実行はしていない。
* 判断基準：現行の製品経路で発生するか、どの利用者の目的・仕様・外部契約を守るか、処理を除くと何が起きるか、より単純な契約にできるかを確認する。テストが既にあること、以前に動作維持のRefactorを行ったこと、両実装で動作を揃えたことだけを必要性の根拠としない。調査段階では確定済みの外部仕様を変更しなかった。

### 既に指摘された三つ（以下の追加候補には数えない）

* 初回一覧取得中に開始・終了も受け付ける：これを許すために両実装に取得中の更新履歴、取得ごとの有効性、古い一覧との合成、重複IDの各位置での置換がある。[D015](../docs/decisions.md#d015一覧に補う記録は開始した順に追加する) は合成時の順序の判断であり、初回取得と記録操作を並行させる必要性は確認できない。最初の一覧を取得してから操作を可能にする案なら合成処理の大半が不要になる。
* 操作失敗後の自動再取得と専用の再取得ボタン：サーバーでの操作成功と応答の受信失敗を区別できない事態は現実にあり得る。[D012](../docs/decisions.md#d012記録操作の結果が未確認なら一覧の再取得で復旧する) で再取得方式は了承されているが、MVPで独自の復旧UIと状態管理が必須とは限らない。成功後も過去の失敗を表示し続ける仕様の必要性も確認できない。失敗または結果が不明な旨を示すことと通常の再読み込みからの復帰を基準に再検討する。初回一覧自体の失敗はD012の対象外であり、失敗した一覧を正常な空一覧と同一視する案ではない。
* プロジェクトと記録の未実装の関連付けをクライアントで補う：[ロードマップ](../docs/roadmap.md#現在の到達点と当面の順序) にサーバー未実装と明記されている。所属不明の未終了記録を選択中のプロジェクトへ割り当て、再取得で割当を調整するのは正しい所属を知った処理ではない。プロジェクトの識別・保存・記録との関連付けを実装するまで暫定割当を作り込まない案を検討する。同名の仮プロジェクトの区別も所属の正式な設計と一緒に扱う。

### 追加候補（9種類、言語間の同じ問題は一件）

#### 1　受信したISO日時文字列そのものの保持（React）

* 事実：TimeRecordViewData（`ea6bf98:src/frontends/react/src/presentation/timeRecords/timeRecordViewData.ts`） の `isoText` は[通信応答の変換](../src/frontends/react/src/infrastructure/timeRecords/timeRecordResponse.ts) で設定するが、製品内に値を読む処理がない。[画面](../src/frontends/react/src/components/timeRecords/AuthenticatedTimeRecordsView.tsx) は `record` だけを取り出し、時刻表示もDomainの日時点から生成する。[応答テスト](../tests/frontends/react/infrastructure/timeRecords/timeRecordResponse.test.ts) と一覧のテストが元表記を検証するために残る。
* 理由：[D003](../docs/decisions.md#d003画面の状態はdomainで扱いdtoは通信境界で変換する) によれば当初はHTMLの日時属性に使用していた。 `da16155` で属性をDomainから生成する方式に変わった後も保持したが、新たな利用目的は記録されていない。
* 判定：削減の第一候補。通信境界で `TimeRecord` に変換してそのまま使えば、元表記の保持とラッパーが不要になる。日時点、精度、表示の確かさを検証するテストは維持する。

#### 2　テスト専用の認証入口と、ログイン中のサービス・ViewModel差し替え

* 事実：Blazorの[通常起動](../src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Program.cs) はGoogleの描画実装と認証付きサービスの生成を登録する。[App](../src/frontends/blazor/Kizamu.Frontend.Blazor.Client/App.razor) の `InitialTimeRecorder`・`SignInWithGoogle`・`CreateTimeRecords` パラメーターを指定するのはテストだけである。そのために[認証コントロール](../src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Authentication/AuthenticationControls.razor) にSDKを使わないボタン、[セッション](../src/frontends/blazor/Kizamu.Frontend.Blazor.Presentation/RecordingViewSession.cs) に初期値追従の状態がある。Reactの[通常起動](../src/frontends/react/src/main.tsx) も[App](../src/frontends/react/src/App.tsx) の `authenticatedTimeRecords` を指定しない。
* 経緯：初期認証済み表示でログアウトできない問題は、通常のGoogleログイン経路とは異なるテスト用入口で再現して `0b30b39` で修正した（[レビュー記録](code-review-actions.md) の修正04）。Blazorは `0584e1a` で明示的なViewModel受け渡しを整理し、Reactは `b8fd67e` でテストの再描画による一時的なサービス不在の保持まで確認した。通常の認証・ログアウト以外に、ユーザーが接続を切り替える製品機能はない。
* 関連：Reactの[認証済み画面](../src/frontends/react/src/components/timeRecords/AuthenticatedTimeRecordsView.tsx) はサービスが一時的に外れてもタブを保持する。[useTimeRecorder](../src/frontends/react/src/presentation/timeRecords/useTimeRecorder.ts) の実行中のサービス差し替え、Blazorの同一画面でのViewModel差し替え、Reactの[旧ヘルス接続先の応答を無視するテスト](../tests/frontends/react/presentation/health/useHealthStatus.test.ts) も、現在の起動構成に対応する操作がない。[C003](#c003reactの一覧取得で古い応答を反映する範囲) と同じ論点である。
* 判定：削減の第一候補。製品は通常のログインで記録画面を作り、ログアウトで破棄する一つの経路とし、テストでは既存のDIや関数注入で同じ経路を使う。実際のログアウト・再ログイン、古いセッションの応答の隔離、ReactのStrictMode・画面破棄時の非同期処理の寿命は維持する。固定サービスの部品であってもこれらの保証は必要。

#### 3　認証情報を持たない記録APIクライアント（両画面）

* 事実：Blazorの[TimeRecordApiClient](../src/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure/TimeRecords/TimeRecordApiClient.cs) のトークン省略、Reactの[timeRecordApiClient](../src/frontends/react/src/infrastructure/timeRecords/timeRecordApiClient.ts) の省略可能トークンと無認証の既定インスタンスは、製品の記録サービス生成経路で利用しない。両画面ともログインで受け取ったトークンを渡す。Reactの[通信テスト](../tests/frontends/react/infrastructure/timeRecords/timeRecordApiClient.test.ts) は省略時と指定時を両方検証する。
* 理由：[D014](../docs/decisions.md#d014ベータ版はgoogleのidトークンで本人を識別する) は各記録API要求に認証情報を送る方針。認証導入以前の入口が残っており、現行の利用者に必要な省略経路は確認できない。
* 判定：削減の第一候補。記録クライアントの生成時にトークンを必須とし、通信テストでもテスト用値を渡す。ヘルスチェックの公開性、業務API自身の認証・不正入力の拒否、利用者ごとの分離は変更しない。

#### 4　保存先のライブな一覧と同じ一覧の再列挙（ASP.NET Core）

* 事実：[ITimeRecordRepository](../src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/ITimeRecordRepository.cs) の `Current`（最後に追加した記録）と `All`（後の追加が取得済み一覧にも反映される）は製品から呼ばれない。実際の一覧は `CopyAll` を使う。[TimeRecordListOperation](../src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordListOperation.cs) と `TimeRecordOperations.GetRecords` は遅延列挙を重ねる。唯一の製品利用先である一覧HTTP応答は取得結果を返すだけ。同じ取得済み一覧を何度も列挙して新しいデータを見る動作は[保存先テスト](../tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/InMemoryTimeRecordRepositoryTests.cs) ・[一覧操作テスト](../tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/TimeRecordListOperationTests.cs) 等に現れる。
* 理由：`bdbb799` は並行追加中にも安全に列挙するためスナップショットを導入した。これは実際のサーバーに必要だが、過去のライブ一覧と再列挙時の再取得まで公開契約に残す製品上の利用目的は確認できない。
* 判定：削減の第一候補。一覧取得の一回の呼び出しに固定の結果を返す契約に集約する。利用者別の保存、追加順、対象を指定した更新、不在時の扱い、並行処理に対する安全なスナップショットは維持する。

#### 5　JSONの契約にない表記揺れと、欠落時の例外の細分化（Blazor）

* 事実：[ApiResponseJsonContext](../src/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure/ApiResponseJsonContext.cs) はプロパティ名の大小文字の違いを許し、テストは大文字の応答でも成功することを要求する。両業務APIは定めたcamelCaseで返し、Reactは定めた名前を期待する。またBlazorは一覧・開始で `endedAt` が欠落した場合はJsonException、終了で欠落した場合はInvalidDataExceptionを要求し、[TimeRecordApiClient](../src/frontends/blazor/Kizamu.Frontend.Blazor.Infrastructure/TimeRecords/TimeRecordApiClient.cs) に専用のシリアライザー設定がある。画面はこの二種類の例外で利用者の操作を分けていない。
* 理由：大小文字許容は `b9e12af` の移植時からの読み取り設定を維持したもの。別表記を送る業務APIの契約は確認できない。[D018](../docs/decisions.md#d018作業記録の応答には-endedat-を必須とする) は欠落を成功扱いしない決定であり、例外型を操作ごとに変える必要性は記録されていない。
* 判定：整理候補。各DTOの必須項目という一つの契約で読み取り、異常な応答を失敗として通知する。異なるIDの終了応答、終了時刻なし、必須項目の欠落などは引き続き拒否する。HTTPや認証の標準仕様上の表記規則まで削るという提案ではない。

#### 6　初回の記録開始までは利用者のメモリ保存先を作らない（両バックエンド）

* 事実：[C#の記録操作](../src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordOperations.cs) と[Nodeの記録操作](../src/backends/node/application/timeRecordOperations.ts) は開始にGetOrCreate、一覧・終了にFindを使い分け、不在側の分岐が二つずつある。テストは初めて一覧を取得した利用者に空一覧が返ることだけでなく、メモリ保存先を生成しないことも要求する。
* 理由：`b8fd67e` から明示的な方針であり、現行[README](../README.md) にも記載がある。読み取りで使わない保存領域を確保しない利点はあるが、現在の空のメモリコレクションに対する生成制約をMVPの公開仕様とする必要性や、規模に関する根拠は確認できない。
* 詳細比較：本人に記録が一件もない状態は正常であり、メモリの辞書に本人のキーがないか、キーはあって空のコレクションかは業務上区別する必要がない。現行は「保存先が存在しない」と「既存の保存先に記録がない」の両方をApplicationが判断し、終了操作では二段階の不在を扱う。初回ログインの一覧取得でもこの分岐を通る。
* 推奨案（未合意）：利用者に対応するRepositoryを取得するProviderの操作を一つ（例えば `For(User)`）にする。OperationsFactoryで本人のRepositoryを取得し、TimeRecordOperationsはそのRepositoryだけを使う。現在のInMemory実装で初回の取得時に空のRepositoryを用意するなら、ログイン後に一覧を見ただけの利用者にも空の辞書項目が残るというメモリ上の費用がある。規模・費用は未計測。これは利用者登録や永続データへの書き込みを行うという意味ではない。
* 他案と理由：物理的な保存領域の遅延生成が必要ならInfrastructure内部で行う。今後DBへ移る場合も、利用者に対応するアクセス境界を取得することと、行を挿入することは別であり、読み取りが永続データを生成する契約にはしない。現行の二つのProvider操作を維持して生成しないことをApplicationの仕様とする案より、業務からメモリ実装の詳細を隠す案を優先する。
* 検証の境界：記録がない利用者には空一覧、存在しない記録の終了では不在を通知、本人の記録が継続して得られること、利用者間の分離を維持する。ASP.NET Coreの並行した開始で記録を失わないことも維持する。生成回数・空Repositoryの有無を外部仕様として固定するテストは再検討する。

#### 7　選択中の記録とは独立して操作欄の直近結果を保持する（両画面）

* 事実：[BlazorのViewModel](../src/frontends/blazor/Kizamu.Frontend.Blazor.Presentation/TimeRecords/TimeRecorderViewModel.cs) とReactのReducer（`ea6bf98:src/frontends/react/src/presentation/timeRecords/timeRecorderReducer.ts`） は一覧・終了対象とは別に表示する記録を持つ。初回一覧に未終了記録があっても操作欄には出さない、取得一覧から表示中の記録が消えても直前の値を保持する、開始・終了の応答待ちに別タブへ移ったときに表示を調整する処理とテストがある。最後の開始応答の表示は両実装で異なる。
* 理由：開始・終了結果を操作欄で見せる目的自体はある。[Kizamu固有指示](../docs/ai-instructions/kizamu.md#画面部品と状態の共用) には直近の操作結果と終了対象の区別が明記されているが、[レビュー記録の仕様差](code-review-actions.md#仕様の決定が必要な差) では選択中のプロジェクトの表示か、直近操作結果かは未確定。応答待ちの短時間にもタブ切替を許す必要性は別途確認できない。
* 現在の具体例：Aを09:00に開始、Bを09:30に開始し、Aを選び直すと、Aの見出し・終了対象とBの時刻が同じ操作欄に並ぶ。Blazorの別プロジェクトの時刻を表示したまま終了するテスト（`ea6bf98:tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/TimeRecords/TimeRecorderViewModelTests.cs#L890`） はこの別々の状態を明示的に保証する。初回取得で記録中と分かっても操作欄に時刻を出さないテストもあり、ページを開き直したときとこの画面で開始したときで同じ記録状態の表示が異なる。
* 推奨案（未合意）：[コンセプト](../docs/concept.md#記録操作) にある表示・操作対象の切替に従い、操作欄は選択中の対象の進行中記録を表示し、その記録を終了する。進行中の記録がなければ開始操作と待機中表示、終了結果は既存の記録一覧で確認する。これなら表示対象と終了対象に別々の状態を持たず、取得・選択・終了後に同じ記録集合から表示を決められる。
* 他案と理由：終了後も操作欄で直近の作業時間を見たいという利用目的があれば、選択中のプロジェクトの完了済み記録を同じ集合から求めて表示する案もある。選択に無関係な全体の最終操作結果を保持するなら、その意味を見出しから区別する別の表示が必要になるが、現在の記録画面にはそれを追加する根拠がない。記録一覧自体の絞り込み方は別の表示仕様であり、今回確定しない。
* 変更順序：未実装のプロジェクト・記録の関連付けについて、さらに暫定的な割り当て規則を増やさない。正式な所属を使える設計と合わせて整理する。異なるプロジェクトで進行中の記録を残したままタブを切り替える要件を維持する。通信中にタブ選択を許す場合も、要求した対象の記録が更新され、操作欄は現在の選択から決まるなら別の表示キャッシュを管理する必要はない。

#### 8　終了済みの記録を再度終了すると終了時刻が更新される（両バックエンド・Domain）

* 事実：[C#のTimeRecord](../src/domains/dotnet/Kizamu.Domain/TimeRecord.cs) ・[TypeScriptのTimeRecord](../src/domains/typescript/timeRecord.ts) とApplicationテストは再終了で終了時刻を更新することを仕様にしている。通常の記録画面は終了後に終了対象を解除する。一方、通信の再送や別の画面などから再び要求が来ることはあり得る。
* 理由：[D009](../docs/decisions.md#d009終了対象をidで取得し再終了では終了時刻を更新する) でNodeの既存動作へ揃える案を開発者が選択済み。両実装の統一が理由であり、再終了で時刻を書き換えることで実現する利用目的は記録にない。普通の記録修正はロードマップの独立した工程である。
* 具体例：09:00に開始した記録を10:00に終了し、その応答だけが受け取れず10:05に同じ記録の終了を要求すると、現行では既に確定した1時間の記録を1時間5分に書き換える。画面で終了ボタンを無効化していても、再送や複数画面からの重複要求はAPIの利用条件としてあり得る。
* 推奨案（未合意）：終了操作は記録中から終了済みへの状態遷移とし、二回目以降は既に確定した記録を変えず、その内容を返す（同じ終了要求を繰り返しても結果を変えない）。終了時刻の修正は[記録の修正](../docs/roadmap.md#ステップ3-記録の修正) の明示的な操作で行う。C#の `EndTimeRecordResult` は現在、終了要求時の時刻を別引数でマッパーへ渡しているため、採用時には保存された結果の実際の終了時刻を応答に使う。
* 他案：終了済みへの終了を異常な状態遷移として明示的に拒否する方法にも意味がある。誤った再操作を通知できる一方、通信の結果だけが失われた場合も失敗として扱うことになる。現行の再終了で上書きする案は実装が短いが、通常の終了操作を時刻編集としても扱うため不採用を提案する。いずれも存在しない対象や別利用者の記録を成功扱いするという意味ではない。
* 検証の境界：記録中の終了、既に終了した記録を変えない結果、対象不在、他の記録を変えないことを責務別に確認する。ASP.NET Coreでは検索と更新が別のロック範囲なので、採用時は並行した終了でも確定済みの時刻を書き換えない保証を保存操作の境界で検討する。Domainの分岐だけでAPI全体の保証が成立したとは扱わない。調査段階ではD009の過去の合意を変更しなかった。

#### 9　プロジェクト追加をキャンセルしても下書きを保持する（両画面）

* 事実：[Blazorの登録ViewModel](../src/frontends/blazor/Kizamu.Frontend.Blazor.Presentation/Projects/ProjectRegistrationViewModel.cs) と[Reactの登録Reducer](../src/frontends/react/src/presentation/projects/projectRegistrationReducer.ts) はキャンセル時に閉じるだけで、次の追加時に前回の入力名を残す。双方の直接テストがこの振る舞いを要求する。
* 理由：[画面部品化の記録](view-viewmodel-componentization-plan.md) では既存のキャンセル時の下書き保持を維持しているが、キャンセルした名前を保存する利用者要求・MVP上の目的は確認できない。
* 経緯の追確認：Reactの最初のキャンセル実装 `0aaca9f` で保証したのは登録しないこととダイアログを閉じることだけ。名前入力前の最小実装であり、入力済みの名前を再表示する要件はなかった。後の部品化で既存動作として下書き保持をテストにしたことは確認できるが、そのための利用者要求は記録されていない。
* 推奨案（未合意）：キャンセルは追加操作の取り消しなので、登録せず名前の下書きも破棄する。次回の追加操作を空の入力から始める。登録成功時とキャンセル時で下書き初期化・ダイアログを閉じる規則を共用できる。一時中断して入力を再開する製品要件が具体化した場合は、それをキャンセルとは異なる操作として検討する。名前一つの入力に保存確認や独自の下書き機能を増やす理由はない。
* 検証の境界：入力後にキャンセルし、登録済み一覧を変えず、開き直した入力欄が空であること。登録成功、タブ選択、ログアウト時の状態破棄は従来どおり。

### 必要性が確認できる対応・削減と混同しない事項

* 公開サービスの認証、期限や資格情報の不正・欠落、利用者間のデータ分離、存在しない記録への要求：公開APIの契約と本人以外のデータを保護する要件なので必要（D009・D010・D014）。正常操作だけを想定して境界の検証を除かない。
* 空の記録一覧、記録中と終了済み、異なるプロジェクトの並行記録、同一対象の二重開始防止、日をまたぐ経過時間：記録アプリの基本仕様。利用者が繰り返し押す操作や通信中のボタン無効化には現実の発生経路がある。
* 実際のログアウト・再ログイン時の画面データの破棄、定期タイマーの停止、非同期処理とGoogle描画・コールバックの解放：実際の画面寿命やブラウザーの動作に伴う対応。特定の不要な差し替え経路をなくすことと区別する。再描画時のID・ラベルの対応も共用画面部品の規約に根拠がある。
* HTTP失敗・通信断・契約に反する応答の検出と、ASP.NET Coreの並行アクセスに対する保存先の安全性：必要。独自の復旧UIや、使われない形式を受け入れることとは別である。
* 起動確認スクリプトのポート使用中、サーバー起動失敗・タイムアウト、起動後の終了・後始末：実際のOS・プロセスの動作条件であり、記録MVPの仮想的なエッジケースを作ったものではない。正常性確認はロードマップの開発基盤（ステップ0）に根拠がある。

実装・検証の進捗は対象のチャット、作業項目の状態はGitHub Projectを参照する。

## C005：Kotowariを応用した時間ルールDSL

* 状態：MVP後の検討課題。[Issue #48](https://github.com/HrmsTrsmgs/kizamu/issues/48)で追う。採用、具体的な言語仕様、実装は未決。
* 発言として確認済み：2026-11-29、開発者は記録時間の計上ルール、時間区間の集合演算、工数報告時の丸め処理や除外条件を用途候補に挙げた。
* 検討の前提：副作用のない宣言型DSLとし、言語自体のある程度の複雑さは許容する。定型的な業務フローへの組み込みを重視する。時間配分は引き続きGUIで扱い、単発の集計・分析、汎用マクロ機能、Kizamuのタスク管理ツール化は対象としない。
* 必要になった際に確認すること：各候補の具体的な利用場面、既存のGUI・集計・時間配分との責務境界、Kotowariを利用する利点と制約。検討の結果として採用・保留・不採用と理由を記録し、実装着手は別に判断する。
