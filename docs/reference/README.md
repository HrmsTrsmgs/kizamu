# 静的リファレンス

KizamuのHTTP APIと、.NET・TypeScriptの型やメンバーをHTMLとして生成します。資料の閲覧には、KizamuのAPIやコンテナを起動する必要はありません。

## 生成する

PowerShell 7、Node.js、.NET SDKを用意し、リポジトリのルートで実行します。必要なバージョンはルートのREADMEと各ツールの定義を参照してください。

```powershell
npm ci
dotnet tool restore
./scripts/Build-Reference.ps1 -OutputDirectory .artifacts/reference
```

| 資料 | 正本・生成元 | 閲覧用出力 |
| --- | --- | --- |
| HTTP API | `contracts/openapi.yaml` | `.artifacts/reference/openapi/` |
| .NET | `src/` 内のC#プロジェクトとXMLコメント | `.artifacts/reference/dotnet/` |
| TypeScript | Domain・Node API・ReactのTypeScriptソース | `.artifacts/reference/typescript/` |

OpenAPIは[Swagger UI](https://swagger.io/tools/swagger-ui/)、.NETは[DocFX](https://dotnet.github.io/docfx/)、TypeScriptは[TypeDoc](https://typedoc.org/)で表示・生成します。API資料は閲覧用で、APIを実行する操作は無効です。Swagger UIの配布物には、パッケージの`LICENSE`と`NOTICE`も含めます。

生成物と.NETの中間メタデータはGit管理外です。公開するのは`.artifacts/reference/`の閲覧用出力だけで、`.artifacts/reference-metadata/`は含めません。生成スクリプトは、DocFXが作る端末固有のパスを含む`manifest.json`を閲覧用出力から除外します。CI間で受け渡すZIPは、次のように公開用ツリーの外に作成します。ZIPには`.map`ファイルを含めず、Azureには展開した閲覧用ファイルを配置します。

```powershell
./scripts/Pack-Reference.ps1 -ReferenceDirectory .artifacts/reference -OutputPath .artifacts/kizamu-reference.zip
```

Azureへの配置はまだ自動化していません。

## 手元で見る

```powershell
node node_modules/@azure/static-web-apps-cli/dist/cli/bin.js start .artifacts/reference --port 4281
```

- [HTTP API](http://localhost:4281/openapi/index.html)
- [.NET](http://localhost:4281/dotnet/index.html)
- [TypeScript](http://localhost:4281/typescript/index.html)

Azure Static Web Appsでは`/api`がAPI用の予約パスになるため、HTTP API資料は`/openapi/`へ配置します。終了するときは、プレビューを起動したターミナルでCtrl+Cを押します。

## Azureの静的サイトを準備する

ポータルと仕様書用に、FreeプランのStatic Web Appsをそれぞれ作成します。PowerShell 7とAzure CLIが必要です。Azure CLIで対象のサブスクリプションにサインインし、作成先のリソースグループを先に用意してください。サイト名と対応するリージョンはAzureで使用できる値に置き換えます。

```powershell
$arguments = @{
    ResourceGroup = 'RESOURCE_GROUP'
    PortalSiteName = 'PORTAL_SITE_NAME'
    PortalLocation = 'PORTAL_LOCATION'
    DocumentationSiteName = 'DOCUMENTATION_SITE_NAME'
    DocumentationLocation = 'DOCUMENTATION_LOCATION'
}

# 変更予定を確認
./scripts/Initialize-AzureStaticSites.ps1 @arguments -Preview

# 確認した構成を作成
./scripts/Initialize-AzureStaticSites.ps1 @arguments
```

増分モードを使います。同じ名前のサイトが既にある場合は、そのサイトの設定が更新される可能性があるため、作成前にプレビューを確認してください。この操作はサイトのリソースを用意するもので、資料やポータルの配置は別途必要です。

## 生成コマンドのテスト

```powershell
node --test tests/scripts/openApiReference.test.mjs
pwsh -NoProfile -File tests/scripts/Pack-Reference.Tests.ps1
```
