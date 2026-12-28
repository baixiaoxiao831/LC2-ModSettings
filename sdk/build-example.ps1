param(
    [Parameter(Mandatory = $true)]
    [string]$GameDir
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $GameDir).Path
$runtime = Join-Path $root 'dotnet'
$core = Join-Path $root 'BepInEx/core'
$sdk = dotnet --list-sdks | Select-Object -Last 1
if ($sdk -notmatch '^([^ ]+) \[(.+)\]') { throw 'A .NET SDK is required.' }
$compiler = Join-Path $Matches[2] "$($Matches[1])/Roslyn/bincore/csc.dll"
$references = foreach ($name in 'System.Private.CoreLib.dll','System.Runtime.dll','netstandard.dll','mscorlib.dll') {
    '/r:' + (Resolve-Path -LiteralPath (Join-Path $runtime $name)).Path
}
$references += foreach ($name in 'BepInEx.Core.dll','BepInEx.Unity.IL2CPP.dll') {
    '/r:' + (Resolve-Path -LiteralPath (Join-Path $core $name)).Path
}
$outputDir = Join-Path $PSScriptRoot 'bin'
[void][IO.Directory]::CreateDirectory($outputDir)
$dll = Join-Path $outputDir 'LC2SettingsExample.dll'
dotnet $compiler /nologo /noconfig /nostdlib /target:library /optimize+ @references "/out:$dll" "$PSScriptRoot/LC2SettingsBridge.cs" "$PSScriptRoot/ExamplePlugin.cs"
if ($LASTEXITCODE -ne 0) { throw 'Failed to build the settings example.' }
Write-Output "Built $dll"
