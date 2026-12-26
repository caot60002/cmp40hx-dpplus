param(
    [string]$V19
)

$ErrorActionPreference = 'Stop'
$options = @()
if ($V19) {
    $image = (Resolve-Path -LiteralPath $V19).Path
    $options += "/p:V19=$image"
}
$project = Join-Path $PSScriptRoot 'CMP40HX-DPPlus.csproj'
$buildTool = Get-Command MSBuild.exe -ErrorAction SilentlyContinue
if ($buildTool) {
    $msbuild = $buildTool.Source
} else {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $msbuild = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\Current\Bin\MSBuild.exe' | Select-Object -First 1
}
if (-not $msbuild) {
    throw 'Cần Visual Studio 2022 Build Tools và .NET Framework 4.8.1 Developer Pack.'
}
& $msbuild $project /nologo /t:Build /p:Configuration=Release /p:Platform=x64 @options
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
