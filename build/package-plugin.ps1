<#
.SYNOPSIS
    Builds the plugin against an installed VNyan and puts its DLL into artifacts.
.PARAMETER VNyanRoot
    VNyan's folder, the one with VNyan.exe.
.PARAMETER Install
    Also copies the DLL into VNyan's folder for plugins, where VNyan finds it when it starts.
#>
param(
    [string]$VNyanRoot = 'C:\Program Files\VNyan',
    [switch]$Install
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src\VNyan.WebSocketApi.Plugin'
dotnet build (Join-Path $project 'VNyan.WebSocketApi.Plugin.csproj') -c Release -nologo `
    "-p:VNyanManaged=$(Join-Path $VNyanRoot 'VNyan_Data\Managed')"
if ($LASTEXITCODE -ne 0) { throw 'The plugin build failed.' }

$out = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Force $out | Out-Null
$dll = Join-Path $out 'Agash.VNyan.WebSocketApi.dll'
Copy-Item (Join-Path $project 'bin\Release\netstandard2.1\Agash.VNyan.WebSocketApi.dll') $dll -Force
Write-Host "Built $dll, version $((Get-Item $dll).VersionInfo.FileVersion)"

if ($Install) {
    $plugins = Join-Path $VNyanRoot 'Items\Assemblies'
    Copy-Item $dll $plugins -Force
    Write-Host "Installed into $plugins. Start VNyan again to load it."
}
