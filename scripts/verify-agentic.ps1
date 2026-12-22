# Local stand-in for is-agentic.com essentials (public HTML, markdown, 404, discovery).
# Usage (Next on :3000):  powershell -File scripts/verify-agentic.ps1
# After Vercel deploy:    powershell -File scripts/verify-agentic.ps1 -BaseUrl https://your-app.vercel.app
param(
  [string]$BaseUrl = "http://localhost:3000"
)

$ErrorActionPreference = "Stop"
$BaseUrl = $BaseUrl.TrimEnd("/")
$failures = New-Object System.Collections.Generic.List[string]

function Get-HttpResult([string]$Path, [hashtable]$Headers = @{}) {
  $uri = "$BaseUrl$Path"
  $request = [System.Net.HttpWebRequest]::Create($uri)
  $request.Method = "GET"
  $request.AllowAutoRedirect = $false
  $request.Timeout = 30000
  foreach ($key in $Headers.Keys) {
    if ($key -eq "Accept") {
      $request.Accept = [string]$Headers[$key]
    } else {
      $request.Headers[$key] = [string]$Headers[$key]
    }
  }

  try {
    $response = $request.GetResponse()
  } catch [System.Net.WebException] {
    if ($null -eq $_.Exception.Response) { throw }
    $response = $_.Exception.Response
  }

  $status = [int]$response.StatusCode
  $reader = New-Object System.IO.StreamReader($response.GetResponseStream())
  $body = $reader.ReadToEnd()
  $reader.Close()
  $contentType = $response.ContentType
  $response.Close()
  return @{ Status = $status; Body = $body; ContentType = $contentType }
}

function Assert-Status([string]$Path, [int]$Expected, [hashtable]$Headers = @{}) {
  try {
    $result = Get-HttpResult $Path $Headers
  } catch {
    $failures.Add("$Path — request failed: $($_.Exception.Message)") | Out-Null
    return $null
  }
  if ($result.Status -ne $Expected) {
    $failures.Add("$Path — expected HTTP $Expected, got $($result.Status)") | Out-Null
  }
  return $result
}

Write-Host "Verifying agentic surface at $BaseUrl"

foreach ($path in @("/", "/features", "/demo", "/developers", "/docs", "/cli", "/mcp", "/contact", "/about", "/privacy")) {
  $r = Assert-Status $path 200
  if ($null -ne $r -and $r.Body -notmatch "<h1[\s>]") {
    $failures.Add("$path — missing <h1>") | Out-Null
  }
}

$homePage = Assert-Status "/" 200
if ($null -ne $homePage) {
  if ($homePage.Body -notmatch 'property="og:image"') {
    $failures.Add("/ — missing og:image") | Out-Null
  }
  if ($homePage.Body -notmatch 'application/ld\+json') {
    $failures.Add("/ — missing JSON-LD") | Out-Null
  }
  if ($homePage.Body -notmatch '"Organization"') {
    $failures.Add("/ — missing Organization JSON-LD") | Out-Null
  }
}

$llms = Assert-Status "/llms.txt" 200
if ($null -ne $llms -and $llms.Body -notmatch "When to use this") {
  $failures.Add("/llms.txt — missing when-to-use section") | Out-Null
}

try {
  $health = Get-HttpResult "/api/health"
  if ($health.Status -ne 200) {
    Write-Host "WARN /api/health — HTTP $($health.Status) (API origin may be cold or unset)"
  }
} catch {
  Write-Host "WARN /api/health — $($_.Exception.Message)"
}

$openapi = Assert-Status "/openapi.json" 200
if ($null -ne $openapi -and $openapi.Body -notmatch '"operationId"') {
  $failures.Add("/openapi.json — missing operationId enrichment; re-run scripts/export-openapi.ps1") | Out-Null
}

$md = Assert-Status "/features" 200 @{ Accept = "text/markdown" }
if ($null -ne $md -and ($md.ContentType -notmatch "text/markdown")) {
  $failures.Add("/features markdown — Content-Type was '$($md.ContentType)'") | Out-Null
}

Assert-Status "/this-route-should-not-exist-agentic-check" 404 | Out-Null

foreach ($path in @("/llms.txt", "/.well-known/api-catalog", "/openapi.json", "/robots.txt", "/sitemap.xml")) {
  Assert-Status $path 200 | Out-Null
}

$robots = Assert-Status "/robots.txt" 200
if ($null -ne $robots -and $robots.Body -notmatch "Allow: /api/v1") {
  $failures.Add("/robots.txt: public API is not crawlable") | Out-Null
}

# Public API (needs a running API; the first call may wake a sleeping host)
foreach ($path in @("/api/v1", "/api/v1/health", "/api/v1/demo/products?limit=1")) {
  $r = Assert-Status $path 200 @{ Accept = "application/json" }
  if ($null -ne $r -and $r.ContentType -notmatch "application/json") {
    $failures.Add("${path}: Content-Type was '$($r.ContentType)'") | Out-Null
  }
}
foreach ($case in @(@("/api/v1/does-not-exist", 404), @("/api/v1/demo/products?limit=999", 400), @("/api/auth/me", 401))) {
  $r = Assert-Status $case[0] $case[1]
  if ($null -ne $r -and $r.ContentType -notmatch "application/problem\+json") {
    $failures.Add("$($case[0]): Content-Type was '$($r.ContentType)'") | Out-Null
  }
}

# MCP Streamable HTTP
function Invoke-Mcp([string]$Method, [hashtable]$Params) {
  $payload = @{ jsonrpc = "2.0"; id = 1; method = $Method; params = $Params } | ConvertTo-Json -Depth 6
  $headers = @{ Accept = "application/json, text/event-stream" }
  return Invoke-RestMethod -Uri "$BaseUrl/mcp" -Method Post -Headers $headers -ContentType "application/json" -Body $payload -TimeoutSec 60
}
try {
  $init = Invoke-Mcp "initialize" @{ protocolVersion = "2025-06-18"; capabilities = @{}; clientInfo = @{ name = "verify"; version = "1" } }
  if ($init.result.serverInfo.name -ne "tindafy") { $failures.Add("/mcp: initialize failed") | Out-Null }
  $tools = Invoke-Mcp "tools/list" @{}
  if (@($tools.result.tools).Count -lt 1) { $failures.Add("/mcp: no tools listed") | Out-Null }
  $call = Invoke-Mcp "tools/call" @{ name = "search_demo_products"; arguments = @{ limit = 1 } }
  if ($call.error -or $call.result.isError) { $failures.Add("/mcp: search_demo_products failed") | Out-Null }
} catch {
  $failures.Add("/mcp: $($_.Exception.Message)") | Out-Null
}
Assert-Status "/mcp" 405 @{ Accept = "text/event-stream" } | Out-Null

if ($failures.Count -gt 0) {
  Write-Host "FAILED ($($failures.Count))"
  foreach ($item in $failures) { Write-Host " - $item" }
  exit 1
}

Write-Host "OK — local agentic essentials passed."
Write-Host "Record a public score with: npx is-agentic <your-vercel-host> --json"
exit 0
