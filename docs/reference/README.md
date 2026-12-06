# 静的リファレンス

KizamuのHTTP APIと、.NET・TypeScriptの型やメンバーをHTMLとして生成します。資料の閲覧には、KizamuのAPIやコンテナを起動する必要はありません。

## 生成する

PowerShell 7、Node.js、.NET SDKを用意し、リポジトリのルートで実行します。必要なバージョンはルートのREADMEと各ツールの定義を参照してください。

```powershell
npm ci
dotnet tool restore
npm run build --workspace kizamu-domain-typescript

./scripts/Build-OpenApiReference.ps1 -OutputDirectory .artifacts/reference/openapi
dotnet docfx docs/reference/docfx.json --disableGitFeatures
node node_modules/typedoc/bin/typedoc --options docs/reference/typedoc.json

# DocFXのビルド用情報には生成元の絶対パスが入るため、公開対象から除外する
Remove-Item -LiteralPath .artifacts/reference/dotnet/manifest.json
```

| 資料 | 正本・生成元 | 閲覧用出力 |
| --- | --- | --- |
| HTTP API | `contracts/openapi.yaml` | `.artifacts/reference/openapi/` |
| .NET | `src/` 内のC#プロジェクトとXMLコメント | `.artifacts/reference/dotnet/` |
| TypeScript | Domain・Node API・ReactのTypeScriptソース | `.artifacts/reference/typescript/` |

OpenAPIは[Swagger UI](https://swagger.io/tools/swagger-ui/)、.NETは[DocFX](https://dotnet.github.io/docfx/)、TypeScriptは[TypeDoc](https://typedoc.org/)で表示・生成します。API資料は閲覧用で、APIを実行する操作は無効です。Swagger UIの配布物には、パッケージの`LICENSE`と`NOTICE`も含めます。

生成物と.NETの中間メタデータはGit管理外です。公開するのは`.artifacts/reference/`の閲覧用出力だけで、`.artifacts/reference-metadata/`は含めません。DocFXを再生成するたびに上記の`manifest.json`除外が必要です。生成・除外・配置の一括自動化は、まだ用意していません。

## 手元で見る

```powershell
node node_modules/@azure/static-web-apps-cli/dist/cli/bin.js start .artifacts/reference --port 4281
```

- [HTTP API](http://localhost:4281/openapi/index.html)
- [.NET](http://localhost:4281/dotnet/index.html)
- [TypeScript](http://localhost:4281/typescript/index.html)

Azure Static Web Appsでは`/api`がAPI用の予約パスになるため、HTTP API資料は`/openapi/`へ配置します。終了するときは、プレビューを起動したターミナルでCtrl+Cを押します。

## 生成コマンドのテスト

```powershell
node --test tests/scripts/openApiReference.test.mjs
```
