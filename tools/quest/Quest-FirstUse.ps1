param(
    [ValidateSet('Install','Verify','Measure')][string]$Action='Install',
    [string]$Serial,[string]$AdbPath,[string]$Apk,
    [ValidateRange(1,10)][int]$Minutes=5,
    [string]$ResultDirectory
)
$ErrorActionPreference='Stop'
$package='com.ghostlab.workbench'
$candidates=@($AdbPath)
$found=Get-Command adb -ErrorAction SilentlyContinue
if($found){$candidates+=$found.Source}
$candidates+=@( (Join-Path $PSScriptRoot 'platform-tools/adb.exe'),(Join-Path $env:LOCALAPPDATA 'Android/Sdk/platform-tools/adb.exe') )
foreach($sdk in @($env:ANDROID_SDK_ROOT,$env:ANDROID_HOME)){
    if($sdk){$candidates+=Join-Path $sdk 'platform-tools/adb.exe'}
}
$hub=Join-Path $env:ProgramFiles 'Unity/Hub/Editor'
if(Test-Path -LiteralPath $hub){
    $candidates+=Get-ChildItem -LiteralPath $hub -Directory | Sort-Object Name -Descending | ForEach-Object {
        Join-Path $_.FullName 'Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe'
    }
}
$adb=$candidates | Where-Object {$_ -and (Test-Path -LiteralPath $_ -PathType Leaf)} | Select-Object -First 1
if(!$adb){throw 'Install Android SDK Platform-Tools, or supply -AdbPath with the full path to adb.exe.'}
$connected=@(& $adb devices | ForEach-Object{if($_ -match '^(\S+)\s+device$'){$Matches[1]}})
if(!$Serial){
    if($connected.Count -ne 1){throw 'Connect exactly one USB-debugging-authorized headset, or use -Serial.'}
    $Serial=$connected[0]
}
if($Serial -notin $connected){throw 'Selected headset is not authorized or connected.'}
function Invoke-Device([string[]]$Arguments){
    $output=& $adb -s $Serial @Arguments
    if($LASTEXITCODE -ne 0){throw ('ADB failed: '+($Arguments -join ' '))}
    return $output
}
$model=(Invoke-Device @('shell','getprop','ro.product.model') | Out-String).Trim()
if(!$Apk -and $Action -ne 'Measure'){
    $files=@(Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'GhostLab-*.apk' -File)
    if($files.Count -ne 1){throw 'Supply -Apk or put one GhostLab APK next to the script.'}
    $Apk=$files[0].FullName
}
if($Action -in @('Install','Verify')){
    $local=(Get-FileHash -LiteralPath $Apk -Algorithm SHA256).Hash.ToLowerInvariant()
    $manifest=Join-Path $PSScriptRoot 'APK.sha256'
    if(Test-Path -LiteralPath $manifest){
        if($local -ne (((Get-Content -Raw -LiteralPath $manifest).Trim() -split '\s+')[0]).ToLowerInvariant()){throw 'Packaged APK checksum mismatch.'}
    }
    if($Action -eq 'Install'){
        Invoke-Device @('install','-r',(Resolve-Path -LiteralPath $Apk).Path)
    }
    $remotePath=(Invoke-Device @('shell','pm','path',$package) | Select-Object -First 1) -replace '^package:',''
    if(!$remotePath){throw 'GhostLab is not installed.'}
    $remote=((Invoke-Device @('shell','sha256sum',$remotePath)).Trim() -split '\s+')[0]
    if($local -ne $remote){throw 'Installed APK differs from the supplied build.'}
    Write-Output "$model / APK verified / $local"
    if($Action -eq 'Install'){
        Invoke-Device @('shell','am','start','-W','-n',"$package/com.unity3d.player.UnityPlayerGameActivity")
    }
    return
}
if(!$ResultDirectory){$ResultDirectory=Join-Path (Get-Location) ('GhostLab-metrics-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))}
New-Item -ItemType Directory -Force -Path $ResultDirectory | Out-Null
$known=@{}
$rows=New-Object System.Collections.Generic.List[object]
$activity=New-Object System.Collections.Generic.List[string]
$start=[Diagnostics.Stopwatch]::StartNew()
$deviceStart=[double]((Invoke-Device @('shell','date','+%s')).Trim())
Write-Output "Recording $model for $Minutes minute(s). Use GhostLab and keep the headset on."
do {
    $id=(& $adb -s $Serial shell pidof $package | Out-String).Trim()
    if($id -match '^\d+$'){
        $log=Invoke-Device @('logcat','-d','-t','800','--pid',$id,'-v','epoch','VrApi:I','Unity:I','*:S')
        foreach($s in $log){
            if($s -notmatch '^\s*(\d+\.\d+)\s+' -or [double]$Matches[1] -lt $deviceStart){continue}
            if($known.ContainsKey($s)){continue}
            $known[$s]=$true
            if($s -match 'GhostLab (action|selected|review |note |notes |recorded run loaded|replay seek|ready|clip |live )'){
                $activity.Add($s)
            }
            if($s -match '^\s*([\d.]+).*?FPS=(\d+)/(\d+).*?Stale=(\d+),.*?,App=([\d.]+)ms'){
                $rows.Add([pscustomobject]@{device_epoch=$Matches[1];app_pid=$id;fps=$Matches[2];display_hz=$Matches[3];stale_frames=$Matches[4];app_gpu_ms=$Matches[5]})
            }
        }
    }
    if($start.Elapsed.TotalSeconds -lt $Minutes*60){Start-Sleep -Seconds 3}
} while($start.Elapsed.TotalSeconds -lt $Minutes*60)
$activity | Set-Content -Encoding utf8 -LiteralPath (Join-Path $ResultDirectory 'actions.log')
if(!$rows.Count){throw 'No VrApi samples. Confirm GhostLab is in the foreground before retrying.'}
$rows | Export-Csv -NoTypeInformation -Encoding UTF8 -LiteralPath (Join-Path $ResultDirectory 'frames.csv')
Write-Output "$($rows.Count) VrApi reporting intervals recorded in $ResultDirectory"
