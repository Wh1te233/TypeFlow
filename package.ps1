[CmdletBinding(DefaultParameterSetName = 'Game')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Game')][string]$GameDir,
    [Parameter(Mandatory, ParameterSetName = 'References')][string]$UnityManagedDir,
    [Parameter(Mandatory, ParameterSetName = 'References')][string]$UmmAssembly,
    [Parameter(ParameterSetName = 'References')][string]$HarmonyAssembly,
    [string]$DotNet = 'dotnet',
    [string]$OutputDir = (Join-Path $PSScriptRoot 'dist')
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src/TypeFlow/TypeFlow.csproj'
$tests = Join-Path $PSScriptRoot 'tests/TypeFlow.Tests/TypeFlow.Tests.csproj'
$buildProperties = @(if ($PSCmdlet.ParameterSetName -eq 'Game') {
    "-p:GameDir=$((Resolve-Path -LiteralPath $GameDir).Path)"
} else {
    "-p:UnityManagedDir=$((Resolve-Path -LiteralPath $UnityManagedDir).Path)"
    "-p:UmmAssembly=$((Resolve-Path -LiteralPath $UmmAssembly).Path)"
    if ($HarmonyAssembly) {
        "-p:HarmonyAssembly=$((Resolve-Path -LiteralPath $HarmonyAssembly).Path)"
    }
})

& $DotNet run --project $tests --configuration Release
if ($LASTEXITCODE -ne 0) { throw 'TypeFlow tests failed.' }

$buildDir = Join-Path $PSScriptRoot 'src/TypeFlow/obj/package-build'
& $DotNet build $project --configuration Release --output $buildDir @buildProperties
if ($LASTEXITCODE -ne 0) { throw 'TypeFlow build failed.' }

$info = Get-Content -Raw -LiteralPath (Join-Path $buildDir 'Info.json') | ConvertFrom-Json
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
$destination = (Resolve-Path -LiteralPath $OutputDir).Path
$archive = Join-Path $destination "TypeFlow-$($info.Version)-UMM.zip"
$temporaryArchive = Join-Path $destination ("TypeFlow-" + [guid]::NewGuid() + '.zip')
Add-Type -AssemblyName System.IO.Compression.FileSystem
try {
    $zip = [IO.Compression.ZipFile]::Open($temporaryArchive, 'Create')
    try {
        foreach ($file in 'Info.json', $info.AssemblyName, 'Chart/main.adofai', 'Chart/pulse.ogg', 'Chart/passages.txt') {
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $zip, (Join-Path $buildDir $file), "TypeFlow/$file"
            ) | Out-Null
        }
    } finally {
        $zip.Dispose()
    }
    Move-Item -LiteralPath $temporaryArchive -Destination $archive -Force
    Get-Item -LiteralPath $archive
} finally {
    if (Test-Path -LiteralPath $temporaryArchive) {
        Remove-Item -LiteralPath $temporaryArchive
    }
}
