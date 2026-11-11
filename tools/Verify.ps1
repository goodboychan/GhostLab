param(
    [ValidateSet('Setup','EditTests','PlayTests','Build')][string]$Action = 'EditTests',
    [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$evidence = Join-Path $project 'docs\evidence'
New-Item -ItemType Directory -Path $evidence -Force | Out-Null
$arguments = @('-batchmode','-projectPath',('"{0}"' -f $project),
    '-logFile',('"{0}"' -f (Join-Path $evidence ($Action + '.log'))))
switch ($Action) {
    'Setup' { $arguments += @('-nographics','-quit','-buildTarget','Android','-executeMethod','GhostLab.Editor.GhostLabSetup.Setup') }
    'Build' { $arguments += @('-nographics','-quit','-buildTarget','Android','-executeMethod','GhostLab.Editor.GhostLabSetup.Build') }
    'EditTests' { $arguments += @('-nographics','-runTests','-testPlatform','EditMode','-testResults',('"{0}"' -f (Join-Path $evidence 'EditTests.xml'))) }
    'PlayTests' { $arguments += @('-runTests','-testPlatform','PlayMode','-testResults',('"{0}"' -f (Join-Path $evidence 'PlayTests.xml'))) }
}
$process = Start-Process -FilePath $Editor -ArgumentList $arguments -PassThru -WindowStyle Hidden
$process.WaitForExit()
Write-Output "$Action exit=$($process.ExitCode)"
if ($process.ExitCode -ne 0) { exit $process.ExitCode }
if ($Action -in 'EditTests','PlayTests') {
    [xml]$testRun = Get-Content -Raw -LiteralPath (Join-Path $evidence ($Action + '.xml'))
    $testRun.'test-run' | Select-Object result,passed,failed,total | ConvertTo-Json -Compress
    if ([int]$testRun.'test-run'.passed -lt 1 -or [int]$testRun.'test-run'.failed -gt 0) { exit 1 }
}
exit 0
