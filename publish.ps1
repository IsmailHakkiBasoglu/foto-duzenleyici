$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$dist = Join-Path $PSScriptRoot 'dist'

function Check($what) { if ($LASTEXITCODE -ne 0) { throw "$what başarısız (çıkış $LASTEXITCODE)" } }

# Yeni arayüz (FotoDuzenleyici.Desktop). Kısayollar, sağ tık menüsü ve eski kurulumlar FotoDuzenleyici.exe adını bekler.
function Publish-App($dir, $what, [string[]]$extra = @()) {
    if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
    dotnet publish FotoDuzenleyici.Desktop -c Release -o $dir -r win-x64 --self-contained true -p:DebugType=none @extra; Check $what
    Rename-Item (Join-Path $dir 'FotoDuzenleyici.Desktop.exe') 'FotoDuzenleyici.exe'
    Get-ChildItem $dir -Filter *.pdb | Remove-Item
    if (-not (Test-Path (Join-Path $dir 'libvlc\win-x64\libvlc.dll'))) { throw 'libvlc.dll yayın klasöründe yok' }
    Get-ChildItem (Join-Path $dir 'libvlc') -Filter *.lib -Recurse | Remove-Item
}

# 1) Taşınabilir zip: tek dosyalı uygulama ve yanında VLC (libvlc klasörü).
$out = Join-Path $dist 'FotoDuzenleyici'
Publish-App $out 'Uygulama yayını' @('-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true', '-p:EnableCompressionInSingleFile=true')
Copy-Item README.md, LICENSE, CHANGELOG.md $out
$zip = Join-Path $dist 'FotoDuzenleyici-win-x64.zip'
if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive -Path "$out\*" -DestinationPath $zip
Write-Host "Hazir: $zip"

# 2) Kurulum klasörü: uygulama ve komut satırı (fotoduzenle) aynı klasörde, .NET dosyalarını paylaşır.
$setup = Join-Path $dist 'setup'
Publish-App $setup 'Kurulum için uygulama yayını'
dotnet publish FotoDuzenleyici.Cli -c Release -o $setup -r win-x64 --self-contained true -p:DebugType=none; Check 'Komut satırı yayını'
Get-ChildItem $setup -Filter *.pdb | Remove-Item

# 3) Setup.exe (Inno Setup 6 kuruluysa).
$csproj = [xml](Get-Content FotoDuzenleyici.Desktop\FotoDuzenleyici.Desktop.csproj -Encoding utf8)
$ver = @($csproj.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ })[0]
$iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
          "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { Write-Warning 'Inno Setup 6 bulunamadı; Setup.exe derlenmedi (zip hazır).'; return }
& $iscc /Qp "/DAppVersion=$ver" "/DSourceDir=$setup" "/DOutputDir=$dist" installer\FotoDuzenleyici.iss; Check 'Setup.exe derlemesi'
Write-Host "Hazir: $(Join-Path $dist "FotoDuzenleyici-Setup-$ver.exe")"
