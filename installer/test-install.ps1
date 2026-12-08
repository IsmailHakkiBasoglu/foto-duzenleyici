# Setup.exe'yi sessizce bu kullanıcıya kurar, denetler, kaldırır, yeniden denetler. CI'de çalışır.
# Elle: powershell -File installer\test-install.ps1 dist\FotoDuzenleyici-Setup-x.y.z.exe [-Previous eski-Setup.exe]
# -Previous verilirse önce o (ör. son yayınlanan sürüm) kurulur: yeni sürüm üzerine kurulunca ayarlar kalmalı.
# DİKKAT: Aynı makinede kurulu bir Foto Düzenleyici varsa onu kaldırır.
param([Parameter(Mandatory)][string]$Setup, [string]$Previous)
$ErrorActionPreference = 'Stop'

$guid = '{8F3C2A51-6B7E-4D2A-9C41-5E0D7A3B9F12}_is1'
$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$guid"
$menuKeys = 'HKCU:\Software\Classes\Directory\shell\FotoDuzenleyici', 'HKCU:\Software\Classes\Drive\shell\FotoDuzenleyici'
$settings = Join-Path $env:LOCALAPPDATA 'FotoDuzenleyici'

function Fail($m) { throw "KURULUM TESTİ: $m" }
function UserPath { (Get-ItemProperty HKCU:\Environment -ErrorAction SilentlyContinue).Path }

function Install([string]$exe = $Setup) {
    $p = Start-Process $exe -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/CURRENTUSER',
        '/TASKS=desktopicon,contextmenu,addtopath' -Wait -PassThru
    if ($p.ExitCode -ne 0) { Fail "kurulum çıkış kodu $($p.ExitCode)" }
}

# Önceki sürümün üzerine kurulum: ayar klasörü korunmalı.
if ($Previous) {
    Install $Previous
    New-Item -ItemType Directory -Force $settings | Out-Null
    Set-Content (Join-Path $settings 'test-onceki-surum.txt') 'kalmali'
    Write-Host "Önceki sürüm kuruldu: $Previous"
}

# Kurulum iki kez: güncelleme senaryosu, PATH girdisi tek kalmalı.
Install
Install

if ($Previous) {
    if (-not (Test-Path (Join-Path $settings 'test-onceki-surum.txt'))) { Fail 'önceki sürümün üzerine kurulum ayarları sildi' }
    Remove-Item (Join-Path $settings 'test-onceki-surum.txt')
}

$app = (Get-ItemProperty $uninstallKey).InstallLocation.TrimEnd('\')
if (-not $app) { Fail 'Program Ekle/Kaldır kaydı yok' }
Write-Host "Kuruldu: $app"
foreach ($f in 'FotoDuzenleyici.exe', 'fotoduzenle.exe', 'README.md', 'LICENSE', 'unins000.exe') {
    if (-not (Test-Path (Join-Path $app $f))) { Fail "$f yok" }
}
# VLC kurulan yerde yüklendi ve eklenti listesini yazdı mı (kurulumun son adımı).
if (-not (Test-Path (Join-Path $app 'libvlc\win-x64\plugins\plugins.dat'))) { Fail 'VLC eklenti listesi yazılmadı' }
# Eski WPF arayüzünün dosyaları (0.7.0 ve öncesi) üzerine kurulumda temizlenmeli.
foreach ($f in 'FotoDuzenleyici.dll', 'PresentationFramework.dll', 'Wpf.Ui.dll', 'wpfgfx_cor3.dll', 'System.Windows.Forms.dll', 'tr') {
    if (Test-Path (Join-Path $app $f)) { Fail "eski sürümden kaldı: $f" }
}
if ((Get-ItemProperty $uninstallKey).DisplayVersion -notmatch '^\d+\.\d+\.\d+') { Fail 'DisplayVersion yok' }

foreach ($k in $menuKeys) {
    $cmd = (Get-ItemProperty "$k\command").'(default)'
    if ($cmd -ne "`"$app\FotoDuzenleyici.exe`" `"%1`"") { Fail "sağ tık komutu yanlış: $cmd" }
}

$hits = @((UserPath) -split ';' | Where-Object { $_.TrimEnd('\') -ieq $app }).Count
if ($hits -ne 1) { Fail "PATH'te $hits kez" }

$desktop = [Environment]::GetFolderPath('Desktop')
if (-not (Get-ChildItem $desktop -Filter 'Foto*.lnk')) { Fail 'masaüstü kısayolu yok' }
$menu = Join-Path ([Environment]::GetFolderPath('Programs')) ''
if (-not (Get-ChildItem $menu -Filter 'Foto*.lnk')) { Fail 'Başlat menüsü kısayolu yok' }

& (Join-Path $app 'fotoduzenle.exe') --verify-backup (Join-Path $env:TEMP 'fd-olmayan-yedek') | Out-Null
if ($LASTEXITCODE -ne 2) { Fail "fotoduzenle çıkış kodu $LASTEXITCODE (2 beklenirdi)" }

# Arayüz açılıyor mu: başlangıçta çöken bir sürüm (ör. eksik kaynak, tema hatası) burada yakalanır.
$gui = Start-Process (Join-Path $app 'FotoDuzenleyici.exe') -PassThru
Start-Sleep 10
if ($gui.HasExited) { Fail "uygulama açılışta kapandı (çıkış kodu $($gui.ExitCode))" }
Stop-Process -Id $gui.Id -Force
$gui.WaitForExit(10000) | Out-Null

# Kaldırma: ayar klasörü sessiz kaldırmada kalmalı.
New-Item -ItemType Directory -Force $settings | Out-Null
Set-Content (Join-Path $settings 'test-isareti.txt') 'kalmali'
Start-Process (Join-Path $app 'unins000.exe') -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -Wait
# Kaldırıcı kendini geçici klasöre kopyalayıp oradan sürer: bitmesini bekle.
$end = (Get-Date).AddSeconds(90)
while ((Test-Path $uninstallKey) -and (Get-Date) -lt $end) { Start-Sleep 1 }
Start-Sleep 2

if (Test-Path $uninstallKey) { Fail 'kaldırma kaydı silinmedi' }
if (Test-Path (Join-Path $app 'FotoDuzenleyici.exe')) { Fail 'uygulama dosyası kaldı' }
if (Test-Path (Join-Path $app 'libvlc')) { Fail 'libvlc klasörü kaldı' }
foreach ($k in $menuKeys) { if (Test-Path $k) { Fail "sağ tık kaydı kaldı: $k" } }
if (@((UserPath) -split ';' | Where-Object { $_.TrimEnd('\') -ieq $app }).Count) { Fail 'PATH girdisi kaldı' }
if (Get-ChildItem $desktop -Filter 'Foto*.lnk') { Fail 'masaüstü kısayolu kaldı' }
if (-not (Test-Path (Join-Path $settings 'test-isareti.txt'))) { Fail 'sessiz kaldırma ayarları sildi' }
Remove-Item (Join-Path $settings 'test-isareti.txt')

Write-Host 'Kurulum testi geçti: (önceki sürüm,) kur (2 kez), denetle, aç, kaldır, denetle.'
# fotoduzenle denetiminden kalan çıkış kodu (2) adımı başarısız saydırmasın.
exit 0
