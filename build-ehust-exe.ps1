param(
    [switch]$LaunchAfterBuild,
    [switch]$CreateDesktopShortcut
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$DeskDir = Join-Path $Root "desktop_win"
$OutExe = Join-Path $Root "eHUST_v2.exe"

Write-Host "=== [eHUST v2] Building native Windows executable ===" -ForegroundColor Cyan

$cscCandidates = @(
    "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
$csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) {
    throw "Khong tim thay csc.exe (.NET Framework 4.x) tren Windows."
}

$srcCs = Join-Path $DeskDir "Program.cs"
$manifest = Join-Path $DeskDir "app.manifest"
$ico = Join-Path $DeskDir "ehust.ico"
$bundle = Join-Path $DeskDir "web_bundle.zip"

foreach ($req in @($srcCs, $manifest, $ico, $bundle)) {
    if (-not (Test-Path $req)) {
        throw "Thieu tep bat buoc: $req"
    }
}

# Stop existing eHUST_v2.exe if running so overwrite succeeds
Get-Process -Name "eHUST_v2" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/out:$OutExe",
    "/win32manifest:$manifest",
    "/win32icon:$ico",
    "/resource:$bundle,web_bundle.zip",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.IO.Compression.dll",
    "/r:System.IO.Compression.FileSystem.dll",
    $srcCs
)

& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Bien dich eHUST_v2.exe that bai (exit code $LASTEXITCODE)."
}

$sizeKB = [Math]::Round((Get-Item $OutExe).Length / 1KB, 1)
Write-Host "[OK] Built: $OutExe ($sizeKB KB)" -ForegroundColor Green

if ($CreateDesktopShortcut) {
    $desktop = [Environment]::GetFolderPath("Desktop")
    $lnkPath = Join-Path $desktop "eHUST v2.lnk"
    $wsh = New-Object -ComObject WScript.Shell
    $sc = $wsh.CreateShortcut($lnkPath)
    $sc.TargetPath = $OutExe
    $sc.WorkingDirectory = $Root
    $sc.IconLocation = "$OutExe,0"
    $sc.Description = "eHUST v2 - Thoi khoa bieu HK 2026.2"
    $sc.Save()
    Write-Host "[OK] Shortcut created: $lnkPath" -ForegroundColor Green
}

if ($LaunchAfterBuild) {
    Start-Process -FilePath $OutExe
    Write-Host "[OK] Launched eHUST_v2.exe" -ForegroundColor Cyan
}
