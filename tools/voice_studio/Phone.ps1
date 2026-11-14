param([string]$Address = '', [switch]$Stop, [switch]$NoOpen)
$ErrorActionPreference = 'Stop'
$studioDirectory = $PSScriptRoot
$runtimeDirectory = Join-Path $studioDirectory '.runtime\lan'
$lanScript = Join-Path $studioDirectory 'lan.py'
$statusFile = Join-Path $runtimeDirectory 'status.json'
$running = $null
if (Test-Path -LiteralPath $statusFile) {
    $status = Get-Content -LiteralPath $statusFile -Raw | ConvertFrom-Json
    $candidate = Get-CimInstance Win32_Process -Filter "ProcessId = $($status.pid)"
    if ($candidate -and $candidate.CommandLine.Contains($lanScript)) { $running = $candidate }
}
if ($Stop) {
    if ($running) { Stop-Process -Id $running.ProcessId }
    Write-Output 'Phone access stopped. The PC recorder and saved takes remain available.'
    exit 0
}
if (-not $Address) {
    $choices = @(Get-NetIPAddress -AddressFamily IPv4 | Where-Object {
        $_.IPAddress -match '^(192\.168\.|10\.|172\.(1[6-9]|2[0-9]|3[01])\.)' -and
        $_.AddressState -eq 'Preferred' -and $_.InterfaceAlias -notmatch 'vEthernet|WSL|Docker'
    })
    if ($choices.Count -ne 1) { throw 'Specify your private LAN address: .\Phone.ps1 -Address 192.168.x.x' }
    $Address = $choices[0].IPAddress
}
if ($running -and $status.url -ne "https://${Address}:48731") { throw 'Phone access is already running on another address. Stop it before changing the LAN setup.' }
$pythonCommand = (Get-Command python -ErrorAction Stop).Source
$pythonWindowless = Join-Path (Split-Path $pythonCommand) 'pythonw.exe'
if (-not (Test-Path -LiteralPath $pythonWindowless)) { throw 'pythonw.exe was not found beside Python.' }
$backend = $null
try { $backend = Invoke-RestMethod 'http://127.0.0.1:48730/api/health' -TimeoutSec 2 } catch {}
if ($backend -and ($backend.app -ne 'ghostlab-voice-studio' -or $backend.storagePath -ne (Join-Path $studioDirectory 'recordings'))) {
    throw 'Port 48730 belongs to another recorder. Close that recorder before opening this copy.'
}
if (-not $backend) {
    $serverScript = Join-Path $studioDirectory 'server.py'
    Start-Process -FilePath $pythonWindowless -ArgumentList @(('"' + $serverScript + '"')) -WorkingDirectory $studioDirectory -WindowStyle Hidden
    Start-Sleep -Milliseconds 800
}
if (-not $running) {
    & $pythonCommand $lanScript --address $Address --prepare-only
    if ($LASTEXITCODE -ne 0) { throw 'Local certificate setup failed. The optional cryptography Python package is required.' }
}
$rule = Get-NetFirewallRule -Name 'GhostLabVoiceStudioLAN' -ErrorAction SilentlyContinue
$ruleMatches = $rule -and $rule.Enabled -eq 'True'
if ($ruleMatches) {
    $ruleMatches = ($rule | Get-NetFirewallAddressFilter).LocalAddress -contains $Address
    $ruleMatches = $ruleMatches -and ($rule | Get-NetFirewallApplicationFilter).Program -eq $pythonWindowless
}
if (-not $ruleMatches) {
    Write-Output 'Windows will ask to allow two Voice Studio ports on this private LAN.'
    $firewallScript = Join-Path $studioDirectory 'Phone Firewall.ps1'
    $arguments = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', ('"' + $firewallScript + '"'), '-Address', $Address, '-Program', ('"' + $pythonWindowless + '"'))
    $elevated = Start-Process -FilePath 'powershell.exe' -ArgumentList $arguments -Verb RunAs -WindowStyle Hidden -Wait -PassThru
    if ($elevated.ExitCode -ne 0) { throw 'Windows did not enable the LAN firewall rule. Run Phone Firewall.ps1 as administrator.' }
}
if (-not $running) {
    # Install the narrow firewall rule first so Windows need not offer a broad automatic rule.
    Start-Process -FilePath $pythonWindowless -ArgumentList @(('"' + $lanScript + '"'), '--address', $Address) -WorkingDirectory $studioDirectory -WindowStyle Hidden -RedirectStandardError (Join-Path $runtimeDirectory 'server-error.log')
    Start-Sleep -Milliseconds 800
}
if (-not $NoOpen) { Start-Process (Join-Path $runtimeDirectory 'phone-access.html') }
Write-Output "Phone setup: http://${Address}:48732"
Write-Output "Voice Studio: https://${Address}:48731"
