param(
    [int]$Port = 8088
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$PwaDir = Join-Path $Root "ios_pwa"

$ip = (Get-NetIPAddress -AddressFamily IPv4 |
    Where-Object { $_.IPAddress -match '^(192\.168\.|10\.|172\.(1[6-9]|2[0-9]|3[0-1])\.)' -and $_.PrefixOrigin -ne 'WellKnown' } |
    Select-Object -First 1 -ExpandProperty IPAddress)

if (-not $ip) { $ip = "127.0.0.1" }

Write-Host "=== eHUST v2 LAN Server for iPhone ===" -ForegroundColor Cyan
Write-Host "Mo Safari tren iPhone (cung Wi-Fi voi laptop) va vao:" -ForegroundColor Yellow
Write-Host "  http://${ip}:${Port}/" -ForegroundColor Green
Write-Host "Nhan Ctrl+C de dung server." -ForegroundColor Gray

$py = Get-Command python -ErrorAction SilentlyContinue
if ($py) {
    & python -m http.server $Port --bind 0.0.0.0 --directory $PwaDir
} else {
    throw "Khong tim thay Python. Hay cai Python hoac day thu muc ios_pwa len GitHub Pages."
}
