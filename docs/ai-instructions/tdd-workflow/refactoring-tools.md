# Refactor の機械変換

Codex・Claude Code 共通。必要な操作の節だけ参照する。別バージョンや異なる構成では、同じ成功例と失敗例を隔離環境で確認するまで通常編集を使う。

## 適用前後

- 信頼できるプロジェクトで、実パス・ブランチ・HEAD・ステージ済み／未ステージ／未追跡の変更を確認する。対象ファイルの編集前の内容と新規・移動先の有無を確かめる。既存差分が重なる場合はその状態を含む隔離コピーで試し、確認した差分だけを元の担当ツリーに適用する。
- 実パスはその場で解決する。参照先・リンク・生成物を含め、ツリー外や担当外に及ぶ操作、読み込み漏れや書き込み競合がある操作は避ける。別ツリーとセッションを共有しない。プレビューと適用の間に入力が変わったら再評価する。
- 適用後は未追跡を含め、呼び出し元・同名の別シンボル・コメント・整形・既存差分を照合する。文字列参照、リフレクション、外部連携、公開名への影響は別途調べる。生の応答や端末のパスを転載しない。
- 複数ファイルの一括復旧は保証されない。失敗・中断時は編集前と比較し、今回の変更だけを戻す。区別できない部分は上書きせず報告する。古いセッションの結果を再利用しない。

## C# — RoslynMcp.Cli 0.22.1

PowerShell 7 の例。テストまで含むソリューションを選び、読めたプロジェクトと参照範囲を確認する。検証構成は SDK 11、.NET 10/11 の SDK 形式、2プロジェクトの `.slnx`（.NET 10 では `.sln` も確認）。ライブラリの `.csproj` 単体ではテスト側の参照が漏れた。ツールの Roslyn は 5.0.0。SDK の自動選択や新しい構文の認識に注意する。

```powershell
$tool = Join-Path $HOME '.local/share/refactor-tools/roslyn-0.22.1/roslyn-cli.exe'
$edit = @((Resolve-Path ./Lab.slnx).Path, 'rename-symbol', '--source-file', (Resolve-Path ./Lib/Maths.cs).Path,
  '--symbol-name', 'Calc', '--new-name', 'Calculator', '--line', 8, '--column', 14, '--rename-file', 'false')
& $tool @edit --preview
```

- 位置は1始まり。プレビューがファイル一覧と概要だけの場合もある。対象を照合した後だけ同じ引数から `--preview` を外す。終了コードと JSON の `success` の両方を確認する。
- 優先するのはクラス・メソッド・ローカル変数の半角英数字名への改名。全件置換を避ける。単純な式の `inline-method`、単一メンバーの `extract-interface`・`extract-base-class`、新規ファイルへの `move-type-to-file`、フォルダーを動かさない `rename-namespace` は、評価回数・アクセス範囲・配置・整形を確認できる場合だけ使う。引数は対象操作の `--help` だけで確認する。
- 日本語の新名、専用Arrangeを含むメソッド抽出、シグネチャ変更は通常編集を使う。日本語を含む抽出名は拒否され、英語名でも複数のローカル変数を呼び出し元に返さずコンパイルに失敗した。命名規約をツールに合わせて変えない。引数の並べ替えはCLIで配列を渡せず、既定値付き引数の追加は呼び出し元にも値を挿入した。

## TypeScript

### 物理メモリ16GBのPC

常駐MCPを使わず、導入済みの専用CLIを対象作業ツリーのルートから必要時に起動する。未導入時は通常編集する。

```powershell
$tool = Join-Path $HOME '.local/share/refactor-tools/ts-1.1.1/ts-refactor.cjs'
$edit = @('rename', '--project', './app/tsconfig.json', '--project', './tests/tsconfig.json',
  '--file', './app/src/math.ts', '--line', '1', '--offset', '17', '--newName', 'twice')
$preview = (& node $tool @edit | ConvertFrom-Json)
if ($LASTEXITCODE -ne 0) { throw 'Preview failed' }
$preview.changes
```

変更箇所と内容をすべて確認し、意図どおりの場合だけ同じシェルで次を実行する。

```powershell
& node $tool @edit --apply $preview.token
if ($LASTEXITCODE -ne 0) { throw 'Apply failed' }
```

- 1回に1操作。`--project` は繰り返し指定でき、製品と関連テストの両方を必ず指定する。project references も辿る。
- 既定のプレビューは `{ token, changes: [{file,line,offset,before,after}] }` を返す。終了コードと差分を確認し、同じ引数に `--apply` とトークンを加えると再検証して適用する。
- 位置は1始まり。`extractFunction`・`extractConstant`・`extractType` は `--file`・`--project` と `--startLine`・`--startOffset`・`--endLine`・`--endOffset` を指定する。終端は含まない。
- 改名に短縮プロパティが含まれる場合は拒否される。公開キーと未検証の機械変換は通常編集する。抽出後は仮名を直し、スコープと書式を確認する。

### それ以外のPC — ts-mcp-server 1.1.1

Node.js 24、TypeScript 6.0.3 で確認。MCP `ts-refactor` の `file` には対象ツリーで解決した実パスを渡す。対象の tsconfig と全参照先を確認する。最初に `preview: true` で編集位置・内容を確認し、同じ入力で `preview: false` を指定して適用する。

- `rename` は関数・変数・型の宣言位置を `line`・`offset`（1始まり）、新名を `newName` で指定する。改名プレビューは位置情報を返す。各位置の元コードを新名と照合し、短縮プロパティや外部キーが含まれれば改名全体を通常編集にする。`{value}` が `{count}` に変わると公開キーまで変わる。
- `extractFunction`・`extractConstant`・`extractType` は `startLine`・`startOffset` から `endLine`・`endOffset` の直前まで。生成した仮名を選定済みの名前に直し、スコープと書式を確認する。
- 変数のインライン化、宣言・ファイルの移動は通常編集にする。複数参照で初期化が繰り返された例と、移動失敗後に import だけ変わった例がある。
