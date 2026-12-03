# Windows + macOS, Aşama 1: Windows'tan bağımsız çekirdek — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Core, ViewModels, Cli ve Tests `net10.0` olur. Testler Mac'te de koşar. Fotoğraflar iki sistemde aynı kütüphanelerle çözülür. WPF uygulaması Windows'ta aynı biçimde çalışmayı sürdürür.

**Architecture:** WPF görüntü tipleri (`ImageSource`, `BitmapSource`) Core'dan çıkar. Yerine platformdan bağımsız `DecodedImage` (BGRA baytları) gelir; WPF bunu bir dönüştürücüyle gösterir. Çözme `ImageDecoder`'da toplanır: JPEG / PNG / WebP / GIF / BMP için SkiaSharp, HEIC / HEIF / TIFF ve bütün RAW biçimleri için Magick.NET (libheif, libtiff, LibRaw). Windows'a özel parçalar (Geri Dönüşüm Kutusu, kabuk küçük resmi) `[SupportedOSPlatform("windows")]` ile Core'da kalır; macOS Çöp Sepeti eklenir. Yollar ve "aynı disk" denetimi iki sistemde doğru çalışacak hale gelir.

**Tech Stack:** .NET 10, SkiaSharp 3.119.4 (Avalonia ile aynı; 4.158 Windows'ta bozuk JPEG'de çöküyordu) (+ `SkiaSharp.NativeAssets.macOS`), Magick.NET-Q8-AnyCPU 15.1.1, xUnit 2.5.3, WPF (yalnız App).

**Spec:** `docs/superpowers/specs/2026-12-01-windows-mac-design.md` (Aşama 1; Aşama 0 planı: `2026-12-01-windows-mac-0-net10.md`)

**Deneme (2026-12-01, bu Mac, osx-arm64):** Magick.NET 15.1.1 HEIC, TIFF ve CR2 / CR3 / CRW / RAF / NEF / NRW / ARW / ORF / RW2 / SRW / DNG / DCR / KDC / K25 / PEF okur (delegeler: heic, raw, tiff, jpeg …). 6016×6016 HEIC tam çözme ~430 ms. SkiaSharp HEIC ve TIFF açamaz, JPEG başlığını ~1 ms'de okur. Yerli kütüphaneler: Magick ~25–30 MB, Skia ~13–16 MB.

## Global Constraints

- Commit'lerde Claude ortak yazar satırı yok. Commit mesajı Türkçe, `Alan: özet` biçiminde.
- Hiçbir dosya kaybolmaz: kalıcı silme hiçbir koşulda olmaz. Çöpe / kutuya gidemeyen dosya yerinde kalır ve "atılamadı" olur.
- Uygulama internete bağlanmaz.
- Windows kullanıcısı bu aşamada hiçbir özellik ve **bugün WIC'in açtığı hiçbir biçimi** kaybetmez.
- Aynı dosya iki sistemde aynı algısal hash'i ve aynı kalite puanını verir (aynı kütüphane, aynı sürüm).
- WPF arayüzüne yeni özellik eklenmez; App'te yalnız yeni çekirdeğe uyum için değişiklik yapılır.
- Mobil hiçbir belgeye yazılmaz.
- Paket sürümleri yukarıdaki gibi sabittir (Core csproj'da tam sürüm).

## Review Focus

1. **iPhone HEIC'te çift döndürme:** libheif `irot` dönüşümünü kendisi uygular; uygulama bir de EXIF yönünü uygularsa dikey fotoğraf yan yatar. Kişi dikey fotoğrafı dik görmeli. → Task 5'teki örnek dosya testi: adı `dikey` içeren örnekte `Height > Width`.
2. **Bozuk ya da yarım dosya** (yarıda kesilmiş HEIC / RAW / TIFF): yerli kütüphane istisna atabilir. Tarama çökmemeli; dosya "çözülemedi" hatasıyla atlanmalı. → Task 1: `Decode_TruncatedHeic_ReturnsNullWithError`, `Decode_TruncatedTiff_ReturnsNullWithError`.
3. **Türkçe karakterli yollar** (`Fotoğraflar/Şubat/İzmir.jpg`): Skia, Magick ve Objective-C çağrısına doğru geçmeli. → Task 1: `Decode_TurkishPath_Works`; Task 4: `MacTrash_TurkishPath_Sends`.
4. **Büyük harfli uzantılar** (`.JPG`, `.HEIC`, `.Cr3`): doğru çözücüye gitmeli. → Task 1: `UsesSkia_IsCaseInsensitive`.
5. **Çok geniş görüntü** (12000×2000 panorama TIFF): küçük resimde tam çözünürlük döndürülmemeli. → Task 1: `Decode_WideTiff_RespectsMaxWidth`.

---

### Task 1: Görüntü çözücü ve WPF'siz çekirdek (net10.0)

**Files:**
- Create: `FotoDuzenleyici.Core/DecodedImage.cs`, `FotoDuzenleyici.Core/ImageDecoder.cs`, `FotoDuzenleyici.Tests/ImageDecoderTests.cs`, `FotoDuzenleyici.Tests/PlatformFacts.cs`, `FotoDuzenleyici.Tests/Data/kucuk.heic` (sips ile üretilmiş ≤ 50 KB desen), `FotoDuzenleyici.App/Shell/WpfImages.cs`
- Modify: `FotoDuzenleyici.Core/ImageHasher.cs`, `QualityMeter.cs`, `CompareDecode.cs`, `ThumbnailLoader.cs`, `IThumbTarget.cs`, `SimilarGroupState.cs`, `ShellThumbnail.cs`, `WindowsRecycleBin.cs` (yalnız öznitelik), `FotoDuzenleyici.ViewModels/MonthPhoto.cs`; beş csproj (Core / ViewModels / Cli / Tests → `net10.0`, `UseWPF` ve `EnableWindowsTargeting`e gerek kalmaz; App `net10.0-windows` kalır); `FotoDuzenleyici.Tests/TestImages.cs` (SkiaSharp ile), `ThumbnailLoaderTests.cs`, `CompareDecodeTests.cs`, `ShellThumbnailTests.cs`, `WindowsRecycleBinTests.cs`; App'te `Thumb` / `Image` bağlamaları (21 XAML bağlaması, 10 .cs kullanımı: `LargeImage.cs`, `ThumbTracker.cs`, `CompareWindow.xaml.cs`, `MainWindow.xaml.cs` …)

**Interfaces:**
- Produces:
  - `public sealed record DecodedImage(int Width, int Height, byte[] Bgra)`: BGRA8888, ön çarpımsız, satır adımı `Width * 4`.
    - `public byte[] ToGray()`: satır adımı `Width`, `(299R + 587G + 114B + 500) / 1000`.
    - `public DecodedImage Oriented(int orientation)`: EXIF 1–8; 1 ve geçersiz değer aynı nesneyi döndürür.
  - `public static class ImageDecoder`:
    - `DecodedImage? Decode(string path, int orientation, int maxWidth, out string? error)`. `maxWidth` yönden **önceki** genişliğe uygulanır, WPF `DecodePixelWidth` gibi. `maxWidth <= 0` ya da `int.MaxValue` tam çözünürlük demektir. Görüntü hiçbir zaman büyütülmez. Hiçbir durumda istisna atmaz.
    - `(int Width, int Height)? ReadSize(string path)`: yönsüz.
    - `internal static bool UsesSkia(string extension)`: `.jpg .jpeg .png .webp .gif .bmp`, büyük/küçük harf duyarsız.
    - RAW için Magick'e `dng:read-thumbnail=true` verilir. Gelen önizleme `RawMinPreviewWidth = 1024`'ten darsa define'sız tam çözülür.
  - `ImageHasher.Decode(...)` → `DecodedImage?`. `ImageHasher.TryDecode` kalkar, çağıranlar `ImageDecoder.Decode` kullanır.
  - `IThumbTarget.Thumb`, `SimilarGroupState.Thumb`, `MonthPhoto.Thumb`, `CompareTile.Image` → `DecodedImage?`. `CompareTile.Offer(DecodedImage? image, int width)`, `DecodeLimiter.RunAsync(Func<DecodedImage?> decode, CancellationToken ct)`.
  - `ThumbnailLoader(Func<MediaFile, DecodedImage?> decode, int capacity = 600, int parallelism = 4)`. `DefaultDecode` yerine `public static Func<MediaFile, DecodedImage?> DefaultDecoder(Func<string, int, DecodedImage?>? videoThumb)`: video için `videoThumb(path, 256)`, `null` ise yer tutucu.
  - `ShellThumbnail.Get(string path, int size)` → `DecodedImage?`. `[SupportedOSPlatform("windows")]`; HBITMAP `GetDIBits` ile okunur, WPF kullanılmaz.
  - Testler: `WindowsFactAttribute`, `MacFactAttribute` (`Fact`'ten türer, başka sistemde `Skip` dolar).
  - App: `WpfImages.ToBitmap(DecodedImage?) : BitmapSource?` (`BitmapSource.Create`, Bgra32, `Freeze`; aynı nesne için `ConditionalWeakTable` önbelleği) ve XAML için `DecodedImageConverter : IValueConverter`.

- [ ] **Step 1: Testler (önce kırmızı).** `ImageDecoderTests`:
  - `Decode_Jpeg_MaxWidth256_Is256Wide`: 1600×1200 desen, `maxWidth: 256` → `Width == 256 && Height == 192`.
  - `Decode_Orientation6_SwapsSides`: 400×300, `orientation: 6` → 300×400.
  - `Decode_NeverUpscales`: 200×100, `maxWidth: 1024` → 200×100.
  - `Decode_Heic_Works`: `Data/kucuk.heic` → null değil.
  - `Decode_Tiff_Works`: Magick ile yazılmış 640×480 TIFF → 640×480.
  - `Decode_WideTiff_RespectsMaxWidth`: 12000×2000 TIFF, `maxWidth: 256` → `Width == 256`.
  - `Decode_TruncatedHeic_ReturnsNullWithError` ve `Decode_TruncatedTiff_ReturnsNullWithError`: dosyanın ilk %40'ı → `null`, `error` boş değil, istisna yok.
  - `Decode_TurkishPath_Works`: `…/Fotoğraflar/Şubat/İzmir.jpg`.
  - `UsesSkia_IsCaseInsensitive`: `.JPG` → true, `.HEIC` → false, `.Cr3` → false.
  - `ReadSize_Jpeg` → (1600, 1200).
  - `ToGray_KnownPixel`: tek piksel B=10 G=200 R=50 → `(299*50 + 587*200 + 114*10 + 500) / 1000 = 133`.
- [ ] **Step 2: `TestImages` SkiaSharp'a geçer.** Aynı imzalar korunur. EXIF yönü için `TestImages.WithOrientation(byte[] jpeg, ushort orientation)`: SOI'den sonra tek etiketli (274) en küçük APP1/TIFF IFD'sini ekler. HEIC örneği bir kez üretilip commit'lenir: `sips -s format heic desen.jpg --out Data/kucuk.heic`. Tests csproj'a `<None Include="Data\**" CopyToOutputDirectory="PreserveNewest" />` eklenir.
- [ ] **Step 3: Testin kırmızı olduğu görülür.** Run: `dotnet test --filter ImageDecoderTests`. Expected: derleme hatası (`ImageDecoder` yok), çünkü projeler henüz `-windows`. Asıl kırmızı Step 5'te görülür.
- [ ] **Step 4: Uygulama.** Önce `DecodedImage` ve `ImageDecoder`, sonra yukarıdaki tüketiciler, sonra App dönüştürücüsü ve bağlamalar. `ShellThumbnail` ve `WindowsRecycleBin` `[SupportedOSPlatform("windows")]` olur; çağıranlarda `OperatingSystem.IsWindows()` koruması eklenir (CA1416 uyarısı kalmamalı). `ShellThumbnailTests` ve `WindowsRecycleBinTests` `[WindowsFact]` olur. csproj'lar `net10.0` olur.
- [ ] **Step 5: Mac'te test.** Run: `dotnet test --filter "FullyQualifiedName~ImageDecoder|FullyQualifiedName~ImageHasher|FullyQualifiedName~QualityMeter|FullyQualifiedName~ThumbnailLoader|FullyQualifiedName~CompareDecode"`. Expected: hepsi geçer. Hash / kalite eşik testleri SkiaSharp ile tutmuyorsa eşiğe dokunmadan önce farkın büyüklüğü ölçülür. Eşik değişikliği **Ruling** olarak deftere yazılır ve gerekçesi testin yorumuna girer.
- [ ] **Step 6: Bütün çözüm Mac'te derlenir.** Run: `dotnet build FotoDuzenleyici.sln -c Release`. Expected: 0 hata, yeni CA1416 uyarısı yok.
- [ ] **Step 7: Commit:** `Çekirdek: WPF'siz görüntü çözme (SkiaSharp + Magick.NET), net10.0`

### Task 2: İşletim sisteminden bağımsız yollar

**Files:**
- Create: `FotoDuzenleyici.Core/PathUtil.cs`, `FotoDuzenleyici.Tests/PathUtilTests.cs`, `FotoDuzenleyici.Tests/TestPaths.cs`
- Modify: ters bölü sabiti içeren 14 dosya (`SameFrameFinder`, `OrganizeSession`, `DuplicateGroupState`, `Planner`, `Scanner`, `SimilarityScan`, `QualityScan`, `ArchiveBackup`, `CleanSession`, `StartArgs`, `PlanSummary`, `TimelineViewModel`, `Settings`, `Cli/Program.cs`; `WindowsRecycleBin`'deki `\\` ağ yolu denetimi Windows'a özel olduğu için kalır); `C:\` / `D:\` / `E:\` sabit yollu ~20 test dosyası

**Interfaces:**
- Produces:
  - `public static class PathUtil`:
    - `string WithTrailingSeparator(string dir)`: `GetFullPath` + tek `Path.DirectorySeparatorChar`.
    - `bool IsUnder(string path, string dir)`: tam yollar, ayırıcıya duyarlı. `/a/bc` `/a/b` altında **değildir**. Büyük/küçük harf duyarsız (NTFS, APFS, exFAT varsayılanı).
    - `string Normalize(string p)`: Windows'ta `/` → `\`, Unix'te dokunmaz; sondaki ayırıcı kırpılır.
  - Testler: `TestPaths.Abs(params string[] parts)`. Windows'ta `D:\` + parçalar, Unix'te `/Volumes/D/` + parçalar.

- [ ] **Step 1: Testler:**
  - `IsUnder_SiblingPrefix_False` (`Arsiv2` ⊄ `Arsiv`).
  - `IsUnder_Child_True`.
  - `IsUnder_SameDir_True`.
  - `IsUnder_CaseInsensitive`.
  - `WithTrailingSeparator_Idempotent`.
  - `Normalize_ForwardSlashOnWindows` (`[WindowsFact]`).
- [ ] **Step 2: Bütün test projesi Mac'te koşar; kırmızılar listelenir.** Run: `dotnet test 2>&1 | tail -40`. Expected: `PathUtilTests` derlenmez ya da kırmızı; yol sabitli testler kırmızı.
- [ ] **Step 3: Uygulama.** Ters bölü sabitleri `PathUtil` / `Path.DirectorySeparatorChar` ile değişir. Testlerdeki sabit Windows yolları `TestPaths.Abs(...)` olur. Kullanıcıya görünen metinlerdeki örnek yollar (`D:\Arsiv` gibi) değişmez.
- [ ] **Step 4: Mac'te bütün testler yeşil.** Run: `dotnet test FotoDuzenleyici.sln -c Release`. Expected: 0 başarısız (`WindowsFact` testleri "atlandı").
- [ ] **Step 5: Commit:** `Çekirdek: yollar Windows ve Mac'te`

### Task 3: Disk kimliği (aynı disk, boş yer)

**Files:**
- Create: `FotoDuzenleyici.Core/Volumes.cs`, `FotoDuzenleyici.Tests/VolumesTests.cs`
- Modify: `FotoDuzenleyici.Core/Executor.cs:177`, `FotoDuzenleyici.ViewModels/ConfirmStepViewModel.cs:31-33`, `FotoDuzenleyici.Core/ArchiveBackup.cs:91`, App'teki `FreeSpace` hizmeti

**Interfaces:**
- Produces:
  - `public static class Volumes`:
    - `string RootOf(string path)`: Windows'ta `Path.GetPathRoot`. Unix'te `DriveInfo.GetDrives()` kök dizinleri içinde yolu kapsayan **en uzun** bağlama noktası, yoksa `/`.
    - `internal static string RootOf(string path, IEnumerable<string> mountPoints)`: testler için.
    - `bool SameVolume(string a, string b)`.
    - `long? FreeSpace(string path)`.

- [ ] **Step 1: Testler (bağlama listesi verilir):**
  - `RootOf_ExternalDisk`: `/Volumes/Arsiv/2026-01/a.jpg` ve mount'lar `/`, `/Volumes/Arsiv` → `/Volumes/Arsiv`.
  - `RootOf_PrefixNotMount`: `/Volumes/Arsiv2/x`, mount `/Volumes/Arsiv` → `/`.
  - `SameVolume_HomeAndExternal_False`.
  - `Executor_Move_AcrossVolumes_Refuses`: sahte mount listesiyle; kaynak yerinde kalır ve hata "Farklı disk".
- [ ] **Step 2: Kırmızı.** Run: `dotnet test --filter VolumesTests`.
- [ ] **Step 3: Uygulama.** Neden gerekli: .NET Unix'te `File.Move` diskler arasında sessizce kopyalayıp siler. Bu, Temizle'nin "yalnız aynı diskte yeniden adlandırma" güvencesini bozar; denetim `Volumes.SameVolume` ile yapılır.
- [ ] **Step 4: Bütün testler yeşil.** Run: `dotnet test FotoDuzenleyici.sln -c Release`.
- [ ] **Step 5: Commit:** `Çekirdek: Mac'te disk kimliği`

### Task 4: Çöp Sepeti ve ortak kutu

**Files:**
- Create: `FotoDuzenleyici.Core/MacTrash.cs`, `FotoDuzenleyici.Core/RecycleBins.cs`, `FotoDuzenleyici.Tests/MacTrashTests.cs`
- Modify: `FotoDuzenleyici.Core/Executor.cs:44-52` (VisualBasic `FileSystem.DeleteFile` kalkar), `FotoDuzenleyici.ViewModels/Services.cs` (`RecycleBin`), `FotoDuzenleyici.Cli/Program.cs` (varsa doğrudan kullanım)

**Interfaces:**
- Consumes: `IRecycleBin` (`Discarder.cs:6`; değişmez).
- Produces:
  - `[SupportedOSPlatform("macos")] public sealed class MacTrash : IRecycleBin`, `Instance`.
    - `CanRecycle` → `true`.
    - `Send`: `NSFileManager.defaultManager trashItemAtURL:resultingItemURL:error:` çağrılır (`objc_msgSend` P/Invoke, `libobjc.dylib` + Foundation). Başarı ve `!File.Exists(path)` ise true. Hata, istisna ya da dosya yerindeyse false. Hiçbir durumda silmez.
  - `public static class RecycleBins { public static IRecycleBin Current { get; } }`: Windows'ta `WindowsRecycleBin.Instance`, macOS'ta `MacTrash.Instance`, öbür sistemlerde `PlatformNotSupportedException`.
  - `Executor` varsayılanı: `path => { if (!RecycleBins.Current.Send(path)) throw new IOException("Çöpe gönderilemedi; dosya yerinde: " + path); }`.

- [ ] **Step 1: Testler:**
  - `MacTrash_Send_RemovesFromOrigin` (`[MacFact]`, geçici dosya).
  - `MacTrash_MissingFile_ReturnsFalse` (`[MacFact]`).
  - `MacTrash_TurkishPath_Sends` (`[MacFact]`, `Şubat/İzmir.jpg`).
  - `Executor_DefaultRecycle_FailureKeepsFile`: sahte kutu `Send` → false; kaynak yerinde, satır başarısız.
- [ ] **Step 2: Kırmızı.** Run: `dotnet test --filter "MacTrash|Executor_DefaultRecycle"`.
- [ ] **Step 3: Uygulama.**
- [ ] **Step 4: Bütün testler yeşil.** Run: `dotnet test FotoDuzenleyici.sln -c Release`.
- [ ] **Step 5: Commit:** `Çekirdek: macOS Çöp Sepeti, ortak kutu`

### Task 5: Önbellek sürümü, yeni RAW uzantıları, iki sistemde aynı hash

**Files:**
- Modify: `FotoDuzenleyici.Core/HashCache.cs:16-17`, `QualityCache.cs` (`DefaultPath`), `FileClassifier.cs:8`
- Create: `FotoDuzenleyici.Tests/CrossPlatformHashTests.cs`, `FotoDuzenleyici.Tests/FormatSamplesTests.cs`
- Modify: `.gitignore` (`testdata/`)

**Interfaces:**
- Produces:
  - Önbellek dosya adları `benzerlik-onbellek-2.json` ve `kalite-onbellek-2.json`. Eski (WIC) dosyalar okunmaz ve silinmez. `benzer-kararlar.json` aynı kalır.
  - `FileClassifier` RAW kümesine `.dcr .kdc .k25 .nrw` eklenir.

- [ ] **Step 1: Testler:**
  - `HashCache_DefaultPath_IsVersion2` ve `QualityCache_DefaultPath_IsVersion2`.
  - `Classify_KodakAndNikonRaw_IsRaw` (`a.DCR`, `a.kdc`, `a.K25`, `a.nrw` → `FileKind.Raw`).
  - `CrossPlatformHashTests`: `TestImages.PatternJpeg(1600, 1200, seed: 7)`, `PatternJpeg(800, 600, seed: 7, quality: 60)` ve `Data/kucuk.heic` için `ImageHasher.Print(...).Hash` ile `QualityMeter.Measure(...)` sabit beklenen değerlere eşit. Değerler Step 3'te Mac'te bir kez ölçülüp teste yazılır. CI'da Windows aynı değeri vermelidir; bu Hedef 3'ün kanıtı.
  - `FormatSamplesTests`: `testdata/formats/` yoksa atlanır (`Skip`). Varsa her dosya için:
    - `ImageDecoder.Decode(..., maxWidth: 256)` null değil.
    - RAW'da `ReadSize` genişliği ≥ 1024.
    - Adında `dikey` geçen dosyada yönlü sonuç `Height > Width` (Review Focus 1).
- [ ] **Step 2: Kırmızı.** Run: `dotnet test --filter "Cache_DefaultPath|Classify_Kodak|CrossPlatformHash"`.
- [ ] **Step 3: Uygulama.** `CrossPlatformHashTests` beklenen değerleri Mac'te ölçülüp yazılır.
- [ ] **Step 4: Bütün testler yeşil.** Run: `dotnet test FotoDuzenleyici.sln -c Release`.
- [ ] **Step 5: Commit:** `Çekirdek: önbellek sürümü 2, Kodak/Nikon RAW, iki sistemde aynı hash`

### Task 6: CI ve belgeler

**Files:**
- Modify: `.github/workflows/build.yml` (`mac` işi), `README.md`, `README.en.md`, `CHANGELOG.md`, `YOL_HARITASI.md`

- [ ] **Step 1: CI.** `mac` işinin adı `Mac'te derleme ve test` olur. Adım `dotnet test FotoDuzenleyici.sln -c Release` (derlemeyi de yapar).
- [ ] **Step 2: README / README.en.**
  - "Kaynaktan derleme": testler Mac'te de koşar; uygulama hâlâ yalnız Windows'ta.
  - Örnek dosya testleri için `testdata/formats/`: kullanıcı kendi makinelerinden birer örnek koyar, `dikey` adlandırması da anlatılır. Klasör git'e girmez.
  - Teşekkür bölümüne SkiaSharp (MIT), Magick.NET / ImageMagick (Apache-2.0), libheif (LGPL-3.0) ve LibRaw (LGPL-2.1 / CDDL-1.0) eklenir.
- [ ] **Step 3: CHANGELOG `[Yayınlanmamış]`.**
  - **Değişti:** fotoğraflar artık SkiaSharp / Magick.NET ile çözülür. Benzerlik ve kalite önbelleği ilk taramada yeniden hesaplanır; kararlar korunur. Benzer grupları ve bulanık / karanlık puanları önceki sürümden çok az farklı çıkabilir.
  - **Değişti:** Geri Dönüşüm Kutusu'na gidemeyen kaynak dosya Düzenle'de artık kalıcı silinmez, yerinde kalır ve hata olarak raporlanır.
  - **Eklendi:** Kodak (`.dcr` `.kdc` `.k25`) ve Nikon `.nrw` RAW dosyaları.
- [ ] **Step 4: YOL_HARITASI.** "Windows'tan bağımsız çekirdek" maddesi ✅ (Aşama 1) olur.
- [ ] **Step 5: Son denetim.** Run: `dotnet test FotoDuzenleyici.sln -c Release` (Mac) ve YAML denetimi `ruby -ryaml -e 'YAML.load_file(".github/workflows/build.yml")'`. Expected: yeşil, hata yok.
- [ ] **Step 6: Commit:** `CI ve belgeler: Mac'te testler, Aşama 1`
- [ ] **Step 7: PR ve CI (kullanıcı onayıyla).** Üç iş yeşil olmalı. Windows'ta `CrossPlatformHashTests` Mac'te ölçülen değerleri vermelidir. Vermiyorsa önce sebep aranır (Skia / Magick sürüm farkı, çözme yolu); beklenen değer değiştirilmez.

## Notlar

- Aşama 0 PR'ı (#2) birleşmeden bu plan başlamaz; bu plan onun üzerine kurulur.
- Spec'teki "Finder'da göster / varsayılan uygulamayla aç" Mac karşılıkları `IShell` uygulamasıdır ve App
  tarafındadır. Mac'te arayüz Aşama 3'te geleceği için orada yazılır. Bu aşamada Mac'e özgü olarak yalnız
  çekirdek kullanır: Çöp Sepeti ve disk kimliği.
- Video küçük resmi için spec'teki `IVideoThumbnails` arayüzü yerine `ThumbnailLoader.DefaultDecoder`'a verilen
  bir fonksiyon kullanılır. Tek yöntemli bir arayüzün getireceği bir şey yok; LibVLC uygulaması Aşama 3'te aynı
  imzayı verir.
- `OrdinalIgnoreCase` yol karşılaştırmaları (106 yer) olduğu gibi kalır: NTFS, APFS ve exFAT varsayılan olarak büyük/küçük harf duyarsız. Büyük/küçük harf duyarlı APFS desteklenmez (spec'in kısıtı).
