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

if ($failures.Count -gt 0) {
  Write-Host "FAILED ($($failures.Count))"
  foreach ($item in $failures) { Write-Host " - $item" }
  exit 1
}

Write-Host "OK — local agentic essentials passed."
Write-Host "Record a public score with: npx is-agentic <your-vercel-host> --json"
exit 0
