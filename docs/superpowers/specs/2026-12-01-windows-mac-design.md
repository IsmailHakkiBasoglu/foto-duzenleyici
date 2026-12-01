# Windows + macOS — tasarım

Durum: onaylandı (2026-12-01) · Tarih: 2026-12-01 · Yol haritası: yeni aşama "Windows + macOS"

## Amaç ve neden

Foto Düzenleyici bugün yalnız Windows'ta çalışan bir WPF uygulaması (0.7.0 + yayınlanmamış görüntüleyici).
Kullanıcı yeni bir MacBook'a geçti; geliştirmeyi Mac'te sürdürecek, uygulamayı **hem Windows'ta hem Mac'te**
kullanacak. Uygulamanın tek kullanıcısı ve tek geliştiricisi kendisi.

Arşiv bazen harici diskte, bazen bilgisayarların kendi klasörlerinde duruyor; **aynı harici disk iki bilgisayarda
da** açılıyor. Bu yüzden "iki ayrı uygulama" yetmez: bir makinede başlayan işin öbüründe anlaşılması gerekir.

Kullanıcı kararları (2026-12-01 konuşması):

- Geçiş sırasında Windows sürümü **her adımda kullanılabilir** kalır (kullanıcı Windows'ta da kullanmaya devam ediyor).
- Geçiş bitene kadar WPF arayüzüne **yeni özellik eklenmez**; yol haritasındaki 🔄 işler (sürekli galeri, koyu tema)
  yeni arayüzde sürer. Kullanıcı onayladı.
- Arayüz: **Avalonia, tek arayüz** (yaklaşım A, aşağıda).
- Çözme: iki sistemde **aynı kütüphaneler** (aynı sonuç için). Video **LibVLCSharp**.
- Biçimler: kullanıcı çok sayıda cihaz kullanıyor (Canon, Fuji, Kodak, Nikon, iPhone, Samsung ve başkaları):
  "tek bir markayla sınırlı kalma". HEIC / HEIF, TIFF ve bütün yaygın RAW biçimleri iki sistemde de açılmalı.
- Mac'te dağıtım şimdilik **bu makinede derlenmiş `.app`**; Apple imzası / notarization / `.dmg` yok.
- Mobil (Android / iOS) bu tasarımın ve yol haritasının **dışında**; yazılmaz.

## Hedefler

1. Aynı uygulama Windows (x64) ve macOS (Apple Silicon, arm64) üzerinde çalışır; bütün mevcut özellikler iki
   sistemde de vardır (Düzenle, Temizle, Yedekle, Geri Al, zaman çizelgesi, galeri, ay görünümü / Ayıkla,
   görüntüleyici, döndürme, video).
2. **Arşiv taşınabilir:** bir makinede yazılan `_Gunluk` günlükleri, döndürme günlükleri ve yedek manifestosu
   öbür makinede okunur. Windows'ta yapılan Uygula Mac'te Geri Al ile geri alınabilir; yarıda kalan iş öbür
   makinede kaldığı yerden sürer.
3. **Aynı sonuç:** aynı dosya iki makinede aynı algısal hash'i, aynı bulanıklık / karanlık puanını, aynı kopya
   kararını verir.
4. Çekirdek (Core, ViewModels, Cli) ve testleri **Mac'te de** derlenir ve çalışır; CI iki sistemde test koşar.
5. Temel ilke korunur: **hiçbir dosya kaybolmaz**, uygulama internete bağlanmaz.

## Hedef olmayanlar

- Mobil uygulama.
- Linux (Avalonia mümkün kılar ama desteklenmez, test edilmez).
- Mac App Store, Apple imzası, notarization, `.dmg`, otomatik güncelleme.
- Mac'te Finder sağ tık menüsü ("Foto Düzenleyici ile aç") ve dosya ilişkilendirme. (Windows'taki Setup.exe sağ tık
  menüsü kalır.)
- Yeni özellik: geçiş özellik eşitliği içindir. Tek istisna, Mac'in gerektirdiği karşılıklar (Çöp Sepeti, Finder).
- Makineye özel önbellek ve kararların (`%LOCALAPPDATA%` / `~/Library/Application Support` altındaki
  `benzerlik-onbellek.json`, `kalite-onbellek.json`, `benzer-kararlar.json`, `ayarlar.json`) makineler arasında
  eşitlenmesi. Bunlar her makinede ayrı kalır.

## Olmaması gerekenler (çalışsa bile başarısızlık sayılır)

- Bir makinede yazılmış günlüğün öbür makinede **yanlış dosyayı** taşıması / geri alması. Yol çözülemiyorsa
  işlem durur ve nedenini yazar; tahmin etmez.
- Eski (0.7.0 ve öncesi, mutlak yollu) günlüklerin artık okunamaması.
- Windows kullanıcısının geçiş sırasında uygulamasız kalması ya da bir sürümde özellik kaybetmesi.
- Mac'te salt okunur (NTFS) bir diske yazmayı deneyip yarıda kalmak. *(Ortak harici diskin biçimi henüz
  bilinmiyor; NTFS ise Mac'te yalnız görüntüleme yapılır. README iki sistemde yazmak için exFAT önerir.)*
- SkiaSharp'a geçince eski WIC önbellek değerleriyle yeni değerlerin karışması (yanlış "benzer" grupları).

## Kısıtlar

- .NET 8'in desteği Kasım 2026'da bitti; hedef **.NET 10** (LTS).
- Windows'ta WPF projesi derlenir kaldıkça Core'un `net10.0-windows` yerine `net10.0` olması gerekir; WPF'e özel
  kod App'te ya da Windows'a özel ince bir projede durur.
- Geliştirme makinesi Mac: WPF orada derlenir (`EnableWindowsTargeting`) ama çalışmaz. WPF'in son hâli yalnız
  CI'da (windows-latest) ve kullanıcının Windows makinesinde denenebilir.
- macOS'ta APFS varsayılan olarak büyük/küçük harf duyarsız; exFAT de öyle. NTFS Mac'te salt okunur.
- Mevcut testler (xUnit) ve kod tarzı (Türkçe adlar/yorumlar, CHANGELOG, spec/plan belgeleri) sürer.

## Yaklaşımlar

**Arayüz**

| | Yaklaşım | Artı | Eksi |
|---|---|---|---|
| **A** ✅ | **Avalonia, iki sistemde tek arayüz** | XAML / binding / stil WPF'e çok yakın; ViewModels (~4.300 satır) değişmeden kullanılır; tek kod | 23 ekran Avalonia'ya aktarılır; WPF-UI yerine Avalonia Fluent teması; özel kontroller (galeri, zaman çubuğu, büyük resim) elden geçer |
| B | Windows'ta WPF kalır, Mac'e ayrı arayüz | Windows'a dokunulmaz | Her özellik iki kez yazılır; tek kişilik projede kalıcı çift yük |
| C | Web arayüzü (Electron / Tauri + .NET) | Görünüm esnek | 23 ekran başka dilde baştan; ViewModels kullanılamaz; en pahalısı |

.NET MAUI elendi: masaüstünde galeri performansı zayıf, Mac'te Catalyst üzerinden yarım deneyim.
**Kullanıcı A'yı seçti.**

**Çözme**

| | Yaklaşım | Neden |
|---|---|---|
| ✅ | Yaygın biçimler (JPEG, PNG, WebP, GIF, BMP): **SkiaSharp** iki sistemde | Hızlı; aynı dosya iki makinede aynı hash / kalite puanı (Hedef 3) |
| ✅ | HEIC / HEIF ve TIFF: **libheif + libtiff** içeren, iki sistemde aynı yerli kütüphaneler (ör. Magick.NET) | SkiaSharp bunları açamaz; iPhone ve Samsung HEIC'leri arşivde var. Bedel: paket ~30–40 MB büyür |
| ✗ | Her sistemde yerli çözücü (Windows WIC, Mac ImageIO) | Sonuçlar makineye göre değişir; Mac'te .NET'ten ImageIO'ya köprü ek iş |
| ✅ | RAW: **LibRaw** ile dosyadaki gömülü önizleme (yoksa ya da çok küçükse LibRaw ile tam çözme) | LibRaw bütün büyük markaları (Canon, Fuji, Kodak, Nikon, Sony, Samsung, DNG / iPhone ProRAW…) tek kodla okur; iki sistemde aynı |
| ✗ | RAW: kendi yazdığımız gömülü JPEG ayıklayıcı | Her marka ayrı kap biçimi (CIFF, RAF, TIFF türevleri); çok marka için sürdürülemez |
| ✅ | Video: **LibVLCSharp** (oynatma + küçük resim) | İki sistemde aynı; Windows'un açamadığı biçimler de oynar. Bedel: paket ~80–100 MB büyür |

**Kullanıcı ilk çözme önerisini (SkiaSharp + gömülü JPEG) onayladı; cihaz listesini öğrenince HEIC / TIFF ve çok
markalı RAW için yukarıdaki eklemeler uygulayıcı kararı olarak yapıldı.**

## Tasarım

### Aşamalar

Her aşamanın sonunda: Windows sürümü derlenir, testler geçer, kullanıcı Windows'ta kullanabilir. Aşamalar sırayla
yapılır; her biri kendi planıyla (`docs/superpowers/plans/`) ve gerekiyorsa kendi küçük spec'iyle ilerler.

**Aşama 0 — .NET 10 ve iki sistemli CI**
- Bütün projeler .NET 10. Core, ViewModels, Cli ve Tests'in hedefi bu aşamada değişmez (`-windows` kalır);
  yalnız sürüm yükselir.
- CI: mevcut windows-latest işleri sürer; macos-latest'e "derleme" işi eklenir (`EnableWindowsTargeting`).
- Yerel geliştirme: Mac'te `dotnet build` / `dotnet test` için kısa bir not (README'nin geliştirici bölümü).

**Aşama 1 — Windows'tan bağımsız çekirdek**
- Core, ViewModels, Cli, Tests → `net10.0` (WPF'siz). `UseWPF` kalkar.
- Windows'a bağlı parçalar Core'dan çıkar, arayüzlerin arkasına geçer:
  - **Görüntü çözme** (`ImageHasher.Decode`, `QualityMeter`, `CompareDecode`): SkiaSharp. Yön (EXIF
    orientation) uygulanması aynı kalır.
  - **Görüntü tipi:** Core ve ViewModels `ImageSource` / `BitmapSource` döndürmez. Platformdan bağımsız bir
    küçük resim tipi (ör. çözülmüş piksel tamponu ya da `SKBitmap`) döner; WPF ve Avalonia kendi görüntü tipine
    çevirir. `IThumbTarget`, `ThumbnailLoader`, `SimilarGroupState`, `MonthPhoto` buna göre değişir.
  - **HEIC / HEIF, TIFF:** iki sistemde aynı yerli kütüphaneyle (bkz. Çözme). Windows kullanıcısı Aşama 1'de
    bugün WIC'in açtığı hiçbir biçimi kaybetmez.
  - **RAW önizlemesi:** LibRaw ile, Core'da, iki sistem için tek kod. `FileClassifier`'daki RAW uzantıları
    kullanıcının cihazlarını kapsayacak şekilde genişler (en azından Kodak `.dcr` / `.kdc`, Nikon `.nrw`).
  - **Biçim denetimi:** örnek dosya seti (her marka + iPhone / Samsung HEIC + TIFF) testlere girer; her biri iki
    sistemde açılır ve aynı hash'i verir.
  - **Video küçük resmi:** `IVideoThumbnails` arayüzü; uygulaması App tarafında (Aşama 1'de WPF için mevcut
    `ShellThumbnail`, Aşama 3'te LibVLC).
  - **Çöp:** `IRecycleBin` (mevcut `WindowsRecycleBin` + yeni macOS Çöp Sepeti uygulaması). Mac'te yerli
    "çöpe at" çağrısı kullanılır (dosya Finder'da "Geri Koy" ile dönebilmeli).
  - **Finder / Gezgin'de göster, varsayılan uygulamayla aç:** zaten `Services` arayüzünde; Mac karşılıkları
    eklenir.
- **Önbellek sürümü:** `benzerlik-onbellek.json` ve `kalite-onbellek.json` biçim sürümü artar; eski (WIC)
  değerler okunmaz, yeniden hesaplanır. `benzer-kararlar.json` (yoldan bağımsız anahtar) korunur.
- Mevcut testler Mac'te ve Windows'ta geçer. Çözücü değiştiği için hash / kalite eşikleri gerçek örnek
  dosyalarla yeniden doğrulanır (WIC ile SkiaSharp arasında küçük farklar beklenir).
- WPF arayüzü yeni çekirdekle çalışmaya devam eder (Windows kullanıcısı için hiçbir şey değişmez).
- CI: testler macos-latest'te de koşar.

**Aşama 2 — Taşınabilir arşiv**
- `_Gunluk` (Uygula / Geri Al), Temizle / Ayıkla günlükleri (`_Ayiklananlar/_Gunluk/`), döndürme günlükleri
  (`Dondur-*.jsonl`) ve yedek manifestosu yolları **köke göre göreli** ve `/` ayırıcıyla yazar.
- *(Uygulayıcı kararı)* Günlüğün başında **kök listesi** durur (kimlik → o makinedeki mutlak yol); her satır
  `kök kimliği + göreli yol` tutar. Böylece birden çok köklü Temizle (bugün tek günlüğü `Roots[0]`'a yazıyor)
  ve arşiv dışındaki Düzenle kaynağı da aynı biçimde kaydedilir. Günlüğün durduğu kök kendiliğinden çözülür
  (günlüğün yerinden).
- *(Uygulayıcı kararı)* Öbür kökler (ör. Windows'ta `D:\Kamera`, Düzenle'nin kaynağı) bu makinede yoksa Geri Al /
  devam **tahmin etmez**: "Bu klasör bu bilgisayarda nerede?" diye sorar, kullanıcı klasörü seçer. Seçilen
  klasörde dosyalar SHA-256 / boyutla doğrulanır; tutmayan satır atlanır ve raporlanır. Kullanıcı seçmezse o
  kökün satırları "bu makinede bulunamadı" olarak atlanır.
- **Eski günlükler:** mutlak Windows yollu satırlar okunmaya devam eder. Windows'ta oldukları gibi; Mac'te, yol
  günlüğün kök klasörüyle eşleşiyorsa (ör. `E:\Arsiv\2026-01\a.jpg`, günlük `E:\Arsiv\_Gunluk\…`) kökün yeri
  değiştirilerek çözülür. Eşleşmiyorsa o satır "bu makinede bulunamadı" olarak atlanır, işlem tahmin yapmaz.
- Doğrulama: taşıma ve geri almada mevcut SHA-256 / boyut denetimleri sürer; çözülen yoldaki dosya beklenen
  dosya değilse işlem durur.
- **Salt okunur disk:** hedef / kaynak klasöre yazılamıyorsa (Mac'te NTFS, kilitli disk, izin yok) Düzenle,
  Temizle, Ayıkla, döndürme ve Geri Al **başlamadan** "Bu diske bu bilgisayardan yazılamıyor" der. Galeri,
  zaman çizelgesi ve görüntüleyici çalışır.
- Testler: Windows yollu günlüğün Mac'te (ve tersi) çözülmesi; eski günlük; kök dışı yol; yazılamayan klasör.

**Aşama 3 — Avalonia arayüzü**
- Yeni proje (ör. `FotoDuzenleyici.Desktop`, `net10.0`, Avalonia + Fluent tema, koyu/açık). WPF projesi yanında
  durur; ikisi aynı ViewModels'i kullanır.
- Ekranlar WPF'teki düzen ve davranışla aktarılır (yeniden tasarım değil). Önerilen sıra (her adımda Mac'te
  denenebilir bir uygulama): kabuk + Ana ekran → Düzenle akışı (Klasörler, Tara ve incele, Onayla, Uygula) →
  inceleme bölümleri (Yinelenenler, Benzerler, Kusurlu) → Temizle → Yedekle → Geri Al → zaman çizelgesi + galeri
  + zaman çubuğu → ay görünümü / Ayıkla → görüntüleyici (yakınlaştırma, bilgi paneli, döndürme, seriler) →
  video (LibVLCSharp).
- Klavye kısayolları: Windows'taki Ctrl karşılığı Mac'te ⌘; Delete Mac'te ⌫ ile de çalışır. F11 tam ekran Mac'te
  ⌃⌘F.
- Yol haritasındaki 🔄 işler (sürekli galeri 1. parça kalanları, koyu tema) bu aşamada Avalonia'da tamamlanır.
- Windows'ta da Avalonia sürümü denenir; eşitlik sağlanınca Aşama 4'e geçilir.

**Aşama 4 — Dağıtım ve WPF'in kaldırılması**
- **Windows:** `publish.ps1` ve Inno Setup Avalonia uygulamasını paketler. Setup.exe, sağ tık menüsü, PATH'e
  `fotoduzenle`, ayarların korunması aynı kalır. `installer/test-install.ps1` CI'da sürer.
- **macOS:** `publish.sh`: `osx-arm64` self-contained yayın → `Foto Düzenleyici.app` paketi (Info.plist, simge
  `.icns`, LibVLC yerli kütüphaneleri), ad-hoc imza (`codesign -s -`). Kullanıcı kendi makinesinde derleyip
  `/Applications`'a koyar. `fotoduzenle` komut satırı aracı da derlenir (PATH'e ekleme elle, README'de).
- **Sürüm:** sürüm etiketinde GitHub Release'e Windows zip + Setup.exe eklenmeye devam eder; Mac paketi
  release'e konmaz (imzasız `.app` indirilince karantinaya takılır).
- WPF projesi (App, eski `MainWindow` / `CompareWindow` dahil) silinir; README, README.en, YOL_HARITASI
  "Windows + macOS" olarak güncellenir. Bu sürüm **1.0.0** değil, sıradaki küçük sürüm (ör. 0.8.0) olur;
  büyük sürüm kararı kullanıcınındır.

### Yol haritası

`YOL_HARITASI.md`'ye "Windows + macOS" başlıklı yeni bir aşama, Aşama 3'ün önüne (şimdiki öncelik) yukarıdaki
dört alt adımla eklenir. Galeri ve koyu tema maddelerine "Avalonia'da sürer" notu düşülür. Mobil yazılmaz.

## Uygulayıcıya kalanlar

- Platformdan bağımsız görüntü tipinin tam biçimi ve WPF / Avalonia'ya çevirme yolu.
- Proje düzeni: Windows'a özel kodun App'te mi, ayrı ince projede mi (`FotoDuzenleyici.Platform.Windows` gibi)
  durduğu; Mac Çöp Sepeti çağrısının yolu (ObjC interop / yerli yardımcı).
- HEIC / TIFF / RAW için hangi .NET paketlerinin kullanılacağı (Magick.NET tek paket mi, yoksa LibRaw bağlaması +
  ayrı libheif mi). Şart: win-x64 ve osx-arm64 yerli kütüphaneleri hazır olmalı, iki sistemde aynı sürüm. Aşama
  1'in başında kısa bir deneme (spike) ile seçilir.
- Avalonia'da sanal (virtualized) galeri ızgarasının nasıl kurulacağı; performans hedefi WPF sürümünden kötü
  olmamak.
- Hash / kalite eşiklerinin SkiaSharp ile yeniden ayarlanıp ayarlanmayacağı (örnek dosyalarla ölçüp karar).
- Her aşamanın kaç PR / sürüm olacağı.
