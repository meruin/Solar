# Builds Solar Setup.exe. Needs the unpacked engine and WebView2 files:
#   .\build.ps1 -Engine <folder with prismlauncher.exe, version 12> -WebView <unpacked Microsoft.Web.WebView2 package>
param([Parameter(Mandatory)][string]$Engine, [Parameter(Mandatory)][string]$WebView, [string]$Out = "$PSScriptRoot\build")
$ErrorActionPreference = 'Stop'; Add-Type -AssemblyName System.Drawing, System.IO.Compression, System.IO.Compression.FileSystem
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"; $src = "$PSScriptRoot\app"; $stage = "$Out\Solar"
New-Item -ItemType Directory -Force $stage, "$stage\engine", "$stage\ui" | Out-Null

# icon: the same drawing as ui\img\solar.svg
$png = foreach ($n in 256, 128, 64, 48, 32, 24, 20, 16) {
  $b = New-Object Drawing.Bitmap $n, $n; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.ScaleTransform($n / 64, $n / 64)
  $p = New-Object Drawing.Drawing2D.GraphicsPath; $p.AddArc(2, 2, 34, 34, 180, 90); $p.AddArc(28, 2, 34, 34, 270, 90); $p.AddArc(28, 28, 34, 34, 0, 90); $p.AddArc(2, 28, 34, 34, 90, 90); $p.CloseFigure()
  $l = New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.PointF 0, 0), (New-Object Drawing.PointF 64, 64), ([Drawing.Color]::White), ([Drawing.Color]::Black); $c = New-Object Drawing.Drawing2D.ColorBlend 3
  $c.Colors = [Drawing.ColorTranslator]::FromHtml('#ffd76a'), [Drawing.ColorTranslator]::FromHtml('#ff9a3c'), [Drawing.ColorTranslator]::FromHtml('#e8467c'); $c.Positions = 0, 0.48, 1; $l.InterpolationColors = $c; $g.FillPath($l, $p)
  $g.FillEllipse([Drawing.Brushes]::White, 20.5, 20.5, 23, 23); $w = New-Object Drawing.Pen ([Drawing.Color]::White), $(if ($n -le 24) { 5 } else { 3.6 }); $w.StartCap = $w.EndCap = 'Round'; $g.TranslateTransform(32, 32); $g.RotateTransform(-28); $g.DrawArc($w, -23, -8.5, 46, 17, 20, 262); $g.ResetTransform(); $g.ScaleTransform($n / 64, $n / 64); $g.FillEllipse([Drawing.Brushes]::White, 46.8, 14.8, 8.4, 8.4)
  $m = New-Object IO.MemoryStream; $b.Save($m, 'Png'); $g.Dispose(); $b.Dispose(); , @($n, $m.ToArray())
}
$ico = New-Object IO.MemoryStream; $bw = New-Object IO.BinaryWriter $ico; $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$png.Count); $at = 6 + 16 * $png.Count
foreach ($i in $png) { $bw.Write([byte]($i[0] % 256)); $bw.Write([byte]($i[0] % 256)); $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$i[1].Length); $bw.Write([uint32]$at); $at += $i[1].Length }; foreach ($i in $png) { $bw.Write([byte[]]$i[1]) }; [IO.File]::WriteAllBytes("$Out\solar.ico", $ico.ToArray())

$lib = (Get-ChildItem "$WebView\lib" -Directory | Where-Object Name -like 'net4*' | Select-Object -First 1).FullName
Copy-Item "$lib\Microsoft.Web.WebView2.Core.dll", "$lib\Microsoft.Web.WebView2.WinForms.dll", "$WebView\runtimes\win-x64\native\WebView2Loader.dll" $stage -Force
$common = '/nologo', '/optimize+', '/platform:x64', '/target:winexe', '/codepage:65001', "/win32icon:$Out\solar.ico", "/win32manifest:$src\app.manifest", '/r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,Microsoft.CSharp.dll'
& $csc $common "/r:$stage\Microsoft.Web.WebView2.Core.dll" "/r:$stage\Microsoft.Web.WebView2.WinForms.dll" "/lib:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF" '/r:System.Web.Extensions.dll,System.Management.dll,Microsoft.VisualBasic.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll' "/out:$stage\Solar.exe" "$src\Program.cs" "$src\Engine.cs" "$src\Files.cs"; if ($LASTEXITCODE) { throw 'Solar.exe did not compile' }
& $csc $common '/r:System.IO.Compression.dll,System.IO.Compression.FileSystem.dll' "/out:$stage\Uninstall.exe" "$src\Setup.cs" "$src\SetupWindow.cs"; if ($LASTEXITCODE) { throw 'Uninstall.exe did not compile' }
Copy-Item "$PSScriptRoot\ui\*" "$stage\ui" -Recurse -Force; Copy-Item "$PSScriptRoot\licenses" $stage -Recurse -Force; Get-ChildItem $Engine | Where-Object Name -notin 'uninstall.exe', 'prismlauncher_updater.exe', 'portable.txt', 'vc_redist' | Copy-Item -Destination "$stage\engine" -Recurse -Force # without the updater Prism does not try to update itself
if (-not (Test-Path "$stage\engine\prismlauncher.exe")) { 'Compiled. The engine is missing, so no installer was made.'; return }
$zip = "$Out\payload.zip"; if (Test-Path $zip) { Remove-Item -LiteralPath $zip }; [IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip)
& $csc $common '/r:System.IO.Compression.dll,System.IO.Compression.FileSystem.dll' "/resource:$zip,payload.zip" "/out:$Out\Solar Setup.exe" "$src\Setup.cs" "$src\SetupWindow.cs"; if ($LASTEXITCODE) { throw 'The installer did not compile' }
"Built $Out\Solar Setup.exe, $([math]::Round((Get-Item "$Out\Solar Setup.exe").Length / 1MB)) MB"
