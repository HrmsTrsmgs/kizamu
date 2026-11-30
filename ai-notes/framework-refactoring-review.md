# フレームワーク推奨・責務・可読性の全行レビュー

2026-11-29　対象は `codex/readability-second-pass` の `f75b434ec6523363e1a9d446a20acdcf882530dc`。以下のパスと行番号はすべてこのコミットに対するもの。別のチェックアウトでは `git show f75b434:<リポジトリ相対パス>` で該当版を参照できる。

**35件の修正候補**を整理した。同じ判断で直せる箇所は、複数言語・複数ファイルでも1件と数えた。A～E の29件は現在の仕様を基に着手順を検討できる。F の6件には表示仕様、配布条件、公開 API などの事前判断がある。各項目に修正箇所、理由、変更方法、維持すべき振る舞いを記した。調査は完了し、A01は再現テストの意図した失敗まで確認した。リファクタリング以外の10件の採否は確認済み。A02から、既存のリファクタリング作業ツリーで一件ずつ進める。

| 区分 | 修正の種類 | 件数 |
| --- | --- | ---: |
| A | 画面のライフサイクルとフレームワーク API | 6 |
| B | 責務・重複・ソースの可読性 | 6 |
| C | 言語機能と設定の更新 | 4 |
| D | テスト境界・準備・期待結果 | 8 |
| E | 開発基盤と依存規則 | 5 |
| F | 仕様・互換性を決めてから着手する項目 | 6 |

**最初に扱う候補**　D01 は層のテストが見逃す依存を、既に使っている実アセンブリで再現できる。A01 は両クライアントが使う SDK の契約に関わり、初期化回数の違いを観測済み。A02 は記録中の経過時間を表示するたびに起きる。F01 は静的検査の唯一の警告で、ログイン時の失敗をどう伝えるかを決めてから修正する。

## リファクタリング以外の採否レビュー（2026-11-29）

35件を変更の目的で再分類した。挙動を保つリファクタリング25件（A02～A06、B02～B06、C01～C04、D02・D03・D05～D08、E02～E04、F02・F06）、既存契約や検証の修正5件（A01・B01・D01・D04・E01）、製品・開発環境の改善5件（E05・F01・F03～F05）。F02・F06は互換性の事前確認を条件とする。

リファクタリング以外の10件は、すべて開発者が一件ずつ必要性・採否・対応時期を判断する。AIは判断材料として確認できた事実、未確認の影響、対応の選択肢を示す。A01については開発者から必要と思われるとの反応があり、基準版で追加テストの意図した失敗まで確認済み。製品コードは未変更。採否の確定は個々のレビュー結果を記録する。

| 項目 | 開発者の判断 | 現状・影響・対応候補 |
| --- | --- | --- |
| A01 | 対応する方針 | 通常のログアウト後の再ログインで共通JSがSDKを再初期化する。公式の初期化契約に沿って修正する。解除済みの接続へ結果が届かない既存の保証を維持し、複数のアカウント選択画面や認証方式の先取りは不要。 |
| B01 | 対応する方針 | 既存の呼び出しはすべてGoogleの具象型を使用しており、現在の利用者向け機能は失敗していない。既存の認証契約と組み立て関数の型が一致せず、契約を満たす実装を渡せない。引数型の修正だけで済み、新しい認証方式やテスト専用のログイン経路は不要。 |
| D01 | 対応する方針 | 既存のDomain・Application・PresentationのJSON依存禁止テストは、実際に使っているNewtonsoft.Jsonを対象に含めない。既知のライブラリ1種を検査に追加し、既存のInfrastructure型を対照に確認する。任意のJSONライブラリを推定する汎用検査は不要。 |
| D04 | 対応する方針 | テスト自体がReact rootを作る一方、終了時にDOMだけを除去するためコンポーネントの破棄処理が実行されない。現状の通常起動テストは1件で、別テストへの実害は未確認。元の起動経路を維持してrootを適切に解除できる範囲で整理する。 |
| E01 | 簡潔に書ける場合は対応 | 起動待ち完了後も出力の読み取りと蓄積が続くが、現在の実プロセス呼び出しは短時間の起動テスト1件で、finallyでプロセスを終了している。長時間稼働・繰り返し利用による実害は未確認。単純な購読解除ではプロセス存続中の出力排出や後続エラーの扱いも考える必要があり、今の利用範囲で複雑化する根拠は弱い。 |
| E05 | 対応する方針 | READMEにはNodeの層間依存方向が明記済みだが、自動検査がないことも明記されている。規約はすでに存在するため、既存ESLintの静的import検査で代表的な違反を検出する価値がある。新しい検査基盤や全ての間接依存を追跡する仕組みは不要。 |
| F01 | 両画面で失敗した旨とページ再読み込みの案内を表示 | SDKの提供元が利用できず `google` が存在しない状態では、共通描画関数が実際にReferenceErrorを投げる。ログインは利用開始の前提なので、表示できないことを知らせる意味がある。D019の失敗時方針に合わせた、両画面の短い失敗表示と通常の再読み込みを候補とする。自動復旧、専用再試行、複数の失敗原因別UIは追加の根拠がない。 |
| F03 | 現段階で対応する方針 | ボタン自体はTabで移動しEnter/Spaceで選択できる。ARIAタブとしての矢印移動・パネルの関連付けは不足している。現在は未指定以外の記録パネルが未実装なので、正式なプロジェクト別一覧に合わせ、公開前にタブとパネルの関係・キーボード操作を確認する。 |
| F04 | HTML標準のモーダルダイアログを使用する方針 | 背景を覆うダイアログがマウス操作を阻止しても、キーボードフォーカスは背後へ移動できる。現行の画面テストはダイアログを開いたままプログラムからログアウトするが、その操作が利用者向けに必要と合意した記録はない。通常のモーダルとして扱う場合は標準HTMLのdialogを検討し、キャンセル・登録・フォーカスの戻り先とログアウト時の下書き破棄を確かめる。 |
| F05 | 現在使用するバージョンで直接依存を明示する方針 | InfrastructureはGoogleライブラリ経由のNewtonsoft.Json 13.0.4を直接コードから使用し、Nodeテストはfastify・共有Domain・temporal-polyfillを直接importするが宣言がない。独立リリース・テスト単位を明確にするため、現行解決済みパッケージの直接参照を明示する価値がある。新規ライブラリ導入やバージョンアップは別途判断する。 |

開発者はA01・B01について必要そうとの判断を示し、D01の実施を了承した。D04の実施も了承した。E01は簡潔に書ける場合に対応することで了承した。E05の実施も了承した。F01は失敗時の表示で了承した。F03は現段階での対応を了承した。F04は標準のモーダルダイアログを利用する方針で了承した。F05は現在使用するバージョンで直接依存を明示する方針で了承した。10件の採否レビュー完了。E01は簡潔に書ける場合に対応する。製品コード、テスト、開発基盤のいずれの変更も、必要性のレビュー対象とする。開発者が合意した項目から、変更の種類に応じて既存のTDD・リファクタリング手順で進める。

照合した根拠はD019、READMEの依存方向と配布単位、該当コード・既存テスト、上記各項目の公式資料。今回、Google SDKが存在しない状態を外部通信なしで共通関数に与え、`ReferenceError: google is not defined` を確認した。実際のブラウザーでの失敗表示・キーボード操作は未検証。依存は現在のmanifestと復元済みのNuGet資産を確認した。参考資料は [Blazorのエラー処理](https://learn.microsoft.com/en-us/aspnet/core/blazor/fundamentals/handle-errors)、[npm workspacesの依存宣言](https://docs.npmjs.com/misc/workspaces/#adding-dependencies-to-a-workspace)、[NuGetのPackageReference](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files)。

## 現在の進行状況（2026-11-29）

リファクタリング25件は既存の `codex/readability-second-pass` 上で一件ずつ進め、まとめてmain宛てPRにする。別チャット「レビュー指摘の不具合・機能改善（main取り込み待ち）」は、先行PRのmain取り込み後に10件へ着手する。リファクタリングと機能修正は別々のPRと作業ブランチで扱う。A01の先行RedテストのみをGit stash（`4bdd163b1cf38e86c14473a42fa4c214fb629299`、対象 `tests/libraries/web-ui/render-google-button.test.ts`）に保全した。

A02は `847212c` でコミット済み。変更した製品コードは `src/frontends/react/src/presentation/timeRecords/useTimeRecordTimes.ts` のみ。表示用の時刻をstateに保持し、記録中だけタイマーで更新する。終了済みの記録は確定時刻を使用し、時計を取得しない。React全135テスト、製品ビルド、テスト型検査、双方のLint、差分検査が成功した。変更経路は既存の初回表示・記録中の分境界・終了済みの時計非取得・終了／破棄時のタイマー解放のテストで確認した。Vitestカバレッジ提供パッケージは未導入なので数値計測は未実施。

A03は `418aa1c` でコミット済み。Blazorの5つの必須コンポーネント引数からC#の`required`を除き、`[EditorRequired]`を維持した。名前と一覧には空の初期値、描画前に親から設定される必須の通知先・記録・ViewModelには`default!`を使用した。製品呼び出し元とテストの引数指定を確認。非増分解析ビルド、.NET全229テスト、変更した5行のカバレッジ（全行実行、分岐なし）、差分検査成功。ビルド・formatの既存診断BL0016のみ確認し、formatの終了コードは1。

A04は `44fe565` でコミット済み。Blazorの認証ボタンの通知先を `EventCallback<string>`、JSとの境界を `Func<string, Task>` とし、JSから呼ぶメソッドを `ReceiveCredentialAsync` に変更した。Appの手動再描画要求を除き、コンポーネントのイベント処理で更新する。製品5ファイル・テスト5ファイルを変更。非増分解析ビルド、.NET全230テスト、変更されたC#・Razorの実行可能行4/4（認証通知の分岐4/4）、JSの通知先呼び出しを代役で検証、差分検査成功。formatは既存BL0016のみで終了コード1。実Googleログインは未確認。

A05は `e75b97e` でコミット済み。`GoogleSignInButton.tsx` のuseRefとuseLayoutEffectをReact 19のcallback refへ変更し、接続時の描画と解除時の後始末をまとめた。依存値が同じ間の再描画でボタンを再生成しないこと、取り外し時に子要素を削除することをそれぞれテストに追加し、StrictModeの旧通知無効化を維持した。製品1ファイル・テスト1ファイルを変更。React全137テスト、製品ビルド、テスト型検査、双方のLint、差分検査成功。Vitestのカバレッジ提供パッケージは未導入。Node組み込みV8の計測も試みたがワーカーの対象ソースを取得できなかった。React 19ではクリーンアップを返すcallback refの通常の解除は戻り値を呼ぶので、nullを受け取る場合の分岐は通常経路で実行されない。ほかの変更経路はテストで照合した。

A06は `6c4f557` でコミット済み。BlazorのGoogleボタン接続関数をグローバル登録からESモジュールのexportへ変更。C#からimportし、モジュール参照を再利用して描画、IAsyncDisposableで.NETとJSの参照を解放する。HTMLから専用scriptを除き、共通モジュールの取り込み方は維持。製品3ファイル・テスト1ファイルを変更。非増分解析ビルド、.NET全232テスト、レンダラーの測定対象16行すべて・分岐14/14、差分検査、Development／Release発行物のHTTP配信、ReleaseのJSモジュールを代役で実行した接続確認が成功。Moqの設定式をJS実行と誤認した診断は当該設定式だけ理由付きで抑制した。formatはBL0016が従来の1件からimport・描画の2件に増えて終了コード1。エラー表示は別チャットのF01で対応予定。実Googleログインは未確認。

B02は `affde7e` でコミット済み。ASP.NET CoreのMapGroupとFastifyのprefixで共通パスを一箇所にまとめ、POSTだけの同一オリジン検査は子グループに置く。終了結果の応答変換は両言語で名前のある処理へ移し、ASP.NET CoreのDI登録名をAddTimeRecordServicesに変更した。両実装で変更前の末尾スラッシュの扱いを確認し回帰テストで維持した（ASP.NET Coreは末尾スラッシュの有無にかかわらず未認証なら401、Nodeの末尾スラッシュありは404）。製品5ファイル・テスト2ファイルを変更。ASP.NET Core/Domain全103テスト・非増分解析ビルド・format成功、変更対象4ファイルの行68/68・分岐4/4。Node全81テスト、製品ビルド、テスト型検査、製品・テストLint、差分検査成功。Nodeのカバレッジ提供パッケージがなく数値は未測定、既存の終了成功・不在・終了済み・予期しない保存障害と認証・同一オリジン検査のテストで各経路を照合した。

B03は `146b4f9` でコミット済み。Blazorの登録・取消の下書き破棄と閉鎖処理をProjectRegistrationViewModel.Closeに集約した。React Reducerは既に共通化済み。製品1ファイルを変更。.NET全233テスト成功、非増分解析ビルド成功、変更クラスの行13/13、分岐なし。formatは既存BL0016警告2件のみ、差分検査成功。GitHub Project #1のKizamu全行レビューのリファクタリング25件を実施してmainへ取り込む項目を進行中に登録した。

B04は `ee167de` でコミット済み。BlazorのTimeRecorderViewModelで操作受付判定と記録開始・終了をChangeRecordingAsyncに分離。Reactは既に受付判定が独立しているため変更不要。製品1ファイルを変更。.NET全233テスト成功、非増分解析ビルド成功、変更クラスの行28/28・分岐4/4。formatは既存BL0016警告2件のみ、差分検査成功。

B05は `c515bb0` でコミット済み。Reactのindex.htmlをBlazorと同様のインデントに整形し、タグ・属性・順序を維持。HTML1ファイルを変更。npm全ワークスペースビルド・型検査、全254テスト（React137件、通常起動テストを含む）、Lint成功。元のHTMLと本番生成HTMLのタイトル・root・SDK順序・script種別をjsdomで確認、JavaScript/CSS成果物名も変更なし。実行コードと分岐の変更なし、外部SDK実通信は未実施。差分検査成功。

B06は `1b8018a` でコミット済み。共有CSSの通常・選択タブの別名セレクター.project-defaultを削除し、.project-tabへ集約。全利用箇所では未指定タブも.project-tabを持ち、単独使用や独立公開契約はない。識別用classと既存テストは維持。CSS1ファイルを変更。8通り（未指定／通常×選択有無×無効有無）の適用宣言と計算スタイルが変更前後同一（jsdom）、長い名前の省略用プロパティを確認。実ブラウザーでの描画・レイアウト確認は未実施。Blazorの静的アセットとReact生成CSSで取り込みを確認。.NET非増分解析ビルド成功、既存BL0016警告2件、233テスト成功。npm全ワークスペースビルド・型検査・Lint・254テスト成功。変更した実行コード・分岐なし、差分検査成功。

C01は `a9ccc0e` でコミット済み。非推奨tseslint.configをESLint標準defineConfigへ5定義で移行し、推奨設定は配列展開不要の形へ整理。再公開3設定は変更不要。既存依存の範囲内。全8ワークスペースの追跡コード、代表拡張子・階層・dist、共通テスト補助の218設定をESLint APIで比較し、適用ルール・言語設定・無視状態の差0件。全ワークスペースLint・ビルド・型検査・254テスト成功、Domain・Reactの依存境界の許可／拒否例成功。設定モジュール5ファイルを変更、全変更設定のロードを確認、分岐なし、製品コード変更なし。差分検査成功。

C02は `6c5d3e7` でコミット済み。React製品tsconfig.app.jsonのTypeScript 6で常時有効のesModuleInteropとallowSyntheticDefaultImportsを省略し、vite/clientはtypesへ一元化（重複したvite-env.d.tsを削除）。テスト側はtypes上書きのため維持。設定1ファイル変更、参照1ファイル削除。TSコンパイラーAPIで製品/Vite設定/テスト3構成の実効オプション、診断、解決ファイル一覧（削除参照除く）、ambient型、import.meta.envとCSS型を比較し差なし。npm全ワークスペースビルド・型検査・254テスト・Lint成功、Vite生成JS/CSSファイル名不変。実行コード・分岐変更なし、差分検査成功。

C03は `a5ff096` でコミット済み。Blazorテスト補助HttpMessageHandlerMocksの3拡張メソッドをextension(Mock<HttpMessageHandler> self)に集約し、応答生成・要求一致件数と総件数の確認の内容を保持。既存の全呼び出し形式を維持。テスト補助1ファイルを変更。.NET非増分解析ビルド成功、233テスト成功、対象ファイル行20/20・分岐2/2（変更前と同じ。式ツリーの条件の真偽は個別計測対象外で論理式自体は変更していない）。format既存BL0016警告2件のみ、対象SARIF指摘なし、差分検査成功。

C04は `74c300b` でコミット済み。README対象PowerShell 7で無効なUseBasicParsingをヘルス確認と2代役から除いた。1秒のTimeoutSecをイベント期待値に加え、500ms待機・60回上限を維持。スクリプト1・テスト2ファイルを変更。PowerShell 7.6.9で既存3テストスクリプト（ヘルス6・共通起動4・両画面16ケース）成功、全7スクリプト構文・差分検査成功。分岐計測ツールはなく、ヘルスの200/非200・例外・実行中/終了・最終試行を既存ケースで照合。PSScriptAnalyzer未導入、実HTTP通信未実施。

D02は `74c300b` 基準で整理済み、人間レビュー・コミット了承待ち。BlazorとReactの終了後の表示テストで初回一覧を開始済みに設定し、開始クリックを除いた。終了対象と回数・待機状態・一覧だけの終了時刻と作業時間の検証は維持。開始接続と開始→終了→次の開始は既存画面・ViewModelテストで検証。テスト2ファイルが未コミット。変更テストの実行・全.NET233・全Vitest254テスト成功、ビルド・型検査・Lint成功。並行時のMSBuild子ノード終了は並列度2で再ビルド成功、Node起動テストの一度のタイムアウトは単独再実行81件成功。format既存BL0016警告2件のみ、差分検査成功。変更製品コードなし、変更テストの全操作と期待値を実行、テスト行カバレッジの計測は未実施。次はD03。25件中コミット済み14件、D02レビュー待ち1件、未着手10件。

## 対象と検証

Git 管理下の製品・テスト・スクリプトと、それらを構成する設定を先頭から末尾まで確認した。ソリューション、起動プロファイル、共通 MSBuild・TypeScript 設定、CSS、HTML、型宣言、テスト補助も含む。別途 README、作業指示、テスト記述方針、既存の判断・作業記録を照合した。`package-lock.json` は解決バージョンを確認した。機械生成されたロックの全行、依存パッケージの中身、ビルド生成物、個人設定は通読件数の外に置いた。

| 対象 | ファイル | 行 |
| --- | ---: | ---: |
| `src/` | 141 | 3,201 |
| `tests/` | 142 | 7,052 |
| `scripts/` | 4 | 186 |
| ルートの構成・設定 | 14 | 727 |
| **計** | **301** | **11,166** |

検証環境は .NET SDK 11.0.100／`net11.0`、C# 15、xUnit v3 4.0.2、bUnit 2.9.0、Node.js 24.18.0、PowerShell 7.6.9。採用パッケージは React 19.2.7、TypeScript 6.0.3、Vite 8.1.5、Vitest 4.1.10、Fastify 5.12.8、ESLint 10.7.0、typescript-eslint 8.65.0。推奨の適用可否はこの組み合わせで判定した。

| 基準版で実行した検証 | 結果 |
| --- | --- |
| `dotnet build Kizamu.Blazor.slnx --no-restore --no-incremental` | 成功。`GoogleSignInButtonRenderer.cs` 20行に `BL0016` が1件 |
| `dotnet test Kizamu.Blazor.slnx --no-build` | 8プロジェクト・229件成功、スキップ0 |
| `dotnet format Kizamu.Blazor.slnx --verify-no-changes --no-restore --severity info` | 終了コード1。上記と同じ `BL0016` |
| ルートの `npm run build`、`npm run lint`、`npm test` | ビルド・lint 成功。Domain 32、共通 Web UI 4、React 135、Node 80の計251件成功 |
| `tests/scripts/` の3本の `*.Tests.ps1` | すべて成功 |
| 小さい動作確認 | GIS 代役の初期化回数、Fastify の末尾スラッシュ、認証インターフェースを渡した際の型エラー、TypeScript 設定の実効値、標準 Promise API の現行テスト環境での型解決を確認 |

今回のテスト結果は変更前の基準値。Google 実サービスへのログイン、実ブラウザーのキーボード操作、Release 発行物の配信は今回未検証。該当する項目の完了条件に含めた。動作・契約の修正時は不足する観測を先にテストにし、挙動を保つ整理では既存の保証先を照合する。テストを削る場合は削除前後の分岐・条件まで比較する。

## A　画面のライフサイクルとフレームワーク API

### A01　Google の初期化をページで一度にし、ボタンの表示と分ける

`src/libraries/web-ui/render-google-button.js:2`、`src/frontends/react/src/components/authentication/GoogleSignInButton.tsx:13`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Authentication/AuthenticationControls.razor:31`、`tests/libraries/web-ui/render-google-button.test.ts:18`

再ログインや React StrictMode で要素を作り直すたび、共有関数が `initialize` を再実行し、SDK のページ共通設定と通知先を置き換える。代役で同じ関数を2回呼ぶと初期化2回・描画2回になった。両クライアントはそれぞれのページで初期化を所有し、要素の接続ごとに `renderButton` を呼ぶ。最新の通知先へ引き渡し、取り外したボタンの結果は破棄する。取り外し後に届く結果の識別には、必要に応じて GIS がボタンに対応付けて返す `state` を使える。 [Google Identity Services の初期化とボタン](https://developers.google.com/identity/gsi/web/reference/js-reference#google.accounts.id.initialize)

**確認方法**　共有ライブラリで「初期化1回・描画2回」、指定 client ID、再接続後の通知先、既存の子要素を残す／消す契約を確認する。各クライアントで初回ログイン→ログアウト→別トークンで再ログインする経路を通す。最初の通知先をキャッシュするだけでは再ログインが壊れる。

### A02　React の描画から現在時刻の取得を移す

`src/frontends/react/src/presentation/timeRecords/useTimeRecordTimes.ts:8`、`tests/frontends/react/presentation/timeRecords/useTimeRecordTimes.test.ts:22`

現在はカウンターを1秒ごとに増やし、描画のたびに `Temporal.Now.instant()` を読み直す。同じ props と state から別の表示が出る。記録中に表示する現在時刻を state に保持し、初期表示時に遅延初期化してタイマーで時刻を更新する。終了済みは `endedAt` を直接使う。終了済みから別の記録中の表示へ切り替わるときも初回の基準時刻を更新する。 [React の描画の純粋性と時計の例](https://react.dev/reference/rules/components-and-hooks-must-be-pure#components-and-hooks-must-be-idempotent)

**確認方法**　初回の表示、経過時間の分境界、終了済みでは時計取得0回、記録終了と unmount の双方でタイマー0件を確認する。表示整形と Domain の時間計算をそのまま使う。

### A03　Blazor の必須コンポーネント引数を `[EditorRequired]` に揃える

`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Authentication/AuthenticationControls.razor:24`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Projects/ProjectRegistrationDialog.razor:22`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/TimeRecords/TimeRecordListView.razor:23`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/TimeRecords/TimeRecordTimesView.razor:29`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/TimeRecords/TimeRecorderView.razor:19`

この5件で `[Parameter, EditorRequired]` と C# の `required` を併用している。Blazor は引数を生成後にリフレクションで設定し、Microsoft はこの用途で `required` を避けるよう明記している。`[EditorRequired]` は維持する。名前と一覧には意味のある初期値を使い、必須モデルは呼び出し元を全件確認して null 許容警告の扱いを決める。認証通知は A04 と合わせられる。 [Microsoft のコンポーネント引数の指針](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/?view=aspnetcore-11.0#component-parameters)

**確認方法**　Razor の呼び出し元と bUnit の引数指定を照合し、ビルド時に必須引数の診断が働くこと、必須モデルの代わりに架空の値を導入していないことを確認する。

### A04　Blazor の認証通知を完了まで追えるイベントにする

`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/IGoogleSignInButtonRenderer.cs:9`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/GoogleSignInButtonRenderer.cs:16`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Authentication/AuthenticationControls.razor:36`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/App.razor:37`

JS からの資格情報が `Action<string>`、`void ReceiveCredential` を通り、親が `_ = InvokeAsync(StateHasChanged)` で別に描画を要求している。コンポーネント引数を `EventCallback<string>`、レンダラー境界を `Func<string, Task>`、JS から呼ぶ操作を `Task` にし、コンポーネントの `InvokeAsync` を経由して通知の完了を伝える。親の手動再描画を外せる。 [Blazor の EventCallback](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/event-handling?view=aspnetcore-11.0#eventcallback)

**確認方法**　認証直後の表示更新、二重通知時のセッション保護、再表示後は新しい通知先へ1回、破棄後は通知なしを確認する。JS からの呼び出しで発生した失敗も観測できるようにする。

### A05　React のログインボタンの接続と後始末を callback ref にまとめる

`src/frontends/react/src/components/authentication/GoogleSignInButton.tsx:10`、`tests/frontends/react/components/authentication/GoogleSignInButton.test.tsx:5`

`useRef` と `useLayoutEffect` が同じ DOM 要素の接続期間だけを管理し、`current!` とその成立条件のコメントが必要になっている。React 19 の callback ref で接続された要素を受け、戻り値で旧通知の無効化と子要素の除去を行える。関数の参照を安定させ、無関係な親の再描画でボタンを作り直さない。 [React 19 の ref クリーンアップ](https://react.dev/blog/2024/12/05/react-19#cleanup-functions-for-refs)

**確認方法**　StrictMode の接続→解除→再接続、古い通知0回・新しい通知1回、unmount の後始末を確認する。A01 が扱う SDK の初期化回数とは別の契約として検証する。

### A06　Blazor 固有の JS 関数をモジュールとして読み込む

`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/wwwroot/google-sign-in.js:1`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/wwwroot/index.html:13`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/GoogleSignInButtonRenderer.cs:20`、`tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/GoogleSignInButtonRendererTests.cs:10`

現在はアプリ用関数を `window.kizamuGoogleSignIn` に登録し、HTML の script 順と C# の文字列名で結んでいる。Blazor の JS 分離に沿って橋渡し関数を export し、レンダラーが `import` した `IJSObjectReference` を利用・解放する。既存の共有 JS の責務と Google 提供のスクリプト読み込みを保つ。 [Blazor の JavaScript モジュール分離](https://learn.microsoft.com/en-us/aspnet/core/blazor/javascript-interoperability/location-of-javascript?view=aspnetcore-11.0#javascript-isolation-in-javascript-modules)

**確認方法**　bUnit でモジュール呼び出しへの値の受け渡しと .NET 参照の解放を確認する。開発起動と Release 発行物で相対パスを確認し、初回表示・再表示とも動くことを確かめる。

## B　責務・重複・ソースの可読性

### B01　Node のアプリ生成が認証の契約を受け取れるようにする

`src/backends/node/app.ts:10`、`src/backends/node/api/authentication/bearerAuthentication.ts:3`、`src/backends/node/api/timeRecords/timeRecordEndpoints.ts:9`

既定値の推論で `createApp` の引数が具象の `GoogleIdTokenVerifier` 型になっている。同じ `IdTokenVerifier` を受け取るはずのルートに至る前に、正しく契約を満たす代役が private フィールド不足で型エラーになることをコンパイラーで確認した。引数に既存の `IdTokenVerifier` を明記し、既定値の Google 実装を保つ。

**確認方法**　契約だけを実装した代役で `createApp` を型検査し、ルートの認証テストを行う。公開鍵による実検証と通常起動の代表経路は引き続き実際の構成で通す。

### B02　記録 API の共通パスと POST 専用の制約をルートの構造で表す

`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api/Program.cs:23`、`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api/Endpoints/TimeRecords/EndTimeRecordEndpoint.cs:18`、`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api/Endpoints/TimeRecords/GetTimeRecordsEndpoint.cs:16`、`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api/Endpoints/TimeRecords/StartTimeRecordEndpoint.cs:16`、`src/backends/node/api/timeRecords/timeRecordEndpoints.ts:18`

両サーバーで3ルートに `/api/time-records` が散っている。ASP.NET Core は `MapGroup`、Fastify はプラグインの `prefix` で各実装内の基点を一度だけ定義し、その下で POST のみ同一オリジンを要求する。終了ハンドラーでは 404・409 への変換に名前を付け、認証コールバックの入れ子から切り出す。サービス登録名 `AddTimeRecordOperationsFactorys` も実際の登録範囲を表す名前に直す。 [ASP.NET Core のルートグループ](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.builder.endpointroutebuilderextensions.mapgroup)・[Fastify のルート仕様](https://fastify.dev/docs/latest/Reference/Routes/#route-prefixing)

**確認方法**　一覧・開始・終了で従来の URL、HTTP メソッド、認証の順序、200／201／401／403／404／409、終了失敗時の保存内容を照合する。Node の未認証 GET は末尾スラッシュなしが401、ありが404と実測した。prefix 下の `/` には必要に応じ `prefixTrailingSlash: "no-slash"` を指定する。

### B03　プロジェクト登録ダイアログを閉じる状態変更を一か所に置く

`src/frontends/blazor/Kizamu.Frontend.Blazor.Presentation/Projects/ProjectRegistrationViewModel.cs:24`、`src/frontends/react/src/presentation/projects/projectRegistrationReducer.ts:27`

Blazor の `Cancel` と `Register` がともに下書きを空にしてダイアログを閉じる。後処理を `CloseAndClearDraft` などの private メソッドにまとめる。`Register` は現在どおり入力名で追加してから閉じる。React の reducer は既に両操作の終了状態を一か所に定義している。

**確認方法**　キャンセルでは登録0件、登録では指定された名前が1件、いずれも閉じて次回は空欄になることを ViewModel で確認する。

### B04　Blazor の記録切り替えで、受付条件と一覧更新を順に読めるようにする

`src/frontends/blazor/Kizamu.Frontend.Blazor.Presentation/TimeRecords/TimeRecorderViewModel.cs:37`、`tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/TimeRecords/TimeRecorderViewModelTests.cs:125`

条件演算子の中に非同期ラムダと開始／終了の分岐がある。受付可能かを公開操作で判定し、実際の記録切り替えを名前のある private 操作として `RunOperationAsync` に渡す。終了は同じ位置を書き換え、開始は末尾に加える。通信状態の管理は既存メソッドに任せる。

**確認方法**　初回取得中・操作中の追加要求0件、開始・終了各1件、一覧順、失敗時に確定済み一覧を保持して操作を止めることを ViewModel のテストで確認する。

### B05　React の起動 HTML を編集できる形に整形する

`src/frontends/react/index.html:2`

手書きのソースで head、body、Google SDK、マウント先、Vite の起動スクリプトがすべて1行に連なっている。要素と親子関係が読めるインデントに戻し、script の位置と同期・モジュールの区別を保つ。

**確認方法**　Vite 本番ビルド後の HTML と通常起動テストで、ページタイトル・root・SDK の読み込み順を確認する。

### B06　プロジェクトタブの共通スタイルを `.project-tab` で表す

`src/libraries/web-ui/app.css:163`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Projects/ProjectTabs.razor:9`、`src/frontends/react/src/components/projects/ProjectTabs.tsx:23`

両画面とも未指定タブに `project-default project-tab` を付けている。基本スタイルと選択スタイルで `.project-default` を併記する必要がある公開利用例を確認し、同じ契約の利用箇所だけなら `.project-tab` にまとめる。未指定タブを識別するクラス自体はテストされている。

**確認方法**　両画面で未指定・通常・選択中の3表示と長い名前の省略を確認する。スタイルシート単体の利用者が `.project-default` だけを付ける契約なら別名セレクターを残す。

## C　言語機能と設定の更新

### C01　ESLint が提供する `defineConfig` へ移行する

`src/backends/node/eslint.config.js:5`、`src/domains/typescript/eslint.config.js:9`、`src/frontends/react/eslint.config.js:10`、`src/libraries/web-ui/eslint.config.js:5`、`tests/domains/typescript/eslint.config.js:5`

5定義が `typescript-eslint` の非推奨ヘルパー `tseslint.config` を使用し、ほかのテスト用3設定がそのまま再公開している。`eslint/config` の `defineConfig` を使う。両者は `extends` 内の `files` と外側の `files` の合成方法が異なるため、単純置換では適用範囲を保証できない。 [typescript-eslint の移行説明](https://typescript-eslint.io/packages/typescript-eslint/#config-deprecated)

**確認方法**　代表の製品 `.ts`、React `.tsx`、共有 `.js`、テスト、ビルド出力で `eslint --print-config` を比較する。Domain・React の依存規則に対する許可例／拒否例と全 workspace の lint を実行する。

### C02　TypeScript 6 と Vite の重複した型設定を整理する

`src/frontends/react/tsconfig.app.json:6`、`src/frontends/react/src/vite-env.d.ts:1`、`tests/frontends/react/tsconfig.json:6`

`esModuleInterop: true` と `allowSyntheticDefaultImports: true` は現行の設定で省略しても実効値が true のままになることをコンパイラー API で確認した。`vite/client` は製品用 `types` と1行の参照ファイルの両方にあるので製品側の宣言元を一本にする。テスト側は `types` 配列を上書きするため個別に確認する。 [TypeScript 6.0 の設定変更](https://www.typescriptlang.org/docs/handbook/release-notes/typescript-6-0.html)・[Vite のクライアント型](https://vite.dev/guide/features.html#client-types)

**確認方法**　変更前後の実効オプション、`import.meta.env`・CSS import・テストの型解決、Vite 本番ビルドを確認する。`target` やサポートするブラウザーの範囲はこの変更から独立して扱う。

### C03　同じ Moq レシーバーを C# の拡張ブロックにまとめる

`tests/frontends/blazor/TestSupport/HttpMessageHandlerMocks.cs:23`

`RespondWithJson`、`RespondWith`、`VerifyRequest` が同じ `this Mock<HttpMessageHandler>` を繰り返す。プロジェクトの記法に沿って1個の `extension(Mock<HttpMessageHandler> ...)` にまとめる。生成する静的メソッドと内部の確認用関数は既存の役割に置く。 [C# の拡張メンバー](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/extension-methods)

**確認方法**　テスト側の既存の呼び出し形式、要求ごとの応答生成、指定条件を満たす回数と要求の総回数の両方が維持されることを確認する。

### C04　PowerShell 7 で効力のない `-UseBasicParsing` を外す

`scripts/Wait-HealthEndpoint.ps1:11`、`tests/scripts/Wait-HealthEndpoint.Tests.ps1:11`、`tests/scripts/Check-Frontends.Tests.ps1:49`

README の対象は PowerShell 7 以降。`Invoke-WebRequest` でこのスイッチは互換性のために残っており、解析方式を変えない。呼び出しとテスト用代役の引数を合わせて整理する。 [PowerShell の Invoke-WebRequest](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.utility/invoke-webrequest?view=powershell-7.6#-usebasicparsing)

**確認方法**　200 応答・起動途中の例外・プロセス終了・試行打ち切りを既存の PowerShell テストで確認する。1秒の要求タイムアウトと待機間隔を維持する。

## D　テスト境界・準備・期待結果

### D01　層の依存テストで Newtonsoft.Json も検出する

`tests/TestSupport/AssemblyReferenceInspector.cs:28`、`tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/AssemblyReferenceInspectorTests.cs:19`、`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure/Authentication/GoogleIdTokenVerifier.cs:3`、`tests/domains/dotnet/Kizamu.Domain.Tests/DomainDependenciesTests.cs:1`

`AssemblyReferenceInspector.Json` の列挙に入るのは `System.Text.Json` と `System.Net.Http.Json` だけ。実際にバックエンドの Infrastructure は `Newtonsoft.Json` を直接使用している。現状、禁止層が同ライブラリを参照しても既存の JSON 依存テストを通過する。既知の JSON アセンブリとして追加する。

**確認方法**　まず既に直接参照している Infrastructure の型を正の対照にして、現在の検査がその参照を拾えないことをテストで示す。既存2種の検出と Domain・Application・Presentation の「参照なし」も保つ。禁止層へテスト用依存を追加する必要はない。

### D02　終了後の画面テストは、開始済みの一覧を前提にする

`tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/TimeRecords/TimeRecorderViewTests.cs:78`、`tests/frontends/react/components/timeRecords/AuthenticatedTimeRecordsView.test.tsx:64`

終了後の表示を見るために、両画面で開始ボタンも押している。既存の一覧取得の代役に開始済み記録を1件返させ、操作は終了ボタンの1クリックにする。開始ボタンの接続は別の既存テストに対応している。

**確認方法**　正しい記録を1度終了する、操作欄は待機中に戻る、終了時刻と作業時間は一覧だけに出る、という観測を維持する。開始→終了→次の開始での順序は ViewModel の対応テストに残す。

### D03　モックの中に隠れている期待結果を本文へ出す

`tests/libraries/web-ui/render-google-button.test.ts:24`、`tests/libraries/web-ui/render-google-button.test.ts:36`

呼び出し順は内部の序数を比較し、描画時点の子要素数は代役の中で assert している。順序は Vitest 4 の `toHaveBeenCalledBefore` で表し、子要素数は描画を受け取った瞬間に記録して本文で期待値と比較する。 [Vitest の呼び出し順 matcher](https://vitest.dev/api/expect#tohavebeencalledbefore)

**確認方法**　初期化と描画の実行回数、指定引数、描画の時点で既存要素が残る／消えるという2ケースを残す。描画が一度も呼ばれない場合にもテストが失敗することを確認する。

### D04　通常起動の React テストで、自ら生成した root を解除する

`tests/frontends/react/startup.test.tsx:5`、`src/frontends/react/src/main.tsx:1`

このテストは本物のエントリーポイントを import して `createRoot` を呼ぶ。テスト後は `document.body.innerHTML` を空にするだけで、Testing Library が作っていない root の cleanup は走らない。テスト側で実際の `createRoot` に委譲して戻り値を捕捉し、後始末で `act` 内の `root.unmount()`、DOM・グローバルの復元の順にする。 [React の root.unmount](https://react.dev/reference/react-dom/client/createRoot#root-unmount)

**確認方法**　実際のエントリーポイントと StrictMode を通し、初回・再ログインそれぞれの Bearer と画面表示を引き続き検証する。製品側へのテスト専用 export は不要。

### D05　プロキシの Theory に、その仕様を左右するデータだけを渡す

`tests/frontends/blazor/Kizamu.Frontend.Blazor.Server.Tests/Hosting/ApiProxyTests.cs:27`、`tests/frontends/blazor/Kizamu.Frontend.Blazor.Server.Tests/Hosting/ApiProxyTests.cs:56`、`tests/frontends/blazor/Kizamu.Frontend.Blazor.Server.Tests/Hosting/ApiProxyTests.cs:78`

パス・メソッド・要求本文・応答ステータス・応答本文の5件が、同じ3行の表をすべて実行する。要求本文の検証だけはさらに条件分岐する。仕様ごとの表に分け、パスとクエリ、GET／POST、本文の有無とメディアタイプ、200／201／404 の透過、エラー応答本文の透過を明示する。

**確認方法**　元の15通りで何を観測していたかを移行先と照合する。バックエンドの404時もプロキシ自身の404に置き換わっていないことを、ステータスと応答本文で確認する。減らす件数を目標にしない。

### D06　開始・終了のテストデータに、入力と期待する要求を直接書く

`tests/frontends/react/presentation/timeRecords/timeRecorderViewModel.test.ts:110`、`tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/TimeRecords/TimeRecorderViewModelTests.cs:122`

「終了操作か」の真偽値から、初期一覧、保留する応答、成功結果、開始と終了の期待回数を何度も組み直している。ケース名と一緒に初期一覧・対象操作・期待回数を指定する。C# は少数の名前付きケースと既存準備、TS は型付きのケースデータで、読んだ人がどちらの操作かを逆算する必要をなくす。

**確認方法**　保留・成功・失敗を開始と終了の両方で照合する。実行した側1回、反対側0回、失敗後に一覧を再取得しないことと、状態を保持することがテスト本文から読めるようにする。

### D07　Application の一覧変換を検証するテストを対応する層へ寄せる

`tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/TimeRecordListOperationTests.cs:12`、`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordListOperation.cs:14`、`tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/InMemoryTimeRecordRepositoryTests.cs:1`

Application の `TimeRecordListOperation` を対象とするテストが Infrastructure 配下にあり、具体的な保存クラスを毎回用意している。空一覧と結果の項目・順序は、既存の `ITimeRecordRepository` に既知の記録を返させて Application の対応階層で確認できる。取得後に保存内容が変わるケースは、保存先のスナップショットと取得済み結果の独立性のどちらを検証しているか照合する。

**確認方法**　保存順・終了時刻の有無・取得済み一覧の独立性それぞれの保証先を対応付ける。具体ストアの保存・更新・並行性は Infrastructure に残す。公開操作の集約も採用する場合は F06 と合わせてファイルの移動を一度で済ませる。

### D08　再ログインの名前とテストで区別する対象を一致させる

`tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/AppTests.cs:83`、`tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/AppTests.cs:217`、`tests/frontends/react/App.test.tsx:16`、`tests/frontends/react/App.test.tsx:82`

「前の利用者のプロジェクトが残りません」という両テストで、前後とも同じ固定トークンを渡している。ここで保証しているのはログアウトを挟んだ画面セッションの初期化なので、その語でテスト名を明確にする。利用者ごとの保存データ分離はサーバーの契約として確認する。

**確認方法**　一度目のセッションでプロジェクトを登録し、ログアウト→再ログイン後に消えることを維持する。異なるトークンを送る起動経路の検証と、異なる利用者間で保存内容を共有しない既存テストも残す。

## E　開発基盤と依存規則

### E01　Node の起動待ちが購読したイベントを待機終了時に解除する

`tests/backends/node/test/waitForListeningUrl.ts:9`、`tests/backends/node/test/waitForListeningUrl.test.ts:15`、`tests/backends/node/serverStartup.test.ts:15`

成功・失敗・タイムアウトの後に解除するのはタイマーだけで、stdout／stderr の `data` とプロセスイベントの一部が残る。待機中のハンドラーに名前を付け、終了時に自分が登録したものだけを外す。プロセス存続中の出力の排出と、以降の `error` を扱う責任は所有側で受け持つ。 [Node.js のイベント購読と解除](https://nodejs.org/api/events.html#emitteroffeventname-listener)

**確認方法**　分割出力、改行待ち、起動エラー、終了と標準エラー、タイムアウトの既存テストに、完了後の購読解放を対応付ける。他者のリスナーを消さず、実プロセス起動・終了のテストが完走することを確認する。

### E02　PowerShell の画面起動テストを準備・起動結果・後始末ごとに読めるようにする

`tests/scripts/Check-Frontends.Tests.ps1:3`、`tests/scripts/Check-Frontends.Tests.ps1:96`、`tests/scripts/Check-Frontends.Tests.ps1:185`

準備関数が引数にない呼び出し元の `$kind` に依存し、二重ループが成功時の引数、失敗時の診断、ログ・プロセスの後始末まで一度に判定する。まずシナリオを準備関数へ明示的に渡す。共通の後始末、起動成功、起動失敗に検証を分け、各シナリオから期待条件と失敗理由が追えるようにする。

**確認方法**　React・Blazor 両方でポート確認、ビルド失敗時の中断、確認順、起動対象、子プロセス終了、一時ログ削除、後始末前に読めた標準エラー・標準出力の違いを維持する。

### E03　起動用 DLL のフレームワーク名をビルド定義から得る

`scripts/FrontendCheck.ps1:12`、`Directory.Build.props:3`、`tests/scripts/Check-Frontends.Tests.ps1:209`

`net11.0` と出力ディレクトリの規約がスクリプトとテストに重複している。ビルドしたプロジェクトの `TargetPath` を MSBuild の `-getProperty:TargetPath` 等から受け取る。確認対象は実際に起動する DLL なので、起動する実行ファイルや子プロセス構造まで変える必要はない。 [MSBuild のプロパティ取得](https://learn.microsoft.com/en-us/visualstudio/msbuild/evaluate-items-and-properties)

**確認方法**　別の出力先を返す代役でパスの反映を確認する。実際の Debug ビルドで対象 DLL・作業ディレクトリ・URL 引数・終了処理を確認し、スタブにも `net11.0` を固定しない。

### E04　8個の .NET テストプロジェクトに共通の実行設定をまとめる

`tests/Directory.Build.props:3`、`tests/domains/dotnet/Kizamu.Domain.Tests/Kizamu.Domain.Tests.csproj:4`、`tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/Kizamu.Frontend.Blazor.Client.Tests.csproj:1`

8個の `*.Tests.csproj` が xUnit、VSTest、アサーション、カバレッジ収集と `OutputType=Exe` を個別宣言している。実行可能なテストプロジェクトだけが読む小さい共通 props に集める。各テスト固有の参照、Razor SDK、`PrivateAssets` の現行の差は評価後の MSBuild 項目で比較する。 [MSBuild のディレクトリ別カスタマイズ](https://learn.microsoft.com/en-us/visualstudio/msbuild/customize-by-directory)

**確認方法**　各ソリューションと単独テストプロジェクトの restore・build・test、テスト検出件数、収集器の認識を確認する。共通補助の `.csproj` と JS の `.esproj` にテストランナー参照が流入しないよう条件を確認する。

### E05　Node バックエンドの層の依存方向を静的検査の対象にする

`src/backends/node/eslint.config.js:5`、`src/backends/node/application/timeRecordOperations.ts:1`、`src/backends/node/app.ts:1`、`tests/domains/typescript/dependencyBoundaries.test.ts:1`

Domain と React には禁止依存を検出する規則とそのテストがある。Node バックエンドの ESLint は推奨セットだけで、Application が API や具体 Infrastructure を import しても境界の逆転を検出できない。既存 ESLint の `no-restricted-imports` を層別の `files` に限定し、組み立て役 `app.ts` が必要とする依存は許す。 [ESLint の no-restricted-imports](https://eslint.org/docs/latest/rules/no-restricted-imports)

**確認方法**　通常 import と `import type` で許可例・拒否例を用意し、相対パスや `.js` 付きの実際の記法で規則が届くことを確認する。既存の Node テスト用設定は製品設定を再公開するため、テスト自身の意図した import も確認する。

## F　仕様・互換性を決めてから着手する項目

### F01　Google ボタンの JS が失敗したときに何を知らせるか

`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/GoogleSignInButtonRenderer.cs:20`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Authentication/AuthenticationControls.razor:33`、`tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/GoogleSignInButtonRendererTests.cs:13`

現行 SDK のビルドと静的検査の両方で `BL0016` が出る。`InvokeVoidAsync` の例外を扱う場所がなく、画面側では描画を呼ぶ前に再描画フラグを落としている。今回確認できたのは警告と制御の流れまでで、ログイン不能時の表示仕様は未確定。 [ASP.NET Core の診断一覧](https://github.com/dotnet/aspnetcore/blob/main/docs/list-of-diagnostics.md)

**確認方法**　何を利用者に示すか、通常のページ再読み込みでよいかを1件として決める。その期待結果を先にテストにし、該当する JS 例外を適切な境界で扱う。空の catch や警告の一括無効化で成功扱いにしない。A04・A06 のいずれを採る場合も、失敗した経路で検証する。

### F02　Blazor 配信ホストを `MapStaticAssets` に移せる範囲を確かめる

`src/frontends/blazor/Kizamu.Frontend.Blazor.Server/Program.cs:4`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Kizamu.Frontend.Blazor.Client.csproj:3`、`.gitignore:18`

ホストは `UseBlazorFrameworkFiles` と `UseStaticFiles` で配信する。.NET 11 の標準候補は `MapStaticAssets`。ビルド・発行時に判明するファイルと、運用時に追加するファイルでは適する配信方法が異なる。Debug のマニフェストで WASM の起動スクリプト、共有 CSS・JS、HTML の登録を確認した。 [Microsoft の Blazor 静的ファイル配信](https://learn.microsoft.com/en-us/aspnet/core/blazor/fundamentals/static-files)

**確認方法**　別リリースのホストのまま、Release 発行物で `/`、SPA フォールバック、`/_framework`、CSS・JS の内容と MIME、`/api` の YARP 中継を検証する。ローカル設定 `wwwroot/appsettings.json` を発行前／後に置く運用を確認し、必要な範囲の静的ファイル配信を残す。

### F03　プロジェクトタブのキーボード操作を決める

`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Projects/ProjectTabs.razor:6`、`src/frontends/react/src/components/projects/ProjectTabs.tsx:20`、`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/TimeRecords/TimeRecorderView.razor:1`、`src/frontends/react/src/components/timeRecords/AuthenticatedTimeRecordsView.tsx:26`

両画面は `tablist`・`tab`・`aria-selected` を使うが、選択中タブへの Tab 停止位置の集約、左右キー、対応する `tabpanel` の関連付けがない。APG のタブとして操作させるなら、矢印でフォーカスだけを動かすか、そのまま選択を切り替えるかを決め、両画面を揃える。 [WAI-ARIA APG の Tabs Pattern](https://www.w3.org/WAI/ARIA/apg/patterns/tabs/)

**確認方法**　未指定・同名2件・追加後のタブで、マウス・Tab・矢印・必要な Enter／Space、フォーカス位置、選択状態、パネルとの対応を実ブラウザーで確認する。プロジェクトへの記録紐付けは今回の前提にしない。

### F04　登録ダイアログを開いたまま背景を操作できる契約を明確にする

`src/frontends/blazor/Kizamu.Frontend.Blazor.Client/Projects/ProjectRegistrationDialog.razor:1`、`src/frontends/react/src/components/projects/ProjectRegistrationDialog.tsx:20`、`tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/AppTests.cs:70`、`tests/frontends/react/App.test.tsx:70`

両画面はオーバーレイを描く一方、背景へのフォーカスを抑止していない。既存テストはダイアログを開いたままログアウトする。単純に `aria-modal` を付けたり `showModal()` に移したりすると、この操作とアクセシビリティ上の説明が食い違う。 [WAI-ARIA APG の Modal Dialog Pattern](https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/)

**確認方法**　背景操作が必要なら非モーダルとしてフォーカスの出入りを設計する。モーダルなら初期フォーカス、内部の Tab 移動、Escape、起点への復帰と背景操作の抑止を先に仕様化する。下書きが次のセッションに残らない保証を保ち、両画面の実ブラウザーで確認する。

### F05　直接使っているパッケージをどの配布単位で宣言するか

`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure/Authentication/GoogleIdTokenVerifier.cs:3`、`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure/Kizamu.Backend.AspNetCore.Infrastructure.csproj:10`、`tests/backends/node/package.json:13`、`tests/backends/node/api/timeRecords/timeRecordEndpointTestSupport.ts:2`、`tests/backends/node/application/timeRecordOperations.test.ts:1`

C# はコードで `Newtonsoft.Json` を使い、直接参照は `Google.Apis.Auth` のみ。現在は推移的に 13.0.4 を解決する。Node のテスト workspace は `fastify` の型、`kizamu-domain-typescript`、`temporal-polyfill` を直接 import するが自分の manifest に宣言していない。ルート一括 restore／install の成功だけでは依存の所在が読み取れない。

**確認方法**　採用済み機能で直接利用を消せる箇所を先に検討する。残るものは製品とテストの配布単位ごとに、バージョン、ライセンス、ロックファイル、単独ビルドへの影響を示す。明示参照を追加する場合は了承後、対象プロジェクトから restore／型検査・テストする。

### F06　C# の作業記録操作を1つの利用者向け API に集めるか

`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordOperations.cs:10`、`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordStartOperation.cs:18`、`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordEndOperation.cs:19`、`src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application/TimeRecords/TimeRecordListOperation.cs:14`、`tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests/TimeRecords/TimeRecordOperationsFactoryTests.cs:49`

`TimeRecordOperations` は呼び出すたびに3種の公開 `*Operation` のいずれかを作り、その `Execute` へ委譲する。保存先と時刻の取得元は既に同じ利用者向け操作に束ねられている。個別の公開型を契約として利用している箇所を確認し、外部互換性が許せば実処理を `Start`・`End`・`GetRecords` に置く。個別型が利用契約なら公開面を維持する。

**確認方法**　直接公開される結果型、確定した時刻、一覧順、他利用者からの不在、二度目の終了拒否、並行終了で一方だけ成功する保存の原子性を照合する。Domain と Application の例外の境界、Mapperly の変換、既存の利用者との互換性を検証する。

## 現在の書き方を維持する理由

- **Domain と比較方法**　C# の不変 `record` と `with`、TypeScript の `TimeRecord.end` が新しい記録を返す設計は D019 の前提と整合する。テストで Domain クラスまで保証する箇所は `toStrictEqual`、JSON や表示列の値と順序を保証する箇所は構造比較が適する。採用中の Vitest で日時が異なる `Temporal.Instant`・時間量・記録の比較も確認した。
- **React の記録 ViewModel**　`useTimeRecorder` は `useSyncExternalStore` に安定した購読関数とキャッシュ済みスナップショットを渡し、初回取得の多重実行を ViewModel が防ぐ。状態遷移・未確認状態・順序のテストは ViewModel に置く。 [React の useSyncExternalStore](https://react.dev/reference/react/useSyncExternalStore#im-getting-an-error-the-result-of-getsnapshot-should-be-cached)
- **記録 JSON と配布境界**　Blazor DTO の `[JsonRequired]` は `endedAt` の欠落を拒否し、明示的な `null` を許す D018／D019 の契約を表す。全 JSON のコンストラクター引数を一律必須にすると、正常性確認で `{}` を受け取った場合の扱いまで変わる。HTTP DTO・Domain の変換と、別々に配布できる各サーバー・クライアントの境界も保持する。 [System.Text.Json の必須プロパティ](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/required-properties)
- **テスト用 `deferred` と新しい標準 API**　`tests/frontends/react/test/deferred.ts` は `Promise.withResolvers` で表せる。Node 24 では実行できるが、実際のテスト用 tsconfig は `ES2022` を継承し、コンパイラーで現に型エラーになる。サポートする最小 Node の仕様とテスト側の型定義が揃った時点で再検討する。 [ECMAScript の Promise.withResolvers](https://262.ecma-international.org/15.0/index.html#sec-promise.withresolvers)
- **テストランナーと入力操作**　xUnit v3 の VSTest 利用、採用中の Mapperly・TypeSugar と Temporal polyfill は既存の配布・検証条件を持つ。キーボードやフォーカスを扱う F03・F04 には実際の入力に近いテストが有効で、React 側で `user-event` を採用する場合は新規依存として扱う。 [Testing Library の user-event](https://testing-library.com/docs/user-event/intro/)
- **MVP とタブの識別**　D019 の初回取得と記録操作の直列化、失敗時の通常のページ再読み込みを前提とする。プロジェクトは同名を許し、現状のタブは末尾追加だけで順序が安定している。タブ名を React の `key` に使うと重複する。並べ替えや削除、永続的なプロジェクト識別子が仕様になった時点でキーの選択を再検討する。
