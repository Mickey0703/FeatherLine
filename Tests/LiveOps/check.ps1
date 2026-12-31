$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '../..')
$dest=Join-Path $PWD 'Builds/LiveProbe'
if(Test-Path $dest){Pop-Location;throw 'Builds/LiveProbe already exists'}
try{
if(!(Test-Path $dest)){
 New-Item -ItemType Directory $dest | Out-Null
 Get-ChildItem Builds/Dev130 -File | Where-Object Extension -in '.dll','.exe' | Copy-Item -Destination $dest
 Copy-Item Builds/Dev130/FeatherLine_Data,Builds/Dev130/MonoBleedingEdge,Builds/Dev130/D3D12 -Destination $dest -Recurse
}
Push-Location Game
$rsp=Get-Content Library/Bee/artifacts/1900b0aP.dag/Assembly-CSharp.rsp | Where-Object {$_ -notmatch '^-(refout|out):' -and $_ -notmatch '/(CourtView|LiveEvents).cs"'}
(Get-Content Assets/FeatherLine/CourtView.cs -Raw).Replace('else StartCoroutine(StartupUpdate(args));','else StartCoroutine(ProbeLive());') | Set-Content "$dest/CourtView.cs"
(Get-Content Assets/FeatherLine/LiveEvents.cs -Raw).Replace('Application.persistentDataPath','Application.dataPath').Replace('pref+"events."','"live.probe."') | Set-Content "$dest/LiveEvents.cs"
$rsp+='"../Builds/LiveProbe/CourtView.cs"','"../Builds/LiveProbe/LiveEvents.cs"','"../Tests/LiveOps/Probe.cs"'
$rsp|Set-Content "$dest/check.rsp" -Encoding utf8
& 'E:/GameDev/Engines/Unity/6000.7.1f1/Editor/Data/DotNetSdk/dotnet.exe' 'E:/GameDev/Engines/Unity/6000.7.1f1/Editor/Data/DotNetSdk/sdk/10.0.303/Roslyn/bincore/csc.dll' "@$dest/check.rsp" "-out:$dest/FeatherLine_Data/Managed/Assembly-CSharp.dll"
if($LASTEXITCODE){exit $LASTEXITCODE}
Pop-Location
$server=Start-Process node -ArgumentList 'Tests/LiveOps/fixture.mjs' -WorkingDirectory $PWD -PassThru -WindowStyle Hidden -RedirectStandardError "$dest/server.log"
try{
 Start-Sleep -Milliseconds 550
 if($server.HasExited){Get-Content "$dest/server.log";throw 'server'}
 $app=Start-Process "$dest/FeatherLine.exe" -ArgumentList '--local-events -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -logFile probe.log' -WorkingDirectory $dest -WindowStyle Hidden -PassThru
 if(!$app.WaitForExit(35000)){Stop-Process -Id $app.Id}
 Get-Content "$dest/probe.log" | Select-String 'LIVE_|Error|Exception|insecure|failed|Unable|events' | Select-Object -Last 16
 if($app.ExitCode -ne 0 -or !(Select-String -Path "$dest/probe.log" -SimpleMatch 'LIVE_RESTORE=True' -Quiet)){throw 'Live probe failed'}
}finally{if(!$server.HasExited){Stop-Process -Id $server.Id}}
}finally{
 if((Test-Path $dest) -and (Resolve-Path $dest).Path -eq 'E:\GameDev\Projects\FeatherLine\Builds\LiveProbe'){
    Remove-Item -LiteralPath $dest -Recurse -Force
 }
 Pop-Location
}