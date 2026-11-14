$ErrorActionPreference = 'Stop'
try {
    $studioRoot = $PSScriptRoot
    $runtime = Join-Path $studioRoot '.runtime'
    New-Item -ItemType Directory -Force -Path $runtime | Out-Null
    $pythonCommand = Get-Command pythonw.exe -ErrorAction SilentlyContinue
    if (-not $pythonCommand) { $pythonCommand = Get-Command python.exe -ErrorAction SilentlyContinue }
    if (-not $pythonCommand -or $pythonCommand.Source -like '*WindowsApps*') {
        throw 'Python 3.10 or newer is needed. Python is already installed on the GhostLab development PC.'
    }
    $logName = 'launch-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
    $errFile = Join-Path $runtime ($logName + '.error.log')
    $outFile = Join-Path $runtime ($logName + '.log')
    $serverFile = Join-Path $studioRoot 'server.py'
    $process = Start-Process -FilePath $pythonCommand.Source -ArgumentList @(('"' + $serverFile + '"'), '--open') -WorkingDirectory $studioRoot -WindowStyle Hidden -PassThru -RedirectStandardError $errFile -RedirectStandardOutput $outFile
    Start-Sleep -Milliseconds 1400
    if ($process.HasExited -and $process.ExitCode -ne 0) {
        throw ('Voice Studio could not start. Details are in ' + $errFile)
    }
} catch {
    Add-Type -AssemblyName System.Windows.Forms
    [System.Windows.Forms.MessageBox]::Show($_.Exception.Message, 'GhostLab Voice Studio') | Out-Null
    exit 1
}
