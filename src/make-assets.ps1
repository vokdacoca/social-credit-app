param([Parameter(Mandatory)][string]$Source)
# Builds background.jpg (white bars cropped off) and app.ico from the source picture.
Add-Type -AssemblyName PresentationCore, System.Drawing

$stream = [IO.File]::OpenRead($Source)
$frame = [Windows.Media.Imaging.BitmapDecoder]::Create($stream, 'None', 'OnLoad').Frames[0]
$enc = New-Object Windows.Media.Imaging.PngBitmapEncoder
$enc.Frames.Add($frame)
$mem = New-Object IO.MemoryStream
$enc.Save($mem)
$stream.Close()
$full = [Drawing.Image]::FromStream($mem)

function New-Crop($x, $y, $w, $h, $outW, $outH) {
    $bmp = New-Object Drawing.Bitmap $outW, $outH
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $dest = New-Object Drawing.Rectangle 0, 0, $outW, $outH
    $g.DrawImage($full, $dest, $x, $y, $w, $h, [Drawing.GraphicsUnit]::Pixel)
    $g.Dispose()
    $bmp
}

$codec = [Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$ep = New-Object Drawing.Imaging.EncoderParameters 1
$ep.Param[0] = New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality), 88L
(New-Crop 0 121 1280 718 1280 718).Save("$PSScriptRoot\background.jpg", $codec, $ep)

# Icon: the face and thumb, readable even at 16 px. PNG-compressed entries.
$sizes = 16, 24, 32, 48, 64, 256
$blobs = foreach ($s in $sizes) {
    $m = New-Object IO.MemoryStream
    (New-Crop 790 358 480 480 $s $s).Save($m, [Drawing.Imaging.ImageFormat]::Png)
    , $m.ToArray()
}
$w = New-Object IO.BinaryWriter ([IO.File]::Create("$PSScriptRoot\app.ico"))
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $b = [byte]($sizes[$i] % 256)
    $w.Write($b); $w.Write($b); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([int16]1); $w.Write([int16]32)
    $w.Write([int]$blobs[$i].Length); $w.Write([int]$offset)
    $offset += $blobs[$i].Length
}
foreach ($blob in $blobs) { $w.Write([byte[]]$blob) }
$w.Close()
