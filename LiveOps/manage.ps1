# PowerShell 7. Without an explicit action, only list the current schedule.
param(
    [ValidateSet('List','Check','Publish','Remove')][string]$Action='List',
    [string]$File,
    [string]$Id,
    [switch]$Local
)
$ErrorActionPreference='Stop'
if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Use PowerShell 7' }
$base=if($Local){'http://127.0.0.1:8789'}else{'https://featherline-events.mickey0703.workers.dev'}
function Invoke-EventAdmin([string]$Path, [byte[]]$Data) {
    $key=if($Local){$env:FEATHERLINE_LOCAL_TOKEN}else{
        (Import-Clixml -LiteralPath (Join-Path $env:LOCALAPPDATA 'FeatherLine/LiveOps/admin.xml')).GetNetworkCredential().Password
    }
    if(!$key){throw 'Missing admin credential'}
    $opts=@{Uri="$base/admin/$Path";Headers=@{Authorization="Bearer $key"};MaximumRedirection=0;TimeoutSec=30}
    if($Data){$opts.Method='Post';$opts.Body=$Data;$opts.ContentType='application/octet-stream'}
    (Invoke-WebRequest @opts).Content
}
if($Action -eq 'List'){Invoke-EventAdmin 'events';return}
if($Action -eq 'Remove'){
    if($Id -cnotmatch '^[a-z0-9_-]{1,48}$'){throw 'Specify -Id'}
    Invoke-EventAdmin 'remove' ([Text.Encoding]::UTF8.GetBytes((@{id=$Id}|ConvertTo-Json -Compress)))
    return
}
if(!$File){throw 'Specify -File'}
$source=(Resolve-Path -LiteralPath $File).Path
$raw=& node (Join-Path $PSScriptRoot 'prepare.mjs') $source
if($LASTEXITCODE){throw 'Validation failed'}
$plan=$raw|ConvertFrom-Json -AsHashtable
if($Action -eq 'Check'){$raw;return}
$events=Invoke-EventAdmin 'events'|ConvertFrom-Json -AsHashtable
$draft=$plan.event
foreach($e in $events){
    if($e.id -eq $draft.id){
        if($Id -cne $draft.id){throw 'Updating an existing event requires -Id matching the draft'}
    }elseif($e.start -lt $draft.end -and $draft.start -lt $e.end){throw 'Overlapping schedule'}
}
foreach($kind in $plan.files.Keys){
    $bytes=[IO.File]::ReadAllBytes($plan.files[$kind])
    $asset=Invoke-EventAdmin "upload/$kind" $bytes|ConvertFrom-Json
    if($asset.name -cne $draft[$kind]){throw 'Media hash mismatch'}
}
Invoke-EventAdmin 'save' ([Text.Encoding]::UTF8.GetBytes(($draft|ConvertTo-Json -Compress)))