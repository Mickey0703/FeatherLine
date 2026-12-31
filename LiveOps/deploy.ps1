# Redeploy the existing Cloudflare services. Never rotate the secret or publish events here.
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    & npx --yes wrangler@4.156.0 deploy
    if ($LASTEXITCODE) { throw 'Worker deployment failed' }
    Set-Location Entry
    & npx --yes wrangler@4.156.0 pages deploy public --branch main --project-name featherline-events
    if ($LASTEXITCODE) { throw 'Pages deployment failed' }
    $url = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../Game/Assets/StreamingAssets/events.txt')).Trim()
    $state = Invoke-RestMethod -Uri "$url/live"
    if (!$state.now -or $null -eq $state.events) { throw 'Schedule unavailable' }
    Write-Host "Client endpoint $url verified."
} finally { Pop-Location }