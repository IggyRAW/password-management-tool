param(
    [Parameter(Mandatory = $true)][string]$PngPath,
    [Parameter(Mandatory = $true)][string]$IcoPath
)

Add-Type -AssemblyName System.Drawing

$sizes = @(16, 32, 48, 256)
$source = [System.Drawing.Image]::FromFile($PngPath)
$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($ms)

$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$sizes.Count)

$offset = 6 + (16 * $sizes.Count)
$dataList = New-Object System.Collections.Generic.List[byte[]]

foreach ($size in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($source, $size, $size)
    $pngMs = New-Object System.IO.MemoryStream
    $bmp.Save($pngMs, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngBytes = $pngMs.ToArray()
    $dataList.Add($pngBytes)

    $widthByte = if ($size -eq 256) { [byte]0 } else { [byte]$size }
    $heightByte = if ($size -eq 256) { [byte]0 } else { [byte]$size }

    $bw.Write($widthByte)
    $bw.Write($heightByte)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$pngBytes.Length)
    $bw.Write([uint32]$offset)
    $offset += $pngBytes.Length

    $bmp.Dispose()
    $pngMs.Dispose()
}

foreach ($data in $dataList) {
    $bw.Write($data)
}

[System.IO.File]::WriteAllBytes($IcoPath, $ms.ToArray())

$source.Dispose()
$ms.Dispose()
$bw.Dispose()

Write-Host "Created $IcoPath"
