# 開発環境の手動セットアップ

Windowsのエクスプローラーで、リポジトリの `開発環境セットアップ/開発環境をセットアップ.cmd` をダブルクリックすると、標準の環境を準備できます。ここでは導入手順を自分で実行する場合の流れを説明します。

## 共通ツール

1. PowerShell 7、Visual Studio Code、Git for Windows、GitHub CLI（`gh`）、ripgrepを導入します。PowerShell 7で `pwsh --version`、`code --version`、`git --version`、`gh --version`、`rg --version` が実行できることを確認します。
2. VS Codeに日本語言語パック（`MS-CEINTL.vscode-language-pack-ja`）とMicrosoft PowerShell拡張（`ms-vscode.PowerShell`）を導入します。
3. GitHubでの操作が必要になったら、`gh auth login` でサインインします。

`winget` が見つからない場合は、App Installerを導入してからセットアップを開き直してください。[App Installerの導入手順](https://learn.microsoft.com/ja-jp/windows/msix/app-installer/install-update-app-installer)

## セットアップする内容を確認する

PowerShell 7でリポジトリのルートを開き、次のコマンドを実行します。

```powershell
& '.\開発環境セットアップ\開発環境をセットアップ.ps1' -Plan | ConvertTo-Json -Depth 4
```

`-Plan` では、パッケージ、VS Code拡張機能、確認工程を表示します。準備済みのPCで依存復元と検証を行うときは `-NoInstall -NoEditor` を付けます。

## C#の開発環境

.NET 11 SDKの11.0.100に対応する版と、VS CodeのC# Dev Kit（`ms-dotnettools.csdevkit`）を導入します。
```powershell
dotnet tool restore
dotnet restore Kizamu.Blazor.slnx
dotnet build Kizamu.Blazor.slnx --no-restore
dotnet test --solution Kizamu.Blazor.slnx --no-build --filter-not-trait Category=Integration
```

C#だけをセットアップする場合は `開発環境セットアップ/C# 開発環境のみセットアップ.ps1` を使います。

## TypeScriptの開発環境

Node.js 24.18.0と付属のnpmを用意します。手動の場合は[Node.jsの配布ページ](https://nodejs.org/en/download/archive/v24.18.0)からWindows Installerを選びます。編集時の検査を使う場合はVS CodeのESLint拡張（`dbaeumer.vscode-eslint`）を導入します。リポジトリのルートで実行します。

```powershell
npm.cmd ci
npm.cmd run lint
npm.cmd run build
npm.cmd test
```

TypeScriptだけをセットアップする場合は `開発環境セットアップ/TypeScript 開発環境のみセットアップ.ps1` を使います。画面確認にはブラウザーと[Googleログインの開発設定](../README.md#googleログインのローカル設定)を使います。コンテナやAzureでの確認は[配布手順](deployment.md)を参照してください。

## Visual Studioを使う場合

Visual Studio 2026（18.12以降）と「ASP.NET と Web 開発」ワークロードを用意します。自動で準備する場合は `開発環境セットアップ/Visual Studio をセットアップ.ps1` をPowerShell 7から実行します。
