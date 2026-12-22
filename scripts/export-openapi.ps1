# Exports the ASP.NET Core OpenAPI 3.1 document to frontend/public/openapi.json
# Requires Docker (Testcontainers Postgres) like other integration tests.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root "frontend\public\openapi.json"
$env:TINDAFY_OPENAPI_EXPORT = $out
Write-Host "Exporting OpenAPI to $out"
dotnet test (Join-Path $root "backend\tests\Tindafy.IntegrationTests\Tindafy.IntegrationTests.csproj") `
  --filter "FullyQualifiedName~OpenApiTests.OpenApi_document_is_openapi_3_1" `
  --nologo
if (-not (Test-Path $out)) {
  throw "OpenAPI export failed: $out was not written."
}
Write-Host "Wrote $(Get-Item $out | Select-Object -ExpandProperty Length) bytes."
