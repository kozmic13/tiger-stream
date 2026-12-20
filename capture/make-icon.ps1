$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class IconHandles {
 [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
}
'@
$b=[Drawing.Bitmap]::new(64,64)
$g=[Drawing.Graphics]::FromImage($b)
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([Drawing.Color]::Transparent)
$bg=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(23,31,26))
$green=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(125,219,81))
$pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(125,219,81),4)
$g.FillEllipse($bg,1,1,62,62)
$g.DrawRectangle($pen,13,17,38,27)
$g.FillPolygon($green,[Drawing.Point[]]@([Drawing.Point]::new(28,23),[Drawing.Point]::new(28,38),[Drawing.Point]::new(40,30)))
$g.DrawLine($pen,25,50,39,50)
$g.DrawLine($pen,32,44,32,50)
$h=$b.GetHicon()
try {
 $i=[Drawing.Icon]::FromHandle($h).Clone()
 $file=[IO.File]::Create((Join-Path $PSScriptRoot 'TigerStream.ico'))
 try {$i.Save($file)} finally {$file.Dispose();$i.Dispose()}
} finally {[void][IconHandles]::DestroyIcon($h);$pen.Dispose();$green.Dispose();$bg.Dispose();$g.Dispose();$b.Dispose()}
