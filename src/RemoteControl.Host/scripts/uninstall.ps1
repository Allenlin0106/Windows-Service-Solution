<#
.SYNOPSIS
  Stops and uninstalls the RemoteControlService Windows Service and removes
  the HTTPS binding.
#>

[CmdletBinding()]
param(
    [int] $Port = 8443
)

$ErrorActionPreference = "Continue"
$exe = Join-Path $PSScriptRoot "..\RemoteControl.Host.exe"

$svc = Get-Service -Name "RemoteControlService" -ErrorAction SilentlyContinue
if ($svc -ne $null) {
    if ($svc.Status -ne "Stopped") {
        Stop-Service -Name "RemoteControlService" -Force
    }
    & $exe --uninstall | Out-Null
}

& netsh http delete sslcert ipport=0.0.0.0:$Port | Out-Null
& netsh http delete urlacl url="https://+:$Port/" | Out-Null

Write-Host "RemoteControlService removed."
