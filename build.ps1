param([string]$GameDir = $env:LC2_GAME_DIR, [switch]$Test)
$ErrorActionPreference = 'Stop'
if (!$GameDir) { throw 'Pass -GameDir or set LC2_GAME_DIR to the game folder.' }
$GameDir = (Resolve-Path -LiteralPath $GameDir).Path
$env:LC2_GAME_DIR = $GameDir
$env:LC2_PLUGIN = Join-Path $PSScriptRoot 'bin/Release/net6.0/LC2ModSettings.dll'
dotnet build "$PSScriptRoot/LC2ModSettings.csproj" -c Release --nologo "-p:GameDir=$GameDir"
if ($LASTEXITCODE -or !(Test-Path -LiteralPath $env:LC2_PLUGIN)) { throw 'Plugin build failed.' }
if (!$Test) { return }
& "$PSScriptRoot/sdk/build-example.ps1" -GameDir $GameDir
[void][IO.Directory]::CreateDirectory("$PSScriptRoot/artifacts")
foreach ($testFile in Get-ChildItem -LiteralPath "$PSScriptRoot/tests" -Filter '*.ps1' -File | Sort-Object Name) {
    Write-Output "Running $($testFile.Name)"
    & pwsh -NoProfile -File $testFile.FullName
    if ($LASTEXITCODE) { throw "Failed: $($testFile.Name)" }
}
