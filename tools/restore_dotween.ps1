param([string]$ArchivePath)

$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$plugin = Join-Path $repository 'Assets/Plugins/Demigiant/DOTween'
$expectedSha256 = 'B359376326F333D6A132E0CBE0DC7A9CF18EE6C8DE89739193E5438E27DBB6A0'
$download = $null
$archive = $null

try {
    if (-not $ArchivePath) {
        $download = [IO.Path]::GetTempFileName()
        Invoke-WebRequest -UseBasicParsing -Uri 'https://dotween.demigiant.com/downloads/DOTween_1_2_765.zip' -OutFile $download
        $ArchivePath = $download
    }
    $package = (Resolve-Path -LiteralPath $ArchivePath).Path
    if ((Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash -ne $expectedSha256) {
        throw 'DOTween 1.2.765 archive SHA-256 does not match.'
    }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($package)
    $root = (Resolve-Path -LiteralPath $plugin).Path
    $entries = @()
    foreach ($metadata in (Get-ChildItem -LiteralPath $root -Filter '*.meta' -File -Recurse)) {
        $destination = $metadata.FullName.Substring(0, $metadata.FullName.Length - '.meta'.Length)
        if (Test-Path -LiteralPath $destination -PathType Container) {
            continue
        }
        $relative = $destination.Substring($root.Length + 1).Replace('\', '/')
        $entry = $archive.GetEntry("DOTween/$relative")
        if ($null -eq $entry) {
            throw "DOTween archive is missing $relative."
        }
        if (Test-Path -LiteralPath $destination -PathType Leaf) {
            $content = $entry.Open()
            try {
                $entryHash = (Get-FileHash -InputStream $content -Algorithm SHA256).Hash
            }
            finally {
                $content.Dispose()
            }
            if ((Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -ne $entryHash) {
                throw "Existing DOTween file differs from the vendor archive: $relative"
            }
        }
        else {
            $entries += [pscustomobject]@{ Entry = $entry; Destination = $destination }
        }
    }

    foreach ($file in $entries) {
        [IO.Compression.ZipFileExtensions]::ExtractToFile($file.Entry, $file.Destination)
    }
    Write-Host "DOTween 1.2.765 verified. Restored $($entries.Count) files."
}
finally {
    if ($archive) { $archive.Dispose() }
    if ($download) { Remove-Item -LiteralPath $download -Force }
}
