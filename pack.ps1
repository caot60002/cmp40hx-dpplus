param([string]$ReleaseTag)

$ErrorActionPreference = 'Stop'
$executable = Join-Path $PSScriptRoot 'bin/Release/CMP40HX-DPPlus.exe'
$version = [Reflection.AssemblyName]::GetAssemblyName($executable).Version.ToString(3)
if ($ReleaseTag -and $ReleaseTag -cne "v$version") {
    throw "Tag $ReleaseTag does not match the executable version v$version."
}

$dist = Join-Path $PSScriptRoot 'bin/dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$name = "CMP40HX-DPPlus-v$version"
$zip = Join-Path $dist "$name-win-x64.zip"
$exe = Join-Path $dist "$name-win-x64.exe"
$checksums = Join-Path $dist "$name-SHA256SUMS.txt"
$packageFiles = @(
    $executable
    (Join-Path $PSScriptRoot 'HUONG-DAN.txt')
    (Join-Path $PSScriptRoot 'Kiem-tra-vung-toi.html')
    (Join-Path $PSScriptRoot 'LICENSE')
    (Join-Path $PSScriptRoot 'LICENSES.txt')
)

Compress-Archive -LiteralPath $packageFiles -DestinationPath $zip -Force
Copy-Item -LiteralPath $executable -Destination $exe -Force
Get-FileHash -LiteralPath @($zip, $exe) -Algorithm SHA256 |
    ForEach-Object { "$($_.Hash.ToLowerInvariant())  $([IO.Path]::GetFileName($_.Path))" } |
    Set-Content -LiteralPath $checksums -Encoding ascii
