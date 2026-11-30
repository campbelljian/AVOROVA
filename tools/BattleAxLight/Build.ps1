param([string]$OutputPath)
$ErrorActionPreference = 'Stop'
$toolRoot = $PSScriptRoot
if (-not $OutputPath) { $OutputPath = Join-Path $toolRoot 'BattleAxLight.exe' }
$compiler = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Windows .NET Framework x64 compiler not found.' }
$sources = @('Program.cs', 'Settings.cs', 'Lighting.cs', 'Effects.cs', 'EffectEngine.cs', 'Theme.cs', 'ColorPicker.cs', 'MainForm.cs') | ForEach-Object { Join-Path $toolRoot ('src\' + $_) }
$icon = Join-Path $toolRoot 'BattleAxLight.ico'
$iconSource = Join-Path $toolRoot 'assets\app-icon.png'
if ((Test-Path -LiteralPath $iconSource) -and (-not (Test-Path -LiteralPath $icon) -or (Get-Item -LiteralPath $iconSource).LastWriteTimeUtc -gt (Get-Item -LiteralPath $icon).LastWriteTimeUtc)) {
    Add-Type -AssemblyName System.Drawing
    $source = [Drawing.Image]::FromFile($iconSource)
    $sizes = @(16,20,24,32,40,48,64,128,256)
    $images = [Collections.Generic.List[byte[]]]::new()
    try {
        foreach ($size in $sizes) {
            $bitmap = [Drawing.Bitmap]::new($size,$size,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
            $graphics = [Drawing.Graphics]::FromImage($bitmap)
            $png = [IO.MemoryStream]::new()
            try {
                $graphics.Clear([Drawing.Color]::Transparent)
                $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $graphics.DrawImage($source,[Drawing.Rectangle]::new(0,0,$size,$size))
                $bitmap.Save($png,[Drawing.Imaging.ImageFormat]::Png)
                $images.Add($png.ToArray())
            } finally { $png.Dispose(); $graphics.Dispose(); $bitmap.Dispose() }
        }
        $writer = [IO.BinaryWriter]::new([IO.File]::Create($icon))
        try {
            $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
            $offset = 6 + 16 * $sizes.Count
            for ($i=0;$i -lt $sizes.Count;$i++) {
                $dimension = if ($sizes[$i] -eq 256) { 0 } else { $sizes[$i] }
                $writer.Write([byte]$dimension); $writer.Write([byte]$dimension); $writer.Write([byte]0); $writer.Write([byte]0)
                $writer.Write([uint16]1); $writer.Write([uint16]32); $writer.Write([uint32]$images[$i].Length); $writer.Write([uint32]$offset)
                $offset += $images[$i].Length
            }
            foreach ($bytes in $images) { $writer.Write([byte[]]$bytes) }
        } finally { $writer.Dispose() }
    } finally { $source.Dispose() }
}
if (-not (Test-Path -LiteralPath $icon)) { throw 'Application icon and source image are missing.' }
$arguments = @('/nologo', '/target:winexe', '/platform:x64', '/optimize+', '/utf8output', '/codepage:65001', '/warn:4', '/reference:System.dll', '/reference:System.Core.dll', '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll', '/reference:System.Web.Extensions.dll', ('/win32manifest:' + (Join-Path $toolRoot 'src\app.manifest')), ('/out:' + $OutputPath))
if (Test-Path -LiteralPath $icon) { $arguments += '/win32icon:' + $icon }
& $compiler @arguments @sources
if ($LASTEXITCODE -ne 0) { throw ('Compiler exit code ' + $LASTEXITCODE) }
Get-Item -LiteralPath $OutputPath | Select-Object FullName, Length
