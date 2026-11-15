param(
    [ValidateSet('Setup','EditTests','PlayTests','Build','Release')][string]$Action = 'EditTests',
    [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe',
    # Release only: the store signing key. The password is read from GHOSTLAB_KEYSTORE_PASS
    # or a hidden prompt, passed to Unity through its environment and cleared afterwards.
    [string]$Keystore = $env:GHOSTLAB_KEYSTORE,
    [string]$KeyAlias = $env:GHOSTLAB_KEY_ALIAS
)
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$evidence = Join-Path $project 'docs\evidence'
New-Item -ItemType Directory -Path $evidence -Force | Out-Null
# Store builds log to the ignored Logs folder. Other actions keep their existing evidence paths.
$logDir = if ($Action -eq 'Release') { Join-Path $project 'Logs' } else { $evidence }
New-Item -ItemType Directory -Path $logDir -Force | Out-Null
$log = Join-Path $logDir ($Action + '.log')
$arguments = @('-batchmode','-projectPath',('"{0}"' -f $project),'-logFile',('"{0}"' -f $log))
switch ($Action) {
    'Setup' { $arguments += @('-nographics','-quit','-buildTarget','Android','-executeMethod','GhostLab.Editor.GhostLabSetup.Setup') }
    'Build' { $arguments += @('-nographics','-quit','-buildTarget','Android','-executeMethod','GhostLab.Editor.GhostLabSetup.Build') }
    'Release' { $arguments += @('-nographics','-quit','-buildTarget','Android','-executeMethod','GhostLab.Editor.GhostLabSetup.BuildRelease') }
    'EditTests' { $arguments += @('-nographics','-runTests','-testPlatform','EditMode','-testResults',('"{0}"' -f (Join-Path $evidence 'EditTests.xml'))) }
    'PlayTests' { $arguments += @('-runTests','-testPlatform','PlayMode','-testResults',('"{0}"' -f (Join-Path $evidence 'PlayTests.xml'))) }
}
$clearPassword = $false
if ($Action -eq 'Release') {
    if (-not $Keystore -or -not (Test-Path -LiteralPath $Keystore -PathType Leaf)) {
        throw 'Store keystore not found. Pass -Keystore with the path to the release .keystore file.'
    }
    if (-not $KeyAlias) { $KeyAlias = 'ghostlab' }
    $env:GHOSTLAB_KEYSTORE = (Resolve-Path -LiteralPath $Keystore).Path
    $env:GHOSTLAB_KEY_ALIAS = $KeyAlias
    if (-not $env:GHOSTLAB_KEYSTORE_PASS) {
        $secure = Read-Host 'Keystore password' -AsSecureString
        $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
        try { $env:GHOSTLAB_KEYSTORE_PASS = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) }
        finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
        $clearPassword = $true
    }
}
try {
    if ($Action -eq 'Release') {
        # Check the password and alias before the long Unity build. keytool reads the password from the environment.
        $keytool = Join-Path (Split-Path -Parent $Editor) 'Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe'
        $previous = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
        & $keytool -list -keystore $env:GHOSTLAB_KEYSTORE -alias $KeyAlias -storepass:env GHOSTLAB_KEYSTORE_PASS 2>&1 | Out-Null
        $keyReady = $LASTEXITCODE -eq 0
        $ErrorActionPreference = $previous
        if (-not $keyReady) { throw "The keystore password or the alias '$KeyAlias' is wrong." }
    }
    $process = Start-Process -FilePath $Editor -ArgumentList $arguments -PassThru -WindowStyle Hidden
    $process.WaitForExit()
}
finally {
    if ($clearPassword) { Remove-Item Env:GHOSTLAB_KEYSTORE_PASS -ErrorAction SilentlyContinue }
}
Write-Output "$Action exit=$($process.ExitCode)"
if ($process.ExitCode -ne 0) { Write-Output "See $log"; exit $process.ExitCode }
if ($Action -in 'EditTests','PlayTests') {
    [xml]$testRun = Get-Content -Raw -LiteralPath (Join-Path $evidence ($Action + '.xml'))
    $testRun.'test-run' | Select-Object result,passed,failed,total | ConvertTo-Json -Compress
    if ([int]$testRun.'test-run'.passed -lt 1 -or [int]$testRun.'test-run'.failed -gt 0) { exit 1 }
}
if ($Action -eq 'Release') {
    $built = Select-String -LiteralPath $log -Pattern 'GHOSTLAB_BUILD_PASS (.+\.apk)' | Select-Object -Last 1
    if (-not $built) { Write-Output "The build did not report an APK. See $log"; exit 1 }
    $apk = $built.Matches[0].Groups[1].Value
    $android = Join-Path (Split-Path -Parent $Editor) 'Data\PlaybackEngines\AndroidPlayer'
    $tools = (Get-ChildItem -LiteralPath (Join-Path $android 'SDK\build-tools') -Directory |
        Sort-Object { [version]$_.Name } | Select-Object -Last 1).FullName
    $env:JAVA_HOME = Join-Path $android 'OpenJDK'
    $certificates = & (Join-Path $tools 'apksigner.bat') verify --print-certs $apk
    if ($LASTEXITCODE -ne 0) { Write-Output 'APK signature verification failed.'; exit 1 }
    $signer = ($certificates | Select-String 'Signer #1 certificate DN: (.+)' | Select-Object -First 1).Matches[0].Groups[1].Value
    $badging = & (Join-Path $tools 'aapt2.exe') dump badging $apk
    $manifest = (& (Join-Path $tools 'aapt2.exe') dump xmltree --file AndroidManifest.xml $apk) -join "`n"
    $devices = ''
    if ($manifest -match 'com\.oculus\.supportedDevices"[^\n]*\n[^\n]*:value\([^)]*\)="([^"]*)"') { $devices = $Matches[1] }
    $package = ($badging | Select-String "^package: .*versionCode='(\d+)' versionName='([^']+)'").Matches[0]
    $checks = [ordered]@{
        releaseSigner = $signer -and $signer -notmatch 'Android Debug'
        # aapt2 indents some badging lines, so allow leading whitespace.
        notDebuggable = -not ($badging -match '^\s*application-debuggable')
        handTrackingRequired = [bool]($badging -match "^\s*uses-feature: name='oculus\.software\.handtracking'")
        quest1Excluded = $devices -and (($devices -split '\|') -notcontains 'quest')
        backupDisabled = $manifest -match ':allowBackup\([^)]*\)=(false|\(type 0x12\)0x0)'
    }
    [ordered]@{
        apk = $apk
        versionCode = [int]$package.Groups[1].Value
        versionName = $package.Groups[2].Value
        sha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $apk).Hash.ToLowerInvariant()
        signer = $signer
        supportedDevices = $devices
        checks = $checks
    } | ConvertTo-Json
    if ($checks.Values -contains $false) { Write-Output 'Store build checks failed.'; exit 1 }
}
exit 0
