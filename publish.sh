#!/bin/bash
# Mac paketi (Apple Silicon): dist/mac/Foto Düzenleyici.app ve dist/mac/fotoduzenle (komut satırı).
# İmza ad-hoc: paket bu makinede derlenip kullanılır, indirilip dağıtılmaz.
set -euo pipefail
cd "$(dirname "$0")"

out=dist/mac
app="$out/Foto Düzenleyici.app"
bin="$app/Contents/MacOS"
res="$app/Contents/Resources"
ver=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' FotoDuzenleyici.Desktop/FotoDuzenleyici.Desktop.csproj)

rm -rf "$out"
mkdir -p "$bin" "$res"

# 1) Uygulama
dotnet publish FotoDuzenleyici.Desktop -c Release -r osx-arm64 --self-contained true -p:DebugType=none -o "$bin"
cp installer/macos/app.icns "$res/app.icns"
cp LICENSE "$res/"
cp installer/macos/Info.plist "$app/Contents/Info.plist"
plutil -replace CFBundleShortVersionString -string "$ver" "$app/Contents/Info.plist"
plutil -replace CFBundleVersion -string "$ver" "$app/Contents/Info.plist"

# 2) VLC: Contents/MacOS altında yalnız kod durabilir; VLC'nin veri dosyaları da var, o yüzden Resources'ta.
mv "$bin/libvlc" "$res/libvlc"
ln -s ../Resources/libvlc "$bin/libvlc"
# Eklenti önbelleği: yoksa ilk videoda 300 kitaplığın hepsi açılır ve macOS her birini denetler (bir dakikadan uzun).
# Önbellek dosya tarihlerine bakar: VLC'nin dosyaları bundan sonra değişmez, yeniden imzalanmaz (VideoLAN imzalı).
echo "VLC eklenti önbelleği hazırlanıyor (bir iki dakika sürebilir)…"
"$bin/FotoDuzenleyici.Desktop" --vlc-onbellek

# 3) İmza: önce içerideki dosyalar, sonra paket. Microsoft'un imzası önce kaldırılır: .NET 10.0.16'nın libclrgc.dylib'inde
# imza saati ile zaman damgası 182 sn farklı, macOS 26'da codesign bu yüzden üzerine imzalamıyor.
find "$bin" -type f \( -name '*.dylib' -o -name createdump \) -print0 | xargs -0 codesign --remove-signature
if ! log=$(find "$bin" -type f ! -name FotoDuzenleyici.Desktop -print0 | xargs -0 codesign --force --sign - 2>&1); then
    echo "İmzalanamadı:"; grep -v "replacing existing signature" <<< "$log" || true
    exit 1
fi
codesign --force --sign - "$app"
codesign --verify --strict "$app"

# 4) Komut satırı: tek dosya.
dotnet publish FotoDuzenleyici.Cli -c Release -r osx-arm64 --self-contained true -p:DebugType=none \
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "$out/cli"
mv "$out/cli/fotoduzenle" "$out/fotoduzenle"
rm -rf "$out/cli"

echo "Hazır: $app ($ver)"
echo "Hazır: $out/fotoduzenle"
