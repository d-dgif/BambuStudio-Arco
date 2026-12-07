param(
    [string]$Variant = 'both'   # kept for compatibility: everything is embedded now
)
# Build the single installer that carries BOTH G-code flavours.
# The music/standard choice happens at install time (radio buttons, or /variant).
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

$csc = @(
    'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) { throw 'csc.exe not found (.NET Framework 4 is required).' }

# ---- WebView2 SDK cache (download once)
$sdkCache = Join-Path $root '_build\webview2'
$coreDll = Join-Path $sdkCache 'Microsoft.Web.WebView2.Core.dll'
$winFormsDll = Join-Path $sdkCache 'Microsoft.Web.WebView2.WinForms.dll'
$loaderDll = Join-Path $sdkCache 'WebView2Loader.dll'
if (-not (Test-Path $coreDll)) {
    Write-Host '[*] downloading WebView2 SDK ...'
    $tmp = Join-Path $env:TEMP ('wv2-' + [guid]::NewGuid().ToString('N').Substring(0, 6))
    New-Item -ItemType Directory -Force -Path $tmp | Out-Null
    $zip = Join-Path $tmp 'wv2.zip'
    Invoke-WebRequest -Uri 'https://www.nuget.org/api/v2/package/Microsoft.Web.WebView2/1.0.2592.51' -OutFile $zip -UseBasicParsing
    Expand-Archive $zip -DestinationPath (Join-Path $tmp 'pkg') -Force
    New-Item -ItemType Directory -Force -Path $sdkCache | Out-Null
    Copy-Item (Join-Path $tmp 'pkg\lib\net462\Microsoft.Web.WebView2.Core.dll') $sdkCache -Force
    Copy-Item (Join-Path $tmp 'pkg\lib\net462\Microsoft.Web.WebView2.WinForms.dll') $sdkCache -Force
    Copy-Item (Join-Path $tmp 'pkg\runtimes\win-x64\native\WebView2Loader.dll') $sdkCache -Force
    Remove-Item $tmp -Recurse -Force
}

# ---- payload: one preset tree + both G-code flavours under gcode/
$python = (Get-Command python -ErrorAction SilentlyContinue)
if (-not $python) { $python = (Get-Command py -ErrorAction SilentlyContinue) }
if (-not $python) { throw 'python not found on PATH (needed by dev\prepare_variants.py).' }
Write-Host '[*] preparing preset payload (both G-code flavours)'
& $python.Source (Join-Path $root 'dev\prepare_variants.py') both
if ($LASTEXITCODE -ne 0) { throw 'payload generation failed' }

$payloadDir = Join-Path $env:TEMP ('parco-payload-' + [guid]::NewGuid().ToString('N').Substring(0, 6))
New-Item -ItemType Directory -Force -Path $payloadDir | Out-Null
Copy-Item (Join-Path $root '_build\music\*') $payloadDir -Recurse -Force

# printer-side config files (beep.cfg / addon.cfg) ride along in the payload too
$cfgOut = Join-Path $payloadDir 'cfg'
New-Item -ItemType Directory -Force -Path $cfgOut | Out-Null
Copy-Item (Join-Path $root 'setup\assets\cfg\*.cfg') $cfgOut -Force

$gcodeDir = Join-Path $payloadDir 'gcode'
New-Item -ItemType Directory -Force -Path $gcodeDir | Out-Null
Copy-Item (Join-Path $root 'dev\start_gcode.txt') (Join-Path $gcodeDir 'start_gcode_music.txt') -Force
Copy-Item (Join-Path $root 'dev\end_gcode.txt')   (Join-Path $gcodeDir 'end_gcode_music.txt')   -Force

# standard flavour = same files with bare STAR lines removed
$dev = Join-Path $root 'dev'
$stdStart = (Get-Content (Join-Path $dev 'start_gcode.txt') -Raw -Encoding UTF8) -split "`r?`n" |
            Where-Object { $_.Trim() -ne 'STAR' }
$stdEnd = (Get-Content (Join-Path $dev 'end_gcode.txt') -Raw -Encoding UTF8) -split "`r?`n" |
          Where-Object { $_.Trim() -ne 'STAR' -and $_.Trim() -ne '' }
[System.IO.File]::WriteAllLines((Join-Path $gcodeDir 'start_gcode_standard.txt'), $stdStart, (New-Object System.Text.UTF8Encoding($false)))
[System.IO.File]::WriteAllLines((Join-Path $gcodeDir 'end_gcode_standard.txt'), $stdEnd, (New-Object System.Text.UTF8Encoding($false)))

$payload = Join-Path $env:TEMP ('parco-payload-' + [guid]::NewGuid().ToString('N').Substring(0, 6) + '.zip')
Compress-Archive -Path (Join-Path $payloadDir '*') -DestinationPath $payload -CompressionLevel Optimal

# ---- compile
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$exe = Join-Path $dist 'BambuStudioArco.exe'
if (Test-Path $exe) { Remove-Item $exe -Force }
& $csc /nologo /target:winexe /codepage:65001 /optimize+ /out:"$exe" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    /r:System.Web.Extensions.dll `
    /r:"$coreDll" /r:"$winFormsDll" `
    /win32icon:"$(Join-Path $root 'setup\assets\setup.ico')" `
    /resource:"$payload",payload.zip `
    /resource:"$(Join-Path $root 'setup\assets\setup.ico')",setup.ico `
    /resource:"$coreDll",Microsoft.Web.WebView2.Core.dll `
    /resource:"$winFormsDll",Microsoft.Web.WebView2.WinForms.dll `
    /resource:"$loaderDll",WebView2Loader.dll `
    (Join-Path $root 'setup\Setup.cs')
if (-not (Test-Path $exe)) { throw 'build failed' }
Remove-Item $payload, $payloadDir -Recurse -Force -ErrorAction SilentlyContinue
Write-Host ("[+] {0}  ({1:N0} KB)" -f (Split-Path $exe -Leaf), ((Get-Item $exe).Length / 1KB))
