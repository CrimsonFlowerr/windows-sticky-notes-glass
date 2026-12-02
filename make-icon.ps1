param([Parameter(Mandatory = $true)][string]$Path)
Add-Type -AssemblyName System.Drawing
$sizes = @(16, 32, 48, 64)
$images = foreach ($size in $sizes) {
    $bitmap = [Drawing.Bitmap]::new($size, $size)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.ScaleTransform($size / 64.0, $size / 64.0)
    $paper = [Drawing.Drawing2D.GraphicsPath]::new()
    $paper.AddArc(5, 5, 24, 24, 180, 90)
    $paper.AddArc(35, 5, 24, 24, 270, 90)
    $paper.AddLine(59, 17, 59, 40)
    $paper.AddLine(59, 40, 40, 59)
    $paper.AddArc(5, 35, 24, 24, 90, 90)
    $paper.CloseFigure()
    $edge = [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#76608E'), 3)
    $glass = [Drawing.Drawing2D.LinearGradientBrush]::new(
        [Drawing.Rectangle]::new(5, 5, 54, 54),
        [Drawing.ColorTranslator]::FromHtml('#FBF2FF'),
        [Drawing.ColorTranslator]::FromHtml('#C9AEEC'), 52.0)
    $graphics.FillPath($glass, $paper)
    $graphics.DrawPath($edge, $paper)
    $fold = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#F4E3F9'))
    $graphics.FillPolygon($fold, [Drawing.Point[]]@([Drawing.Point]::new(40, 58),
        [Drawing.Point]::new(40, 40), [Drawing.Point]::new(58, 40)))
    $graphics.DrawLines($edge, [Drawing.Point[]]@([Drawing.Point]::new(40, 58),
        [Drawing.Point]::new(40, 40), [Drawing.Point]::new(58, 40)))
    $heart = [Drawing.Drawing2D.GraphicsPath]::new()
    $heart.AddBezier(29, 23, 16, 11, 9, 29, 21, 36)
    $heart.AddLine(21, 36, 29, 43)
    $heart.AddBezier(29, 43, 54, 26, 37, 13, 29, 23)
    $heart.CloseFigure()
    $pink = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#AA5A8B'))
    $graphics.FillPath($pink, $heart)
    $stream = [IO.MemoryStream]::new()
    $bitmap.Save($stream, [Drawing.Imaging.ImageFormat]::Png)
    [pscustomobject]@{ Size = $size; Bytes = $stream.ToArray() }
    foreach ($resource in @($stream, $pink, $heart, $fold, $glass, $edge, $paper, $graphics, $bitmap)) {
        $resource.Dispose()
    }
}

$writer = [IO.BinaryWriter]::new([IO.File]::Create($Path))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$images.Count)
    $offset = 6 + 16 * $images.Count
    foreach ($image in $images) {
        $writer.Write([byte]$image.Size)
        $writer.Write([byte]$image.Size)
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$image.Bytes.Length)
        $writer.Write([uint32]$offset)
        $offset += $image.Bytes.Length
    }
    foreach ($image in $images) { $writer.Write([byte[]]$image.Bytes) }
} finally {
    $writer.Dispose()
}
