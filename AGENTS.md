# Kizamu 作業指示

このファイルは、CodexなどのAI開発エージェントがこのリポジトリで作業するときの入口である。
共通規則は個人共通のAGENTSとSkill、固有規則と未導入環境向けの参照版は `docs/ai-instructions/` に置く。

## 読むべき指示

* 主担当は、作業の登録・進捗・完了とPRとの関連を [GitHub Projectsによる作業管理](docs/ai-instructions/common.md#github-projectsによる作業管理) に従って扱う。
* 方針の検討が必要な場合や、未確認の前提が大きな手戻りにつながる場合は [方針の検討と前提の確認](docs/ai-instructions/common.md#方針の検討と前提の確認) に従う。
* 公開APIの設計・検証では [APIの契約](docs/ai-instructions/common.md#設計抽象化依存関係)、Greenで既存コードを再利用する場合は [適用先での確認](docs/ai-instructions/tdd-context/green.md#既存コードを再利用するときの確認) に従う。
* Refactor担当は、完了前に [変更箇所のルール確認](docs/ai-instructions/tdd-context/refactor.md#変更箇所のルール確認) を行う。
* TypeScriptの型・分岐・テストの書き方は [型と分岐](docs/ai-instructions/typescript-react.md#typescriptとreact)・[テスト](docs/ai-instructions/typescript-react.md#テスト) を参照する。
* 進行役は、委任の可否・統括による代行とRGRのモデル・推論レベルを [モデル方針](docs/ai-instructions/tdd-context/models.md) で確認する。導入済み共通Skillに旧割り当てや代行禁止が残る場合も、この方針を優先する。
* 常に適用する共通指示: ユーザー共通のAGENTS。未導入の場合は `docs/ai-instructions/common.md` の参照版を読む。
* 新しい主チャットでの振る舞い追加、仕様変更、不具合修正: 共通Skill `tdd-workflow`。未導入の場合は `docs/ai-instructions/tdd.md` を入口とする。
* 振る舞いを維持するリファクタリングの進行役: 共通Skill内の `references/run.md`。未導入の場合は `docs/ai-instructions/tdd-context/run.md`。性能調査・計測だけの依頼をTDDへ振り分けない。
* C#/.NETの作業: 共通Skill `csharp-conventions`。採用パッケージ・具体的なビルド対象は `docs/ai-instructions/csharp.md` の該当節も確認する。共通Skill未導入時は同文書を技術規約の参照版として使う。
* TypeScript/Reactの作業: 共通Skill `typescript-react-conventions`。Kizamu固有の表示言語・採用ツール・起動統合は `docs/ai-instructions/typescript-react.md` も確認する。未導入時は同文書を参照版として使う。
* Kizamu固有の指示: `docs/ai-instructions/kizamu.md`。主担当は確認し、工程担当は自分の担当範囲に必要な節だけ参照する。

共通ルールの正本は個人管理の `codex-workflows`。利用可能なSkillの一覧で名前と実際の場所を確認する。共通Skillとリポジトリ内の参照版は同じ用途へ重ねて読み込まず、固有の制約・検証対象・記録先だけを補足する。私用リポジトリへのアクセスや共通Skillの導入を、OSSへの参加条件にしない。

進行役は選んだ入口の進行手順だけを読む。起動済みの工程担当は入口を再実行せず、同じ側の工程共通文書と担当工程文書だけを読む。必要な技術・固有規則は担当範囲で参照し、他工程や候補一覧を読み込まない。運用文書の整備だけでは工程担当を起動しない。

## 仕様・判断の引き継ぎ

主担当は開始・再開時に[記録の索引](ai-notes/README.md)から[現在の次作業](ai-notes/mvp-implementation-plan.md#現在の次作業)、対象に関係する判断・未確定候補・仕様・テストを読み、現在のGit状態と照合する。食い違いは報告し、古い予定を新しい依頼より優先しない。工程担当への情報制限は上記TDD入口に従う。

記録の状態の区別・根拠・理由・不採用案の残し方、再開情報の内容と置き換え更新は、個人共通AGENTSの「仕様・判断と再開記録」に従う。未導入時は[判断記録の運用説明](docs/decisions.md#軽量な運用)と下記の記録先を使う。

## 指示の更新

他の開発にも共有する規則は `codex-workflows` の共通AGENTS・該当Skillを正本とし、未導入環境向けの参照版も同期する。技術別の採用パッケージ・検証対象はこのリポジトリの技術別指示、Kizamu固有の制約は `kizamu.md` に置く。仕様・配置・判断の本文は索引が示す正本を更新し、指示へ複製しない。一時的な操作ログや未合意の案を共通規則へ昇格させない。

SpreadsheetAsDataとDocumentAsDataの指示を取り込む際も、Kizamu固有の決定を上書きしない。ライブラリ公開、Ruby版同期、Excel・DOCXテストデータ等の他プロジェクト固有運用は転用しない。

## 優先順位

* ユーザーの明示指示を最優先する。
* ユーザーの最新指示が過去の指示と矛盾する場合は、最新指示を優先する。
* 共通指示とプロジェクト固有指示が矛盾する場合は、プロジェクト固有指示を優先する。
* 技術別指示とTDD指示が矛盾する場合は、ユーザーの現在の目的に近いほうを優先し、判断理由を報告する。

## 記録の整理と維持

* AIの調査・計画・引継ぎは `ai-notes/`、人間向けの利用・開発文書と判断理由は `docs/`、作業指示は `docs/ai-instructions/` に置く。本文の正本と記録先の一覧は[索引](ai-notes/README.md#現在の記録先)を参照する。
* 同じ内容は正本だけを更新し、他は目的が分かる短い概要と参照にする。具体例はテスト、途中経過はGit履歴へ任せ、判断理由・不採用理由・未解決事項・根拠を失わない。内容の状態を分け、未合意の案を整理の都合で確定事項へ変えない。
* 現在の停止位置と次の着手点は、実装計画の「現在の次作業」を置き換え更新する。新規ファイルは既存先に収まらない独立した用途がある場合だけ追加する。移動・統合では索引と参照元も直し、作業を区切る前に重複・矛盾・古い次作業・参照切れを確認する。意味のある変化がなければ更新しない。
