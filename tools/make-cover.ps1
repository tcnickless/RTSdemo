param(
    [string]$HeroArt = '',
    [string]$OutDir = ''
)

# Builds the itch.io cover (315:250 / 1.26:1) for Riverhold from a clean in-game hero shot.
# Outputs 1260x1000 upload, 630x500 recommended cover, and 315x250 minimum-size preview.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = (Resolve-Path (Join-Path $scriptDir '..')).Path
if (-not $HeroArt) { $HeroArt = Join-Path $repoRoot 'docs\itch\hero-art.png' }
if (-not $OutDir) { $OutDir = Join-Path $repoRoot 'docs\itch' }
if (-not (Test-Path $HeroArt)) { throw "Hero art not found: $HeroArt" }
$OutDir = (Resolve-Path $OutDir).Path

$W = 1260
$H = 1000
$BandH = 300
$ArtH = $H - $BandH

$navyTop = [System.Drawing.Color]::FromArgb(255, 7, 16, 30)
$navyBottom = [System.Drawing.Color]::FromArgb(255, 19, 42, 74)
$ivory = [System.Drawing.Color]::FromArgb(255, 243, 247, 252)
$gold = [System.Drawing.Color]::FromArgb(255, 242, 199, 102)
$paleBlue = [System.Drawing.Color]::FromArgb(255, 183, 203, 228)
$mutedBlue = [System.Drawing.Color]::FromArgb(255, 140, 166, 200)

$fmt = [System.Drawing.StringFormat]::GenericTypographic.Clone()
$fmt.FormatFlags = $fmt.FormatFlags -bor [System.Drawing.StringFormatFlags]::MeasureTrailingSpaces -bor [System.Drawing.StringFormatFlags]::NoWrap

function Measure-Spaced {
    param($Graphics, [string]$Text, $Font, [single]$Spacing)
    [single]$total = 0
    foreach ($ch in $Text.ToCharArray()) {
        $total += $Graphics.MeasureString([string]$ch, $Font, 10000, $fmt).Width
    }
    if ($Text.Length -gt 1) { $total += $Spacing * ($Text.Length - 1) }
    return $total
}

function Draw-Spaced {
    param($Graphics, [string]$Text, $Font, $Brush, [single]$Spacing, [single]$CenterX, [single]$Top)
    [single]$width = Measure-Spaced $Graphics $Text $Font $Spacing
    [single]$x = $CenterX - $width / 2.0
    foreach ($ch in $Text.ToCharArray()) {
        $s = [string]$ch
        $Graphics.DrawString($s, $Font, $Brush, [single]$x, [single]$Top, $fmt)
        $x += $Graphics.MeasureString($s, $Font, 10000, $fmt).Width + $Spacing
    }
}

$bmp = New-Object System.Drawing.Bitmap $W, $H
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$g.Clear($navyTop)

# ---------------- Title band ----------------
$bandRect = New-Object System.Drawing.Rectangle 0, 0, $W, $BandH
$bandBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $bandRect, $navyTop, $navyBottom, 90
$g.FillRectangle($bandBrush, $bandRect)

# Subtle crossed-river motif behind the title (very low contrast).
$motif = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(16, 86, 156, 214))
$g.FillRectangle($motif, [single]560, [single]0, [single]46, [single]$BandH)
$g.FillRectangle($motif, [single]0, [single]176, [single]$W, [single]34)
$motif.Dispose()

$goldBrush = New-Object System.Drawing.SolidBrush $gold
$ivoryBrush = New-Object System.Drawing.SolidBrush $ivory
$paleBrush = New-Object System.Drawing.SolidBrush $paleBlue
$shadowBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(135, 0, 0, 0))

# Small gold bar.
$g.FillRectangle($goldBrush, [single](($W - 72) / 2), [single]22, [single]72, [single]5)

# Eyebrow.
$eyebrowFont = New-Object System.Drawing.Font 'Segoe UI', 19, ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
Draw-Spaced $g 'REAL-TIME STRATEGY SKIRMISH' $eyebrowFont $goldBrush 4.6 ($W / 2.0) 38

# Fit the big serif title to the safe width.
$titleText = 'RIVERHOLD'
$titleSize = 144
$titleFont = $null
do {
    if ($null -ne $titleFont) { $titleFont.Dispose() }
    $titleFont = New-Object System.Drawing.Font 'Georgia', $titleSize, ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
    $titleWidth = Measure-Spaced $g $titleText $titleFont 6.0
    if ($titleWidth -le 1100) { break }
    $titleSize -= 2
} while ($titleSize -gt 80)

$titleTop = 66
Draw-Spaced $g $titleText $titleFont $shadowBrush 6.0 ($W / 2.0) ($titleTop + 6)
Draw-Spaced $g $titleText $titleFont $ivoryBrush 6.0 ($W / 2.0) $titleTop

# Thin ornamental rule below the title.
$ruleY = 216
$ruleBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(120, 242, 199, 102))
$g.FillRectangle($ruleBrush, [single](($W - 260) / 2), [single]$ruleY, [single]260, [single]2)
$diamond = New-Object System.Drawing.PointF[] 3
$diamond[0] = New-Object System.Drawing.PointF (($W / 2.0), ($ruleY - 5))
$diamond[1] = New-Object System.Drawing.PointF (($W / 2.0 + 8), ($ruleY + 1))
$diamond[2] = New-Object System.Drawing.PointF (($W / 2.0), ($ruleY + 7))
# Keep the rule clean and symmetric; skip the diamond to avoid lopsided geometry.

# Tagline.
$taglineFont = New-Object System.Drawing.Font 'Segoe UI', 22, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
Draw-Spaced $g 'CROSSED RIVERS. FOUR REALMS. ONE SURVIVOR.' $taglineFont $paleBrush 2.4 ($W / 2.0) 238

# Gold rule between title band and artwork.
$dividerBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Rectangle 0, ($BandH - 4), $W, 4), ([System.Drawing.Color]::FromArgb(255, 150, 112, 48)), $gold, 0
$g.FillRectangle($dividerBrush, [single]0, [single]($BandH - 4), [single]$W, [single]4)

# ---------------- Hero artwork ----------------
$art = [System.Drawing.Image]::FromFile($HeroArt)
$g.DrawImage($art, (New-Object System.Drawing.Rectangle 0, $BandH, $W, $ArtH))
$art.Dispose()

# Soft fade at the top/bottom of the art so it melts into the layout.
$topFade = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Rectangle 0, $BandH, $W, 54), ([System.Drawing.Color]::FromArgb(105, 7, 16, 30)), ([System.Drawing.Color]::FromArgb(0, 7, 16, 30)), 90
$g.FillRectangle($topFade, [single]0, [single]$BandH, [single]$W, [single]54)
$bottomFade = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Rectangle 0, ($H - 70), $W, 70), ([System.Drawing.Color]::FromArgb(0, 4, 10, 20)), ([System.Drawing.Color]::FromArgb(110, 4, 10, 20)), 90
$g.FillRectangle($bottomFade, [single]0, [single]($H - 70), [single]$W, [single]70)

# ---------------- Save sizes ----------------
$out1260 = Join-Path $OutDir 'itch-cover-1260x1000.png'
$bmp.Save($out1260, [System.Drawing.Imaging.ImageFormat]::Png)

function Save-Scaled {
    param($Source, [int]$Width, [int]$Height, [string]$Path)
    $scaled = New-Object System.Drawing.Bitmap $Width, $Height
    $sg = [System.Drawing.Graphics]::FromImage($scaled)
    $sg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $sg.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $sg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $sg.DrawImage($Source, 0, 0, $Width, $Height)
    $sg.Dispose()
    $scaled.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    $scaled.Dispose()
}

Save-Scaled $bmp 630 500 (Join-Path $OutDir 'itch-cover-630x500.png')
Save-Scaled $bmp 315 250 (Join-Path $OutDir 'itch-cover-315x250.png')

$g.Dispose()
$bmp.Dispose()
$eyebrowFont.Dispose(); $titleFont.Dispose(); $taglineFont.Dispose()
$fmt.Dispose()

Get-ChildItem $OutDir -Filter 'itch-cover-*.png' | ForEach-Object {
    Write-Host ("{0}  ({1} KB)" -f $_.Name, [math]::Round($_.Length / 1KB))
}
