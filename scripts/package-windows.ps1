# Builds the portable release: dist/af-keyboard-switcher-<version>-windows-x64.zip.
# Requires: .NET 10 SDK.

param(
    [Parameter(Mandatory)]
    [string]$Version
)

$ErrorActionPreference = "Stop"

$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$name = "af-keyboard-switcher-$Version-windows-x64"
$stageDir = Join-Path $root "dist\$name"
$archive = Join-Path $root "dist\$name.zip"

if (Test-Path $stageDir) {
    Remove-Item -Recurse -Force $stageDir
}

dotnet publish (Join-Path $root "src\AfKeyboardSwitcher") -r win-x64 -o $stageDir "-p:Version=$Version" -p:DebugType=none

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed"
}

Copy-Item (Join-Path $root "LICENSE") $stageDir

Remove-Item -Force $archive -ErrorAction SilentlyContinue
Compress-Archive -Path $stageDir -DestinationPath $archive

Write-Host "Created $archive"
