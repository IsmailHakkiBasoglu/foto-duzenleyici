# Foto Düzenleyici

**Türkçe** · [English](README.en.md)

Dağınık klasörlerdeki fotoğraf ve videoları **çekim tarihine** (EXIF / video metadata) göre
`Yıl-Ay` klasörlerine toplayan, aynı içerikli kopyaları bulan Windows ve macOS masaüstü uygulaması.

```
2026-01\
  2026-01-Foto\   (isteğe bağlı: 2026-01-Foto\2026-01-Fuji, 2026-01-Canon …)
  2026-01-Raw\
  2026-01-Video\
  2026-01-Pdf\
_Tekrarlar\       (birebir aynı içerikli kopyalar)
```

Uygulama açıkken fotoğraf makinesi kartı takılınca pencerenin üstünde **İçe aktar** çıkar: kartı kaynak, son arşivi
hedef alan bir Düzenle başlar. Arşivde zaten olanlar yeniden kopyalanmaz, karttaki dosyalar yerinde kalır.

Ana ekrandaki **Gelen kutusu yap…** bir klasörü (İndirilenler, telefonun eşitlendiği klasör) gelen kutusu yapar: uygulama
açıkken oraya gelen fotoğraf ve videolar sormadan arşive yerleşir. Bir kez onaylanır, tek tıkla kapatılır; her yerleştirme
Geri Al ile döner (geri alınca gelen kutusu kapanır).

## Kurulum

**Windows:** [Releases](../../releases) sayfasından iki biçimden birini indir. .NET veya başka bir şey kurmana gerek yok.

- **`FotoDuzenleyici-Setup-x.y.z.exe`** (önerilen): çift tıkla. Başta *yalnız benim için* (yönetici izni
  istemez) ya da *tüm kullanıcılar için* seçilir. İsteğe bağlı: masaüstü kısayolu, klasör ve sürücü
  sağ tık menüsüne **Foto Düzenleyici ile aç** (Windows 11'de *Daha fazla seçenek göster* altında; açılan
  klasör ana ekranda seçili gelir, Düzenle'de kaynak, Temizle'de temizlenecek klasör olur), komut satırı
  aracını (`fotoduzenle`) PATH'e ekleme. Yeni sürüm için yeni Setup.exe'yi eskisinin üzerine kur; ayarlar kalır.
  Kaldırırken ayarların da silinip silinmeyeceği sorulur (varsayılan: kalır). Fotoğraflarına ve arşivdeki
  günlüklere kurulum ya da kaldırma hiçbir durumda dokunmaz.
- **`FotoDuzenleyici-win-x64.zip`** (taşınabilir): bir klasöre çıkar, `FotoDuzenleyici.exe`'ye çift tıkla. Yanındaki `libvlc`
  klasörü video oynatmak için gerekir; exe'yi taşırsan onu da taşı.

**Mac:** uygulama kendi Mac'inde derlenir; bkz. [Kaynaktan derleme](#kaynaktan-derleme).

Uygulama güncelleme denetimi de dahil hiçbir şey için internete bağlanmaz.

> Windows *"Windows bilgisayarınızı korudu"* ya da "bilinmeyen yayıncı" uyarısı verirse: *Ek bilgi → Yine de
> çalıştır*. (Uygulama henüz dijital olarak imzalı değil.)

Açılışta **Ana ekran** gelir; **Düzenle** dört adımda ilerler: *Klasörler → Tara ve incele → Onayla →
Uygulanıyor / Bitti*. *Tara ve incele* adımında sol menüden **Yinelenenler** (korunacak kopyayı seç),
**Benzerler** (aynı kare, küçültülmüş kopya, seri çekim) ve **Kusurlu** (bulanık / karanlık) bölümlerini
gözden geçirebilirsin; kararların Onayla'ya geçerken plana yansır.

**Temizle** aynı adımlarla çalışır ama dosyaları tarih klasörlerine taşımaz: seçtiğin klasörlerdeki
kopyaları, benzer ve kusurlu kareleri klasörün içindeki `_Ayiklananlar` klasörüne taşır (kopyalamaz,
silmez). İstersen "kopyalarda öncelikli klasörler" seçebilirsin; Geri Al hepsini yerine döndürür.
`_Ayiklananlar`'a baktıktan sonra klasörü kendin silebilirsin.

**Zaman çizelgesi** seçtiğin klasördeki fotoğrafları yıl × ay tablosunda gösterir: hangi ayda kaç fotoğraf
var, boş aylar hangileri. İki sayım yolu var: düzenlenmiş arşivde **Klasör adlarından** (`Yıl-Ay` klasörleri,
saniyeler sürer), düzenlenmemiş klasörde **Çekim tarihinden** (her dosyanın EXIF tarihi okunur). Foto / Raw /
Video / Hepsi süzgeci. Tablonun kendisi yalnız okur.

Zaman çizelgesi açılınca **Galeri** görünür: bütün aylar tek bir uzun ızgarada, en yeniden en eskiye, ay
başlıklarıyla. Sağ kenardaki **zaman çubuğunu** tutup sürükleyerek yıllar arasında atlarsın; yanda hangi ayda
olduğun yazar. Ay başlığındaki **Ayıkla ▶** o ayı aşağıdaki ay görünümünde açar. Dosyalar bir kez okunur ve
uygulama açık kaldıkça hatırlanır; Gezgin'de değişiklik yaptıysan **Yeniden tara**'ya bas. **Tablo** seçeneği
yıl × ay tablosunu gösterir. **Serileri topla** açıkken aynı makineyle saniyeler içinde çekilmiş seri kareler tek
karoda "×12" gibi görünür.

Galeride bir karoya çift tıklayınca (ya da Enter) **görüntüleyici** açılır: ← → ile gezinirsin, tekerlekle
yakınlaştırırsın, F11 tam ekran. **I** bilgi panelini açar: çekim tarihi, makine, objektif, ayarlar, boyut, klasör;
GPS varsa **Haritada aç** konumu tarayıcıda gösterir. RAW eşi varsa Space JPG ile RAW arasında geçer; seri karesinde
↑ ↓ serinin içinde gezer. Videolar burada oynar (oynatılamayan biçimde "Varsayılan uygulamayla aç"). **R** /
**Shift+R** döndürür, **M** aynalar (yalnız JPEG; aşağıdaki Güvenlik maddesine bak). Delete kareyi "atılsın" diye
işaretler; kapatınca **Gözden geçir** gelir ve ancak orada onaylarsan Geri Dönüşüm Kutusu'na gider.

Dolu bir aya tıklayınca **ay görünümü** açılır: o ayın fotoğrafları küçük resimlerle, günlere bölünmüş
**Izgara** ya da haftalara bölünmüş **Takvim** olarak. **Ayıkla ▶** fotoğrafları görüntüleyicide tek tek gösterir:
← → ile gezinirsin, Delete ya da resmi sola sürüklemek "atılsın" diye işaretler, sağa sürüklemek "kalsın" der.
JPG atılırsa RAW eşi de onunla gider; istersen **RAW'ı tut** ile RAW yerinde kalır. İşaretlediklerin
**Gözden geçir** ekranında listelenir ve ancak orada onaylarsan Windows'un **Geri Dönüşüm Kutusu**'na gider
(oradan "Geri yükle" ile dönebilirsin). Kutunun alamadığı dosyalar (USB bellek, SD kart, ağ sürücüsü, kutudan
büyük dosya) silinmez, `_Ayiklananlar\Ayikla` klasörüne taşınır ve Geri Al ile geri alınabilir. Zaman
çizelgesine dönünce o ayın sayısı yeniden saymadan güncellenir. "Gezgin'de aç" ⋯ menüsünde.

## Güvenlik

- Düzenle, Temizle ve Ayıkla dosyaların içeriğini **hiç değiştirmez**: EXIF/GPS/video metadatası olduğu gibi kalır.
- Görüntüleyicide döndürme / aynalama yalnız JPEG'in yön etiketini (2 bayt) değiştirir; çekim tarihi, GPS ve öbür
  bilgiler, dosya tarihleri korunur. Döndürülen fotoğraf, döndürülmemiş kopyasıyla artık birebir aynı sayılmaz. Her
  döndürme `_Gunluk`'a yazılır, **Geri Al** ile geri alınır.
- Her dosya önce kopyalanır, SHA-256 ile doğrulanır, oluşturma/değiştirme tarihleri korunur; ancak sonra eskisi
  **Geri Dönüşüm Kutusu'na** alınır (kalıcı silme yok).
- Hedefte var olan hiçbir dosyanın üzerine yazılmaz. İsim çakışmasında tarih eklenir.
- Her işlem günlüğe yazılır; **Geri Al** ile eski yerine dönülür. Günlük, yolları arşive göre yazar: harici diskte
  bir bilgisayarda (Windows ya da Mac) yapılan işlem öbüründe geri alınabilir ya da yarım kaldıysa sürdürülebilir.
  Kaynak klasör o bilgisayarda yoksa uygulama "Bu klasör bu bilgisayarda nerede?" diye sorar. Gösterilen klasördeki
  hiçbir dosyanın üzerine yazılmaz; taşınacak ya da kopyalanacak dosyanın boyutu plandakiyle tutmazsa ona dokunulmaz.
  Geri Al, kopyaları gösterilen klasöre geri koyar: doğru klasörü göstermek kullanıcıdadır.
- Bu bilgisayardan yazılamayan diskte (Mac'te NTFS diskler salt okunurdur) Düzenle, Temizle, Ayıkla, döndürme ve
  Geri Al başlamadan uyarı verilir; galeri ve görüntüleyici çalışır. İki sistemde yazmak için diski **exFAT**
  biçimlendirmek önerilir.
- Uygulamadan önce mutlaka **Onay** ekranı gösterilir: ne yapılacağı, yer ve yarım kalmış işlem denetimi.

## Kaynaktan derleme

.NET 10 SDK gerekir. `dotnet test` Windows'ta ve Mac'te çalışır. Uygulama iki sistemde de şöyle açılır:

```bash
dotnet run --project FotoDuzenleyici.Desktop
```

Video, LibVLC ile oynatılır; kitaplıkları NuGet paketiyle gelir.

**Mac uygulaması** (Apple Silicon, macOS 14 ve üstü) kendi Mac'inde derlenir; hazır indirilen bir Mac paketi yok:

```bash
./publish.sh         # dist/mac/Foto Düzenleyici.app ve dist/mac/fotoduzenle (komut satırı)
```

`Foto Düzenleyici.app`'i Finder'da **Uygulamalar** klasörüne sürükle. Yeni sürümde aynı adımları yinele; ayarlar kalır.
macOS, Masaüstü / Belgeler / İndirilenler ve harici disklere ilk erişimde izin sorar; yeniden derlenen uygulamada bir daha
sorabilir. Komut satırı aracını her yerden çağırmak için `fotoduzenle`'yi PATH'teki bir klasöre kopyala
(ör. `/usr/local/bin`).

**Kendi makinelerinden örnek dosyalar:** `testdata/formats/` klasörüne (git'e girmez) her fotoğraf makinesinden ve
telefondan birer dosya koy (RAW, HEIC, JPG …). Testler her birinin açıldığını denetler. Adında `dikey` geçen dosyanın
(ör. `iphone-dikey.heic`) dik göründüğü de denetlenir. Klasör yoksa bu test atlanır.

```powershell
dotnet test
./publish.ps1        # dist\FotoDuzenleyici-win-x64.zip ve (Inno Setup 6 kuruluysa) dist\FotoDuzenleyici-Setup-x.y.z.exe
```

Kurulum betiği `installer\FotoDuzenleyici.iss`; `installer\test-install.ps1` Setup.exe'yi sessizce kurup
denetler ve kaldırır (GitHub Actions her gönderimde çalıştırır; kendi bilgisayarında çalıştırırsan kurulu
Foto Düzenleyici'yi kaldırır).

## Proje yapısı

- `FotoDuzenleyici.Core` – tarama, tarih okuma, yinelenen bulma, planlama, güvenli uygulama
- `FotoDuzenleyici.ViewModels` – ekran mantığı (WPF'siz, testli): Ana ekran ve Düzenle akışı
- `FotoDuzenleyici.Desktop` – arayüz (Avalonia), Windows ve macOS
- `FotoDuzenleyici.App` – eski WPF arayüzü; artık paketlenmez, yeni arayüz iki sistemde denenince kaldırılacak
- `FotoDuzenleyici.Cli` – komut satırı aracı (`fotoduzenle.exe`); `--apply` verilmedikçe hiçbir dosyaya dokunmaz, `--undo <günlük>` ile geri alır
- `FotoDuzenleyici.Tests` – birim testleri

## Plan ve değişiklikler

- [YOL_HARITASI.md](YOL_HARITASI.md) – yapılanlar ve sıradaki aşamalar
- [CHANGELOG.md](CHANGELOG.md) – sürüm sürüm değişiklikler

Metadata okuma: [MetadataExtractor](https://github.com/drewnoakes/metadata-extractor-dotnet) (Apache-2.0).
Görüntü çözme: [SkiaSharp](https://github.com/mono/SkiaSharp) (MIT); [Magick.NET](https://github.com/dlemstra/Magick.NET) /
ImageMagick (Apache-2.0) içindeki [libheif](https://github.com/strukturag/libheif) (LGPL-3.0) ve
[LibRaw](https://www.libraw.org/) (LGPL-2.1 / CDDL-1.0).
Arayüz: [Avalonia](https://github.com/AvaloniaUI/Avalonia) (MIT). Video: [LibVLC](https://www.videolan.org/vlc/libvlc.html)
ve [LibVLCSharp](https://github.com/videolan/libvlcsharp) (LGPL-2.1).

Bu proje Claude (Anthropic) yardımıyla geliştirildi.
