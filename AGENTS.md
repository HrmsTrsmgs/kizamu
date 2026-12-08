# Kizamu 作業指示

## 今回の共通版

個人共通AGENTS 2026-12-06.1 と tdd-workflow 2026-12-06.2 を、それぞれ版が一致する場合に使う。未導入・版違い・版不明の場合は [共通指示](docs/ai-instructions/common-2026-12-06.1.md) または [TDD進行手順](docs/ai-instructions/tdd-2026-12-06.2/run.md) を使う。この節の版と参照先を、以下の旧い共通版・共通カバレッジ・工程指示より優先する。固有の制約は引き続き適用する。出典は codex-workflows のコミット cdb264819471f598b99677ee82bc6d3879ec6d61。

## 読むべき指示

* 文書だけの変更は [共通の文書変更ルール](docs/ai-instructions/common.md#gitと作業ツリー) に従う。
* 主担当は、作業の登録・進捗・完了とPRとの関連を [GitHub Projectsによる作業管理](docs/ai-instructions/common.md#github-projectsによる作業管理) に従って扱う。
* 方針の検討が必要な場合や、未確認の前提が大きな手戻りにつながる場合は [方針の検討と前提の確認](docs/ai-instructions/common.md#方針の検討と前提の確認) に従う。
* クラス・型・モジュールと公開APIの設計・検証では [設計と依存関係](docs/ai-instructions/common.md#設計と依存関係)、全体の精査では [調査と検証](docs/ai-instructions/common.md#調査と検証) に従う。Greenで既存コードを再利用する場合は [適用先での確認](docs/ai-instructions/tdd-context/green.md#既存コードを再利用するときの確認) に従う。
* Refactor担当は、型・モジュールの設計と対応テストも [Refactorの手順](docs/ai-instructions/tdd-context/refactor.md) に従って確認し、作業単位ごとに [変更箇所のルール確認と規約化の検討](docs/ai-instructions/tdd-context/refactor.md#変更箇所のルール確認) を完了前に行う。対応版を確認できない場合は、同梱のRefactor手順を使う。
* コード変更の作業単位ごとに、その変更コードすべてについて [全カバレッジの検討](docs/ai-instructions/common.md#変更コードのカバレッジ) を行う。工程担当は [工程共通規則](docs/ai-instructions/tdd-context/common.md) と照合する。
* TypeScriptの型・分岐・テストの書き方は技術別指示に従う。 [コードとテスト](docs/ai-instructions/typescript-react.md#コードとテスト) · [Reactのテスト境界](docs/ai-instructions/typescript-react.md#reactのテスト境界)
* テストの追加・整理・レビューでは、Kizamuの責務分担と記述方針を確認する。共通規則は選んだ版の「テストの設計と準備」に従う。 [テストの責務](docs/ai-instructions/kizamu.md#domain画面テストの責務) · [テストの記述方針](docs/technical/testing-style.md) · [テストの設計と準備](docs/ai-instructions/common.md#テストの設計と準備)
* 処理・画面部品・状態を共用するときは、既存の責務と契約を照合する。 [共通化の判断](docs/ai-instructions/common.md#共通化の判断) · [画面部品と状態の共用](docs/ai-instructions/kizamu.md#画面部品と状態の共用)
* 進行役は、委任の可否・統括による代行を選んだ共通版のモデル方針で確認する。Codexの担当モデル・推論レベルと受け渡しでは、[Kizamuのモデル割り当てと引き継ぎ](docs/ai-instructions/tdd.md#モデル割り当てと引き継ぎ) の該当箇所を優先する。
* Codexで委任した担当の結果を待つときは、[サブエージェントの待機](docs/ai-instructions/tdd.md#サブエージェントの待機) に従う。
* 共通方針は [共通版の選び方](#今回の共通版) に従う。
* 新しいCodexチャットで作業ツリーを使う場合は、[作業ツリー付きチャットの共通指示](docs/ai-instructions/common.md#gitと作業ツリー) を確認する。
* 振る舞い追加・仕様変更・不具合修正、および挙動を維持するリファクタリングは [TDDの入口](docs/ai-instructions/tdd.md) から始める。運用文書の編集や性能調査・計測だけでは製品TDDを起動しない。
* C#/.NETは共通Skill `csharp-conventions` と [プロジェクトの補足](docs/ai-instructions/csharp.md#プロジェクトの補足) を使う。未導入時だけ同文書の参照版を読む。
* TypeScript/Reactは共通Skill `typescript-react-conventions` と [プロジェクトの補足](docs/ai-instructions/typescript-react.md#プロジェクトの補足) を使う。未導入時だけ同文書の参照版を読む。
* 固有の仕様・制約は [Kizamuの指示](docs/ai-instructions/kizamu.md) を確認する。工程担当は担当範囲の節だけを読む。

## 共通版の選び方

共通AGENTSとTDDの対応版は `2026-11-30.1`。正本 `codex-workflows` の出典コミットは `dd8a50fcb774a905ea6d20caacb59a824fd992a9`。

個人共通AGENTSと `tdd-workflow` は、それぞれ入口に記載された版が一致する場合に使う。未導入・版違い・版不明の場合は、その用途を [同梱の共通指示](docs/ai-instructions/common.md) または [同梱のTDD手順](docs/ai-instructions/tdd-2026-12-06.2/run.md) で完結させる。私用の共通リポジトリへのアクセスは不要。

進行役は選んだ側の進行手順とモデル方針を使い、担当には同じ側の工程共通と担当工程だけを渡す。再開時に担当の入口を再実行しない。モデルの指定、技術・製品の補足、IDE、作業管理先はこのプロジェクトの指示に従う。

## 仕様・判断と記録先

主担当は開始・再開時に対象のチャットとGitHub Projectを確認し、[記録の索引](ai-notes/README.md) から必要な仕様・判断・引継ぎをたどって、現在のGit状態と照合する。記録の更新・重複整理は共通AGENTSの「仕様・判断と再開記録」に従う。

| 内容 | 記録先 |
| --- | --- |
| 確定仕様・利用例 | 利用者の操作や機能の全体像は [製品コンセプト](docs/product/concept.md) や既存の機能文書からたどれるようにする。個別の振る舞いは対応するコード・テストを参照する |
| 今後の実装予定・製品の決定事項 | GitHub Projectの対応するIssueまたは下書き項目に記録する。先の項目は目的と範囲を示し、着手が近づいたら同じ項目に合意した要件と完了条件を加える |
| 技術の判断理由・不採用案 | [技術の決定事項](docs/technical/decisions.md) |
| 製品の議事録・メモ・試行結果 | 後で参照する具体例・疑問・試行結果・細かい判断の経緯を `docs/product/notes/` に置く。AIは話題に応じて既存メモへの追記か新規作成かを判断する。議事録やメモは検討の記録として扱い、メモの記載だけで現在の仕様や実装予定を判定しない |
| 未確定仕様・候補 | [ai-notes/development-candidates.md](ai-notes/development-candidates.md)、具体化済みの保留仕様はSkipテスト |
| 通常の進捗・検証結果・次の着手点 | 対象のチャット。作業項目の状態はGitHub Project |
| 再開に必要な情報 | GitHub Projectの対応する項目。ローカルの差分やログが必要な場合は共通指示の引継ぎ方法に従う |

工程担当へは必要な確定契約だけを渡す。

## 指示の更新

他の開発にも共有できる規則は `codex-workflows` の共通AGENTS・技術別Skill・工程別指示を正本とし、未導入環境向け参照版も同期する。製品の仕様、採用パッケージ、検証対象、記録先はこのプロジェクトに残す。一時的な操作ログや未合意の案を共通規則へ昇格させず、他プロジェクト固有のデータ・公開手順・実装を機械的に転用しない。
