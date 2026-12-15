[CmdletBinding()]
param(
    [string] $Output,
    [switch] $Personal
)
$ErrorActionPreference = 'Stop'
if (-not $Output) {
    $folder = if ($Personal) { 'dist\desktoppet' } else { 'dist\desktoppet-public' }
    $Output = Join-Path $PSScriptRoot $folder
}
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$project = Join-Path $PSScriptRoot 'src\desktoppet.csproj'
if ($Personal -and -not (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'Pets\ember\atlas.png'))) {
    throw 'Personal assets are not part of the public repository.'
}
if (-not $Personal -and (Test-Path -LiteralPath (Join-Path $Output 'Pets\ember'))) {
    throw 'Choose a fresh public output directory. Personal files exist at this path.'
}
$flavour = if ($Personal) { 'true' } else { 'false' }
dotnet publish $project -r win-x64 --self-contained -c Release -o $Output `
    "-p:Personal=$flavour" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:PublishSampleOnly=true
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
foreach ($name in 'README.md','README.zh-CN.md','MODDING.md','AGENTS.md','LICENSE') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $Output
}
foreach ($folder in 'schemas','docs') {
    $dir = Join-Path $Output $folder
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot $folder) -File | Copy-Item -Destination $dir
}
Write-Output (Join-Path $Output 'desktoppet.exe')
