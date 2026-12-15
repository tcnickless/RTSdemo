param(
    [string]$BuildDir = (Join-Path $PSScriptRoot '..\Builds\WebGL'),
    [string]$OutputZip = (Join-Path $PSScriptRoot '..\dist\Riverhold-WebGL-itch.zip')
)

$ErrorActionPreference = 'Stop'

$build = (Resolve-Path $BuildDir).Path
if (-not (Test-Path (Join-Path $build 'index.html'))) {
    throw "No WebGL build found at $build. Run Riverhold > Build WebGL (itch.io) in Unity first."
}

$outDir = Split-Path -Parent $OutputZip
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Force -Path $outDir | Out-Null }
if (Test-Path $OutputZip) { Remove-Item $OutputZip -Force }

# Compress the *contents* of Builds/WebGL so index.html sits at the zip root, as itch.io expects.
# Windows' bsdtar produces a standard zip with forward-slash entry names (the .NET Framework
# ZipFile helper writes backslashes, which some extractors mishandle).
$tar = Get-Command tar.exe -ErrorAction SilentlyContinue
if ($null -ne $tar) {
    Push-Location $build
    try {
        & $tar.Source -a -cf $OutputZip index.html Build
        if ($LASTEXITCODE -ne 0) { throw "tar.exe failed with exit code $LASTEXITCODE" }
    }
    finally {
        Pop-Location
    }
}
else {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($build, $OutputZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
}

$item = Get-Item $OutputZip
Write-Host "Created $($item.FullName) ($([math]::Round($item.Length / 1MB, 2)) MB)"
