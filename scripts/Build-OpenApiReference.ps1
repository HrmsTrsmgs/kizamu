param(
    [Parameter(Mandatory = $true)]
    [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$swaggerDirectory = Join-Path $repositoryRoot 'node_modules/swagger-ui-dist'
$outputPath = [IO.Path]::GetFullPath($OutputDirectory)

New-Item -ItemType Directory -Path $outputPath -Force | Out-Null

Copy-Item -LiteralPath (Join-Path $swaggerDirectory 'swagger-ui.css') -Destination $outputPath -Force
Copy-Item -LiteralPath (Join-Path $swaggerDirectory 'swagger-ui-bundle.js') -Destination $outputPath -Force
Copy-Item -LiteralPath (Join-Path $swaggerDirectory 'LICENSE') -Destination $outputPath -Force
Copy-Item -LiteralPath (Join-Path $swaggerDirectory 'NOTICE') -Destination $outputPath -Force
Copy-Item -LiteralPath (Join-Path $repositoryRoot 'contracts/openapi.yaml') -Destination $outputPath -Force

$html = @'
<!doctype html>
<html lang="ja">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>Kizamu API Reference</title>
  <link rel="stylesheet" href="./swagger-ui.css">
</head>
<body>
  <div id="swagger-ui"></div>
  <script src="./swagger-ui-bundle.js"></script>
  <script src="./swagger-initializer.js"></script>
</body>
</html>
'@
$initializer = @'
window.onload = function () {
  window.ui = SwaggerUIBundle({
    url: "./openapi.yaml",
    dom_id: '#swagger-ui',
    supportedSubmitMethods: []
  });
};
'@

[IO.File]::WriteAllText((Join-Path $outputPath 'index.html'), $html, [Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText((Join-Path $outputPath 'swagger-initializer.js'), $initializer, [Text.UTF8Encoding]::new($false))
