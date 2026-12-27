param(
    [string]$ReferenceImage,
    [string]$Issue51Image
)

$ErrorActionPreference = 'Stop'
$executable = Join-Path (Split-Path -Parent $PSScriptRoot) 'bin/Release/CMP40HX-DPPlus.exe'
$app = [Reflection.Assembly]::LoadFrom($executable)
$profile = $app.GetType('One', $true)
$backupMatches = $profile.GetMethod('BackupMatches')
$convert = $profile.GetMethod('ConvertProfile')
$hash = $profile.GetMethod('Hash')
$reference = 'dfe7ed94af32ba160c79ca43cbbfd66d9cb77dbb5741d1772b27299b0f838e84'
$issue51 = 'b295b4acd7bfca82d3da5f86e55f896d4733e609009b1d0aa371d856c5355aec'

function Assert-Backup {
    param([hashtable]$Backup, [string]$Device, [string]$Digest, [bool]$Expected)
    $bytes = [Text.Encoding]::UTF8.GetBytes(($Backup | ConvertTo-Json -Compress))
    if ($backupMatches.Invoke($null, [object[]]@($bytes, $Device, $Digest)) -ne $Expected) {
        throw "Unexpected backup result for device $Device and digest $Digest."
    }
}

$legacy = @{ EnableGpuFirmware = $null }
$swapped = @{ EnableGpuFirmware = $null; '$device' = 'MUYwNw==' }
$v321 = $swapped.Clone()
$v321['$vbios'] = [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes($issue51))
Assert-Backup $legacy '1F0B' $reference $true
Assert-Backup $swapped '1F07' $reference $true
Assert-Backup $v321 '1F07' $issue51 $true
Assert-Backup $v321 '1F0B' $issue51 $false
Assert-Backup $v321 '1F07' $reference $false
Assert-Backup $legacy '1F0B' $issue51 $false
Assert-Backup $swapped '1F07' $issue51 $false

function Assert-RoundTrip {
    param([string]$Path, [string]$StockHash, [string]$PatchedHash)
    if (-not $Path) { return }
    $original = [IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Path).Path)
    if ($hash.Invoke($null, [object[]](,$original)) -ne $StockHash) {
        throw "Wrong V19 fixture $Path."
    }
    $patched = $convert.Invoke($null, [object[]]@($original, 'V19_DPPLUS.bin'))
    if ($hash.Invoke($null, [object[]](,$patched)) -ne $PatchedHash) {
        throw "Wrong DP++ output for $Path."
    }
    $restored = $convert.Invoke($null, [object[]]@($patched, 'V19.bin'))
    if ([Convert]::ToBase64String($restored) -cne [Convert]::ToBase64String($original)) {
        throw "Restoration did not reproduce $Path exactly."
    }
}

Assert-RoundTrip $ReferenceImage $reference '8664544fdca8c0f7212a1a8a8cbef1bbb3e93b5a46b99ae410ea3ca595e6e4d9'
Assert-RoundTrip $Issue51Image $issue51 '468425115652b02dbedd3ffeee053b74351da4e2fd4f9ec3e709f058946e2ad7'
Write-Output 'V19 backup identities and any supplied image round trips passed.'
