<#
.SYNOPSIS
  Installs the RemoteControlService Windows Service and binds the HTTPS
  endpoint to the supplied certificate.

.PARAMETER Thumbprint
  SHA-1 thumbprint of an installed certificate (LocalMachine\My store).

.PARAMETER Port
  TCP port to bind. Defaults to 8443.

.PARAMETER ServiceAccount
  Account that will own the URL ACL. Defaults to "NT AUTHORITY\NetworkService".

.EXAMPLE
  .\install.ps1 -Thumbprint AABBCC... -Port 8443
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)] [string] $Thumbprint,
    [int] $Port = 8443,
    [string] $ServiceAccount = "NT AUTHORITY\NetworkService"
)

$ErrorActionPreference = "Stop"
$exe = Join-Path $PSScriptRoot "..\RemoteControl.Host.exe"
if (-not (Test-Path $exe)) {
    throw "RemoteControl.Host.exe was not found at $exe"
}

Write-Host "Registering URL ACL..."
$urlacl = "https://+:$Port/"
& netsh http add urlacl url=$urlacl user="$ServiceAccount" | Out-Null

Write-Host "Binding certificate $Thumbprint to port $Port..."
$normalizedThumb = $Thumbprint -replace "\s", ""
$appId = "{00000000-0000-0000-0000-000000000001}"
& netsh http add sslcert ipport=0.0.0.0:$Port certhash=$normalizedThumb appid=$appId clientcertnegotiation=disable | Out-Null

Write-Host "Installing service..."
& $exe --install
if ($LASTEXITCODE -ne 0) {
    throw "Service installation failed."
}

Write-Host "Starting service..."
Start-Service -Name "RemoteControlService"

Write-Host "Done. Service is listening on $urlacl"
