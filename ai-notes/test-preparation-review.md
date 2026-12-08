# テスト準備の可読性の精査

## 目的と状態

2026-11-10の開発者指示に基づき、テストの準備の詳細が、確認する操作と期待結果を埋もれさせていないかを全件確認した。方針の正本は [テストの準備と補助メソッド](../docs/technical/testing-style.md#テストの準備と補助メソッド)。抽出候補は提案であり、個々のテストの修正や既存のSkip解除を了承済みとは扱わない。

今回行ったのは方針の明文化とコードの精査であり、テストコード・製品コードは変更していない。テストの実行結果や製品全体の正しさを確認した記録ではない。

## 対象版と確認範囲

2026-11-10 10:59 JSTに保存したファイル内容を対象とした。この作業ツリーだけではNode・Blazor等の新しい構成が含まれないため、他の作業版も読み取りだけで確認した。

| 略号 | 対象版 |
| --- | --- |
| M | この作業ツリー。HEAD `66325ca3922093a6ff8331c5328c55b6471d5d70` |
| R | `codex/fix-end-time-record-id` の `d67ec9fc746f6961565a44f3e991955e9ead6093` と、その作業版のテスト差分 |
| P | `codex/project-tabs` の `545d000711e35e3eceeb8ff5a8a08f7ad4a31dab` と、その作業版のテスト差分 |

本文中の行番号は上記の対象版のもの。同じファイルでも版によって内容が異なるため、適用時には実際の基準版と既存テストを照合する。個人設定、生成物、依存パッケージのソースは調査対象外。

## 先に扱うと効果が大きい候補

### A1：プロキシテストのサーバー設定

対象はR・Pの `tests/frontends/blazor/Kizamu.Frontend.Blazor.Server.Tests/Hosting/ApiProxyTests.cs:24`。一つのTheoryの本文に、接続先設定、DIの差し替え、FactoryとClientの生成が12行続く。ここは中継の結果を検証するための準備で、要求の送信と検証を読み始めるまでに基盤設定を読む必要がある。

記録用バックエンドと接続先を引数で受け、設定済みのFactoryを返す補助メソッドへ抽出する案がある。一か所だけの利用でも効果がある。HTTPメソッド・パス・要求本文・応答ステータスはTheoryの引数と本文に残し、要求の送信と中継結果の検証も本文に残す。Factory、Client、Request、Response、Backendの破棄範囲を維持する。

### A2：Node起動テストの出力監視と後始末

対象はR・Pの `tests/backends/node/serverStartup.test.ts:12`。起動URLを受け取るまでの標準出力・標準エラーの蓄積、イベント購読、タイムアウト、終了待機が本文の大部分を占める。一つのテストだけで使う処理だが、起動した入口にHTTPで接続する検証が埋もれている。

起動URLを待つ処理とプロセスの後始末を、ファイル内の意味のある補助関数へ分ける案がある。実行する入口、空きポートの指定、プロセス起動、受け取ったURLへの要求、期待する応答は本文で追える形にする。エラー時の出力情報、タイムアウト解除、killとcloseの待機を維持する。

### A3：NodeのHTTPテストの開始・終了済み記録の準備

対象はR・Pの `tests/backends/node/timeRecordEndpoints.test.ts:38`、`:62`、`:79`、`:94`。終了・一覧・アプリ間の分離を確認する前に、開始要求、開始の成功確認、JSONの取り出しを繰り返している。終了済み一覧のテストでは終了要求とその成功確認も準備に含まれる。

「開始済みの記録を用意する」「終了済みの記録を用意する」単位で抽出する案がある。アプリと時刻を呼び出し側から指定し、二件の記録の順序・識別子の関係は本文から分かるようにする。開始API自体のテストは、開始要求と期待結果を直接記述する。別アプリを生成する操作も、分離のテストの主題として本文に残す。

### A4：ASP.NETの一覧テストの終了済み記録の準備

対象はR・Pの `tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests/TimeRecordEndpointTests.cs:64`。開始済み記録を用意する処理は抽出されているが、一覧取得の前提となる終了要求・成功確認が本文に残っている。Mの `tests/Kizamu.Server.Tests/TimeRecordEndpointTests.cs:101` も同じ構造。

終了済み記録を用意する補助メソッドへまとめる案がある。開始時刻と終了時刻を引数へ残し、一覧取得とその応答検証が続けて読めるようにする。終了API自体のテストには終了要求と期待結果を残す。MとR・Pを別々に修正せず、実際に適用する基準版を決めてから扱う。

### A5：Blazorのキャンセルテストの入力済みポップアップ

対象はPの `tests/frontends/blazor/Kizamu.Frontend.Blazor.Client.Tests/AppTests.cs:53`。キャンセルを確認する前に、画面生成、追加ボタンの検索・クリック、ポップアップと入力欄の検索、入力欄の存在確認、名前入力が並ぶ。

入力済みの追加ポップアップを用意する補助メソッドへ抽出し、名前を引数にする案がある。キャンセル操作と、未登録・ポップアップ非表示の検証を本文に残す。登録操作自体を確認する同ファイル`:67`では、追加から登録までの主題の操作を隠さない。既存の `プロジェクトを登録する` は登録済み状態を作る準備として使われており、そこへキャンセルまで扱う汎用分岐は追加しない。

## 小さな単位で検討する候補

### B1：Applicationの保存済み状態の組み立て

対象はRの `TimeRecordEndOperationTests.cs:26`、`:38`、`:53`、`:69` と `TimeRecordReaderTests.cs:23`、Pの対応する `EndTimeRecordTests.cs:27`、`GetTimeRecordsTests.cs:23`。いずれも `tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application.Tests/TimeRecords/` 配下。

「渡された記録を保存した状態を用意する」補助メソッドで、Fakeの生成とAddの列をまとめる案がある。対象の記録、他の記録、開始・終了時刻は本文に残す。特にReaderの列挙前・列挙中の追加は検証対象なので、これらのテストのAddを一括して準備へ移さない。InfrastructureでAdd自体を確認するテストも同様。

### B2：Nodeの終了テストで開始済み状態を用意する手順

対象はRの `tests/backends/node/timeRecords.test.ts:36`、Pの同ファイル`:37`。一件目だけを終了する検証の前に、識別子生成、可変時計、二回の開始、時計の変更が並ぶ。

開始済み二件の準備を意味のある関数で表す案がある。順序、終了対象、返す時刻は呼び出し側から分かるようにする。開始と一覧を確認する先頭テストでは、生成源と開始操作が主題なので本文に残す。Rの再終了テストは既に `createState(records)` で前提を指定でき、同じ長い準備はない。

### B3：Reactの記録中フックの準備

対象はRの `tests/frontends/react/presentation/useTimeRecorder.test.ts:83`、`:99`、Pの同ファイル`:43`、`:59`。終了・再開始を確認する前のStub構築、フック生成、最初の開始・終了を、記録中または終了済みの状態を用意する補助関数へまとめる案がある。監視するサービス関数や記録データを引数へ残す。

Rの遅延一覧テスト`:44`と再読み込みテスト`:66`も確認した。Stubの組み立てだけは抽出候補だが、一覧要求・開始・旧応答の解決・再読み込みの順序は本文に残す。フックへ渡すサービスのインスタンスを、補助関数化で再描画のたびに作り直さない。Rではこの領域がレビュー対応中なので、他の作業で同時編集しない。

### B4：Blazorの対象別・履歴付きの準備

対象はPの `tests/frontends/blazor/Kizamu.Frontend.Blazor.Presentation.Tests/TimeRecords/TimeRecorderViewModelTests.cs:82`。未指定とプロジェクトの両方で記録中の状態を作る手順は、終了する対象・残る記録を引数から読める単位で抽出できる。収集版ではSkip中なので、今の段階でその本体を整理する許可とは扱わない。

同ファイル`:151`、Rの対応箇所`:104`の、過去の履歴を読み込んで一件開始する準備も候補。ただし二～三行なので優先度は低い。対象を切り替えて戻るテストや、開始応答の前に対象を切り替えるテストでは、切替・開始・応答の順序が主題であり、その列は本文に残す。Rの遅延一覧テストも同じ理由で順序を隠さない。

## 準備の抽出だけでは解決しない長さ

### C1：Reactの画面テストに再開始の検証まで含まれる

対象はR・Pの `tests/frontends/react/timeRecords/TimeRecorder.test.tsx:54`。準備は四行程度だが、開始、終了、再開始と各段階の検証が一つの本文に並ぶ。開始・終了の代表的な接続確認は一連のテストとして読める。一方、`:80`以降の「再開始すると終了時刻が消える」は別の仕様として読めるため、開始・終了済みの画面を用意して確認する独立テストへ分ける案がある。

期待結果を補助メソッドへ隠して行数だけを減らす整理はしない。分ける場合も、現在のアサーションを移す対応関係を確認し、削除やViewModelテストへの単純な置き換えは行わない。

## 旧構成で確認した候補

Mの `src/Kizamu.Client/src/timeRecords/TimeRecorder.test.tsx` は、一覧用データ・通信Stubの構築、開始済み画面の準備、偽時計の設定と後始末が本文を長くしている。特に`:262`、`:281`、`:304`、`:327`、`:349`は終了・再開始の前提が長い。記録データ、開始済み画面、時計の準備を分ける候補がある。

ただしR・Pでは表示・状態・通信に既に分離され、補助関数も導入されている。Mだけに大きな整理を適用すると別作業と重複するため、旧版の指摘として残す。MのApplicationのStart・Endの共通初期化も新しい版では構成が変わっており、旧版だけの整理を先行しない。

## 代表例の変更案

A5のキャンセルテストを代表例にする案。次の補助メソッドは新規提案であり、既存APIや実装済みの変更ではない。

変更前の準備と操作：

```csharp
var tested = context.Render<Client.App>();
tested.FindAll("button").Single(it => it.TextContent == "追加").Click();
var popup = tested.Find("[role=dialog]");
var nameInput = popup.QuerySelector("input");
nameInput.Should().NotBeNull();
nameInput.Change("プロジェクトA");
popup.QuerySelectorAll("button").Single(it => it.TextContent == "キャンセル").Click();
```

変更後の本文案：

```csharp
var tested = context.Render<Client.App>();
var popup = 名前を入力した追加ポップアップを用意する(tested, "プロジェクトA");

popup.QuerySelectorAll("button").Single(it => it.TextContent == "キャンセル").Click();

tested.FindAll("[role=dialog]").Should().BeEmpty();
tested.FindAll("[role=tab]").Select(it => it.TextContent).Should().NotContain("プロジェクトA");
```

入力欄の存在確認は準備の成立確認として補助メソッドへ移し、キャンセル後の期待結果は本文に残す。名前入力までの具体的な検索と操作を補助メソッドへ移すだけで、評価順序・テスト名・Skipは変えない。プロジェクト機能の作業版との統合と、この代表例の読みやすさを確認してから適用範囲を決める。
