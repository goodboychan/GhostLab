param([string]$Address, [string]$Program, [switch]$Remove)
$ErrorActionPreference = 'Stop'
$ruleName = 'GhostLabVoiceStudioLAN'
if ($Remove) {
    Get-NetFirewallRule -Name $ruleName -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    exit 0
}
if ($Address -notmatch '^(192\.168\.|10\.|172\.(1[6-9]|2[0-9]|3[01])\.)') { throw 'A private LAN IPv4 address is required.' }
$localInterface = Get-NetIPAddress -AddressFamily IPv4 -IPAddress $Address
$profile = Get-NetConnectionProfile -InterfaceIndex $localInterface.InterfaceIndex
if ($profile.NetworkCategory -ne 'Private') { throw 'This rule is only for a network already marked Private in Windows.' }
$programPath = (Resolve-Path -LiteralPath $Program).Path
if ((Split-Path -Leaf $programPath) -ne 'pythonw.exe') { throw 'Expected the existing pythonw.exe used by the studio.' }
Get-NetFirewallRule -Name $ruleName -ErrorAction SilentlyContinue | Remove-NetFirewallRule
New-NetFirewallRule -Name $ruleName -DisplayName 'GhostLab Voice Studio - private LAN phone recording' -Direction Inbound -Action Allow -Profile Private -Protocol TCP -LocalAddress $Address -LocalPort 48731,48732 -RemoteAddress LocalSubnet -Program $programPath | Out-Null
