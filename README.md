# Kizamu

Kizamuは、作業の開始から終了までの時間をブラウザーで記録するアプリです。作業名や分類の入力を挟まずに記録を始められます。

## できること

1. 画面で「記録を開始」を押します。
2. 作業が終わったら「記録を終了」を押します。
3. 一覧で開始・終了時刻と作業時間を確認します。記録中は経過時間を表示します。

記録は業務APIのメモリに置きます。同じAPIが動いている間は画面を再読み込みしても一覧を取得でき、記録中の作業を終了できます。APIを再起動すると記録は消えます。

Blazorではプロジェクト名を入力してタブを表示できます。追加したタブは無効で、プロジェクトごとの記録操作は今後の開発項目です。現在はログイン機能と利用者別の記録管理がありません。

## 手元で試す

Blazorの画面とASP.NET CoreのAPIを組み合わせて起動します。Windowsで確認用スクリプトを使う場合は、PowerShell 7と.NET 10 SDKを用意し、リポジトリのルートで実行します。

```powershell
./scripts/Check-Blazor.ps1
```

ブラウザーで <http://localhost:5214> を開きます。起動できないときは、ポート5213と5214が空いているか確認してください。確認が終わったらスクリプトを実行した画面でEnterを押すと停止します。

## 開発環境で起動する

### Blazor版を手動で起動する

リポジトリのルートで次を実行します。画面を配信するサーバーが `/api/` への通信をAPIへ中継します。

```powershell
dotnet restore Kizamu.Blazor.slnx
dotnet run --project src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api --launch-profile http

# 別のPowerShellで実行
dotnet run --project src/frontends/blazor/Kizamu.Frontend.Blazor.Server --launch-profile http
```

[画面](http://localhost:5214)を開きます。APIを直接確認する場合は、[稼働確認のURL](http://localhost:5213/api/health)を使えます。

画面を編集しながら確認する場合は、Blazor側の起動コマンドを `dotnet watch --project src/frontends/blazor/Kizamu.Frontend.Blazor.Server --launch-profile http` に変えると、対応する変更を保存時に反映できます。

Visual Studioでは `Kizamu.Blazor.slnx` を開き、`Blazor + ASP.NET Core` の共有起動プロファイルを選べます。VS Codeでは [Kizamu.code-workspace](Kizamu.code-workspace) を開くと全体を参照できます。

### Reactの画面やNodeのAPIを使う

ReactまたはNodeを使う場合は、Node.jsとnpmを用意し、リポジトリのルートで `npm ci` を実行します。

| 使うもの | 起動方法 |
| --- | --- |
| Reactの画面 | APIを起動し、別のPowerShellで `npm run dev` を実行して <http://localhost:5173> を開く |
| NodeのAPI | `npm run dev --workspace=kizamu-backend-node` を実行する |

ASP.NET CoreとNodeはどちらも既定でポート5213を使います。いずれか一方を起動し、BlazorまたはReactの画面から接続してください。

## リポジトリ構成

| 場所 | 内容 |
| --- | --- |
| [src/frontends/](src/frontends/) | ブラウザーに表示する画面と、画面の配信・API中継 |
| [src/backends/](src/backends/) | 作業記録を開始・終了・取得するAPI |
| [src/domains/](src/domains/) | 作業記録の状態と作業時間の計算。ASP.NET CoreとBlazorは.NET版を、NodeとReactはTypeScript版を共用 |
| [tests/](tests/) | 各画面、API、作業記録モデルのテスト |
| [docs/](docs/) | [製品の考え方](docs/product/concept.md)、[製品の決定事項](docs/product/decisions.md)、[技術の決定事項](docs/technical/decisions.md) |

.NETの実装は `Kizamu.<所属>.<技術>.<役割>` の名前で揃えています。たとえば、ASP.NET Coreの記録APIは `Kizamu.Backend.AspNetCore.Api`、Blazorの画面は `Kizamu.Frontend.Blazor.Client`、画面を配信する側は `Kizamu.Frontend.Blazor.Server` です。TypeScriptのパッケージは実装ごとに分け、依存関係のインストールはルートのnpm workspacesで行います。

画面と記録APIをつなぐ仕組みは[技術の決定事項](docs/technical/decisions.md)にまとめています。

## ビルドと検証

BlazorとASP.NET Coreを確認する場合は、ルートで次を実行します。

```powershell
dotnet restore Kizamu.Blazor.slnx
dotnet build Kizamu.Blazor.slnx --no-restore
dotnet test Kizamu.Blazor.slnx --no-build --no-restore
```

`Kizamu.AspNetCore.slnx` ではAPIと作業記録モデルを、`Kizamu.slnx` では全実装を扱えます。React・Node・共有TypeScriptコードも確認する場合は、ルートで次を実行します。

```powershell
npm ci
npm run lint
npm test
npm run build
```

.NETのカバレッジを出力する例です。

```powershell
dotnet test --project tests/domains/dotnet/Kizamu.Domain.Tests --collect "XPlat Code Coverage" --results-directory TestResults
```

## 実装とリリースの方針

最初の製品版はBlazorの画面とASP.NET CoreのAPIを中心に開発しています。画面とAPIは個別にビルド・配備できます。

### .NETの配布用ファイルを作る

ASP.NET CoreのAPIとBlazorの画面配信サーバーを、それぞれ別のフォルダーに出力します。

```powershell
dotnet publish src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api -c Release -o .artifacts/api-publish
dotnet publish src/frontends/blazor/Kizamu.Frontend.Blazor.Server -c Release -o .artifacts/blazor-server-publish
```

Blazor側の出力にはブラウザー用のファイルも含まれます。実行する環境にはASP.NET Core Runtime 10が必要です。APIは `Kizamu.Backend.AspNetCore.Api.dll`、画面配信は `Kizamu.Frontend.Blazor.Server.dll` を、それぞれの出力先で `dotnet` に渡して起動します。

## 今後の開発

プロジェクトと記録の関連付け、記録の修正、永続保存、集計、Clockify連携は今後の項目です。

## ライセンス

Kizamuは [MIT License](LICENSE) で公開しています。依存ライブラリには、それぞれのライセンスが適用されます。
