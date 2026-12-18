# Kizamu 作業指示

導入済みの共通指示 `2026-12-19.4` とTDD手順 `2026-12-19.2`（`codex-workflows` の `b0b230f98b56f206126951a94d7c29e0eded407c`）を用途ごとに優先する。固有の手順・待機設定は維持する。Codexでは定型の一般作業はLuna中、原因調査・文書や設定の変更はTerra中を既定とし、役割別の明示指定を優先する。担当の起動・交代時にモデルと推論レベルを明記し、実設定を照合する。不一致なら再利用と依存する後続作業を止め、差分・承認を保って正しい設定で引き継ぐ。TDD進行役は環境別の担当表で工程担当を選ぶ。会話担当は対話・判断・承認を担う。


## 共通規約の更新（2026-12-19.4）

個人共通AGENTSと `tdd-workflow` は別々に版を確認する。導入済みの共通指示が `2026-12-19.4`、またはTDD手順が `2026-12-19.2`（`codex-workflows` の `b0b230f98b56f206126951a94d7c29e0eded407c`）なら、以下の旧版指定に優先して版が一致した方の導入版を使う。それ以外は従来どおり下記の選択手順に従う。

新版のTDDでは、会話担当とTDD進行役を分ける。Codexの担当は旧割り当て表に優先して新版のモデル方針で決める。ユーザーの明示指定、Claude Codeの固有の担当表、複数実装の進め方、レビューと承認の条件は維持する。

Issueの発生元分類と未分類を含む検索には、共通指示 `2026-12-16.1`（`codex-workflows` の `c0468083fb1aa416a41f91fe6d98e0233b987372`）の該当規則を適用する。導入版にこの規則がなければ[同梱版](docs/ai-instructions/common.ja.md)を参照する。

## 今回の共通版

[共通版の選び方](#共通版の選び方) に従う。

## 読むべき指示

* 文書だけの変更は [共通の文書変更ルール](docs/ai-instructions/common.ja.md#gitと作業ツリー) に従う。
* 主担当は、作業の登録・進捗・完了とPRとの関連を [GitHub Projectsによる作業管理](docs/ai-instructions/common.ja.md#github-projectsによる作業管理) に従って扱う。
* 方針の検討が必要な場合や、未確認の前提が大きな手戻りにつながる場合は [方針の検討と前提の確認](docs/ai-instructions/common.ja.md#方針の検討と前提の確認) に従う。
* クラス・型・モジュールと公開APIの設計・検証では [設計と依存関係](docs/ai-instructions/common.ja.md#設計と依存関係)、全体の精査では [調査と検証](docs/ai-instructions/common.ja.md#調査と検証) に従う。Greenで既存コードを再利用する場合は [適用先での確認](docs/ai-instructions/tdd-context/green.ja.md#既存コードを再利用するときの確認) に従う。
* Refactor担当は、型・モジュールの設計と対応テストも [Refactorの手順](docs/ai-instructions/tdd-context/refactor.ja.md) に従って確認し、作業単位ごとに [変更箇所のルール確認と規約化の検討](docs/ai-instructions/tdd-context/refactor.ja.md#変更箇所のルール確認) を完了前に行う。対応版を確認できない場合は、同梱のRefactor手順を使う。
* コード変更の作業単位ごとに、その変更コードすべてについて [全カバレッジの検討](docs/ai-instructions/common.ja.md#変更コードのカバレッジ) を行う。工程担当は [工程共通規則](docs/ai-instructions/tdd-context/common.ja.md) と照合する。
* TypeScriptの型・分岐・テストの書き方は技術別指示に従う。 [コードとテスト](docs/ai-instructions/typescript-react.ja.md#コードとテスト) · [Reactのテスト境界](docs/ai-instructions/typescript-react.ja.md#reactのテスト境界)
* テストの追加・整理・レビューでは、Kizamuの責務分担と記述方針を確認する。共通規則は選んだ版の「テストの設計と準備」に従う。 [テストの責務](docs/ai-instructions/kizamu.ja.md#domain画面テストの責務) · [テストの記述方針](docs/testing-style.ja.md) · [テストの設計と準備](docs/ai-instructions/common.ja.md#テストの設計と準備)
* 処理・画面部品・状態を共用するときは、既存の責務と契約を照合する。 [共通化の判断](docs/ai-instructions/common.ja.md#共通化の判断) · [画面部品と状態の共用](docs/ai-instructions/kizamu.ja.md#画面部品と状態の共用)
* 進行役は、委任の可否・TDD進行役による代行を選んだ共通版のモデル方針で確認する。Codexの担当モデル・推論レベルと受け渡しでは、[Kizamuのモデル割り当てと引き継ぎ](docs/ai-instructions/tdd.ja.md#モデル割り当てと引き継ぎ) の該当箇所を優先する。
* 共通方針は [共通版の選び方](#今回の共通版) に従う。
* 新しいCodexチャットで作業ツリーを使う場合は、[作業ツリー付きチャットの共通指示](docs/ai-instructions/common.ja.md#gitと作業ツリー) を確認する。
* 振る舞い追加・仕様変更・不具合修正、および挙動を維持するリファクタリングは [TDDの入口](docs/ai-instructions/tdd.ja.md) から始める。運用文書の編集や性能調査・計測だけでは製品TDDを起動しない。
* C#/.NETは共通Skill `csharp-conventions` と [プロジェクトの補足](docs/ai-instructions/csharp.ja.md#プロジェクトの補足) を使う。未導入時だけ同文書の参照版を読む。
* TypeScript/Reactは共通Skill `typescript-react-conventions` と [プロジェクトの補足](docs/ai-instructions/typescript-react.ja.md#プロジェクトの補足) を使う。未導入時だけ同文書の参照版を読む。
* 固有の仕様・制約は [Kizamuの指示](docs/ai-instructions/kizamu.ja.md) を確認する。工程担当は担当範囲の節だけを読む。

## 共通版の選び方

共通AGENTSは `2026-12-04.4`、TDDは `2026-12-16.3` と個別に照合する。導入済み版が一致すればその版を使い、未導入・版違い・版不明なら、その用途は[同梱の共通指示](docs/ai-instructions/common.ja.md)または[同梱のTDD進行手順](docs/ai-instructions/tdd-context/run.ja.md)で完結させる。私用リポジトリへのアクセスは不要。TDDの出典は `codex-workflows` のコミット `5888d239df2b9ceaf36bd1bc8a2906e116f4baca`。

根拠をたどるため、直前の配布元を記す。共通AGENTS `2026-12-04.3`・TDD `2026-12-04.1` は `codex-workflows` の `fa5afdf059d2ac74f0d17b7295334ab9f32dd745`。今回の日英版は、その後の共通側の未コミット改訂を反映して作成した。ファイル名固定の規則は `2026-12-03.4`（`ebfa4f1ce4a90e863210f459b7fd599325672eb4`）、テスト設計・準備は `2026-12-03.3`（`43b33d6d32ef1a2f02487a0cbd8176b891809608`）で同期した。同梱版の[指示の解釈](docs/ai-instructions/common.ja.md#指示の解釈)のファイル名規則と[テストの設計と準備](docs/ai-instructions/common.ja.md#テストの設計と準備)は、導入済み共通AGENTSを使う場合にも優先する。

進行役は選んだ側の進行手順・モデル方針を使い、担当には同じ側の工程共通と担当工程だけを渡す。再開時に担当の入口を再実行しない。モデル指定、技術・製品の補足、IDE、作業管理先はプロジェクト指示を優先する。

## 仕様・判断と記録先

主担当は開始・再開時に対象のチャットとGitHub Projectを確認し、[記録の索引](ai-notes/README.md) から必要な仕様・判断・引継ぎをたどって、現在のGit状態と照合する。記録の更新・重複整理は共通AGENTSの「仕様・判断と再開記録」に従う。

| 内容 | 記録先 |
| --- | --- |
| 確定仕様・利用例 | 既存の機能文書・テストの該当箇所 |
| 判断理由・不採用案 | [docs/decisions.md](docs/decisions.md) |
| 未確定仕様・候補 | [ai-notes/development-candidates.md](ai-notes/development-candidates.md)、具体化済みの保留仕様はSkipテスト |
| 通常の進捗・検証結果・次の着手点 | 対象のチャット。作業項目の状態はGitHub Project |
| チャット・Project・Git履歴から追えない再開情報 | 既存の実装計画・調査記録の該当箇所 |

工程担当へは必要な確定契約だけを渡す。

## 指示の更新

AI向け指示と規約は同じ場所の `*.ja.md` を日本語正本、従来の名前を通常の作業で読む英語版とする。方針変更は日本語で決め、対応する英訳と参照を同じ差分で照合する。翻訳だけの修正では正本の意味を維持する。

他の開発にも共有できる規則は `codex-workflows` の共通AGENTS・技術別Skill・工程別指示を正本とし、未導入環境向け参照版も同期する。製品の仕様、採用パッケージ、検証対象、記録先はこのプロジェクトに残す。一時的な操作ログや未合意の案を共通規則へ昇格させず、他プロジェクト固有のデータ・公開手順・実装を機械的に転用しない。
