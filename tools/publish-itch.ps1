param(
    [string]$Target = 'neomordred/riverhold:html5',
    [string]$Version = '',
    [string]$BuildDir = '',
    [string]$OutputZip = '',
    [switch]$SkipPackage,
    [switch]$DryRun
)

# Packages Builds/WebGL as dist/Riverhold-WebGL-itch.zip (unless -SkipPackage) and pushes it
# to itch.io with butler. Exit codes:
#   0 = pushed (or nothing changed)
#   1 = packaging or push failed
#   3 = butler or credentials unavailable, deployment skipped
$ErrorActionPreference = 'Stop'

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = (Resolve-Path (Join-Path $scriptDir '..')).Path

if (-not $BuildDir) { $BuildDir = Join-Path $repoRoot 'Builds\WebGL' }
if (-not $OutputZip) { $OutputZip = Join-Path $repoRoot 'dist\Riverhold-WebGL-itch.zip' }
if (-not (Test-Path (Join-Path $BuildDir 'index.html'))) {
    Write-Host "[itch] No WebGL build found at $BuildDir (missing index.html)."
    exit 1
}
$BuildDir = (Resolve-Path $BuildDir).Path

# Locate butler before packaging so missing tooling can be reported as a skip.
$butler = $null
$butlerCmd = Get-Command 'butler.exe' -ErrorAction SilentlyContinue
if ($null -ne $butlerCmd) { $butler = $butlerCmd.Source }
if (-not $butler) {
    foreach ($candidate in @(
        (Join-Path $env:LOCALAPPDATA 'butler\butler.exe'),
        (Join-Path $env:USERPROFILE '.local\bin\butler.exe'),
        (Join-Path $env:USERPROFILE 'bin\butler.exe'))) {
        if (Test-Path $candidate) { $butler = $candidate; break }
    }
}
if (-not $butler) {
    Write-Host '[itch] butler was not found. Install it from https://itch.io/docs/butler/ (exit 3: skipped).'
    exit 3
}

if (-not $env:BUTLER_API_KEY) {
    $creds = Join-Path $env:USERPROFILE '.config\itch\butler_creds'
    if (Test-Path $creds) { $env:BUTLER_API_KEY = (Get-Content $creds -Raw).Trim() }
}
if (-not $env:BUTLER_API_KEY) {
    Write-Host '[itch] No BUTLER_API_KEY environment variable and no butler_creds file found (exit 3: skipped).'
    exit 3
}

if (-not $SkipPackage) {
    Write-Host '[itch] Packaging WebGL build for itch.io...'
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $scriptDir 'package-itch.ps1') -BuildDir $BuildDir -OutputZip $OutputZip
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[itch] Packaging failed with exit code $LASTEXITCODE."
        exit 1
    }
}
if (-not (Test-Path $OutputZip)) {
    Write-Host "[itch] Package not found at $OutputZip."
    exit 1
}
$zipPath = (Resolve-Path $OutputZip).Path

if (-not $Version) {
    # Version format: <bundleVersion>+<short git sha>[-dirty], e.g. 1.0.0+171c680
    $baseVersion = '1.0.0'
    $projectSettings = Join-Path $repoRoot 'ProjectSettings\ProjectSettings.asset'
    if (Test-Path $projectSettings) {
        $match = Select-String -Path $projectSettings -Pattern '^\s*bundleVersion:\s*(\S+)' | Select-Object -First 1
        if ($null -ne $match) { $baseVersion = $match.Matches[0].Groups[1].Value }
    }
    $git = Get-Command 'git.exe' -ErrorAction SilentlyContinue
    if ($null -ne $git) {
        Push-Location $repoRoot
        try {
            $sha = (& $git.Source rev-parse --short=7 HEAD 2>$null | Select-Object -First 1)
            $dirty = (& $git.Source status --porcelain 2>$null | Select-Object -First 1)
        }
        finally { Pop-Location }
        if ($sha) {
            $Version = "$baseVersion+$sha" + $(if ($dirty) { '-dirty' } else { '' })
        }
    }
    if (-not $Version) { $Version = "$baseVersion+" + (Get-Date -Format 'yyyyMMdd-HHmm') }
}

# Push the directory whose contents are inside the zip. Butler's diffing and --if-changed are
# exact for directory sources; pushing the zip archive itself creates tiny metadata-only patches.
Write-Host "[itch] Package ready: $zipPath"
Write-Host "[itch] Uploading $BuildDir"
Write-Host "[itch] Target: $Target | Version: $Version$(if ($DryRun) { ' | DRY RUN' } else { '' })"

$pushArgs = @('push', $BuildDir, $Target, '--userversion', $Version, '--if-changed')
if ($DryRun) { $pushArgs += '--dry-run' }
& $butler @pushArgs
if ($LASTEXITCODE -ne 0) {
    Write-Host "[itch] butler push failed with exit code $LASTEXITCODE."
    exit 1
}

if (-not $DryRun) {
    Write-Host '[itch] Channel status:'
    & $butler status $Target
    Write-Host '[itch] Deploy complete: https://neomordred.itch.io/riverhold'
}
exit 0
