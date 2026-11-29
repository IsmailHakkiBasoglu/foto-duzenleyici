# Görüntüleyici — Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Galeriden ve ay görünümünden açılan, uygulama içi görüntüleyici. İçinde şunlar var:

- büyük resim ve yakınlaştırma;
- bilgi paneli ve Haritada aç;
- video oynatma;
- seri çekim yığınları;
- yalnız JPEG yön etiketini değiştiren kayıpsız döndürme ve aynalama;
- işaretle → Gözden geçir → at akışı.

**Architecture:**

- **Core** WPF'siz parçalar; hepsi test edilir:
  - `Orientation` / `OrientationWriter`: yön tablosu ve 2 baytlık yerinde yazma;
  - `RotationJournal`: günlük ve geri alma;
  - `MediaInfo`: açılışta okunan EXIF ayrıntısı;
  - `Bursts`: zaman ve makineye göre seri.
- **ViewModels:**
  - Ay görünümündeki işaret / Gözden geçir / at mantığı `MarkSession`'a taşınır. Ay görünümü ve galeri aynı oturum sınıfını kullanır.
  - `ViewerViewModel` bir `MonthPhoto` listesi üzerinde gezer. Ay görünümünün Ayıkla'sı bu görüntüleyiciye devredilir; `MonthViewModel`'in bugünkü genel API'si yönlendirmeyle korunur, böylece `MonthTriageTests` değişmeden geçer.
- **App:**
  - `ViewerView` user control: resim/zoom, panel, şerit, video, tuşlar, tam ekran.
  - `DiscardReviewView`: ay görünümünden çıkarılan Gözden geçir ekranı.

**Tech Stack:** .NET 8, WPF (`MediaElement`), WPF-UI, CommunityToolkit.Mvvm, MetadataExtractor, xUnit (tr-TR kültürü, `Fakes` / `UiFakes`, `TestMedia`).

**Spec:** `docs/superpowers/specs/2026-11-29-goruntuleyici-design.md`

## Global Constraints

- **Döndürme:**
  - Yalnız `.jpg`/`.jpeg`, IFD0'da Orientation (0x0112) SHORT×1 varsa ve XMP `tiff:Orientation` yoksa.
  - Yalnız o etiketin **2 baytı** yerinde yazılır. Dosya uzunluğu, öbür bütün baytlar, oluşturma ve son yazma zamanı aynı kalır.
  - Doğrulama tutmazsa asıl baytlar geri yazılır.
- **Atma:** Delete yalnız işaretler. Atma yalnız Gözden geçir'deki düğmeyle, bugünkü `Discarder.Plan`/`Run` ile yapılır (Geri Dönüşüm Kutusu, alamazsa `_Ayiklananlar\Ayikla`).
- **İnternet:** uygulama ağ isteği yapmaz. Haritada aç `IShell.OpenUrl` ile varsayılan tarayıcıyı açar. URL biçimi:
  `https://www.openstreetmap.org/?mlat={lat}&mlon={lon}#map=16/{lat}/{lon}` (5 ondalık, `InvariantCulture`).
- **Seri:**
  - Aynı Make+Model+Serial; ardışık iki kare arası ≤ 2 s (SubSec hesaba katılır).
  - İki tarih de `DateSource.Exif`; en az 3 kare; yalnız `FileKind.Photo`.
  - Sabitler `Bursts.MaxGap = TimeSpan.FromSeconds(2)`, `Bursts.MinFrames = 3`.
- **Ayarlar:**
  - `AppSettings.ViewerInfoOpen` (varsayılan `true`);
  - `AppSettings.GalleryStackBursts` (varsayılan `true`).
- **Döndürme günlüğü:**
  - Yer: `<zaman çizelgesi kökü>\_Gunluk\Dondur-yyyyMMdd-HHmmss.jsonl`. Görüntüleyicinin her açılışında ilk döndürmede oluşturulur.
  - Satır: `{"path":…,"offset":…,"from":1,"to":6,"time":…}`.
- **Kopya metinleri** (birebir):
  - "Bu video burada oynatılamıyor (Windows bu biçimi açamıyor)"
  - "Varsayılan uygulamayla aç"
  - "Atılacak · geri almak için Delete"
  - "RAW önizlemesi yok"
  - "↑ ↓ seri içinde"
  - "Serileri topla"
  - "Haritada aç ↗"
- Gerçek arşive (`D:\1- HERKES\...`) hiçbir şey yazılmaz ya da çalıştırılmaz. Denemeler geçici klasörde yapılır.
- **Commit:** iletiler Türkçe; `Co-Authored-By: Claude` ve "Generated with Claude Code" **eklenmez**.
- **Testler:**
  - Görev içinde: `dotnet test D:\FotoDuzenleyici\FotoDuzenleyici.Tests --filter FullyQualifiedName~<Sınıf>`.
  - Görev sonunda tam takım: `dotnet test D:\FotoDuzenleyici\FotoDuzenleyici.Tests`.
  - Her yeni test sınıfı ctor'da `CultureInfo.CurrentCulture = new CultureInfo("tr-TR")` yapar.

## Review Focus

1. **Büyük-sonlu (MM) TIFF'li JPEG:** yön baytları doğru yerde ve doğru sırada yazılır. → Task 1 `Write_BigEndian_PatchesTwoBytes`.
2. **Başka programın kilitlediği dosya:** döndürme hata döner, dosya değişmez, günlüğe satır yazılmaz. → Task 1 `Write_LockedFile_FailsUnchanged`; Task 7 `Rotate_WriteFails_NoJournalLine`.
3. **Dosya dışarıda değişmiş:** katalogdaki yön diskteki yönle aynı değil, döndürme reddedilir. → Task 1 `Write_ExpectedMismatch_Refuses`.
4. **Ayın son gecesi seri:** ay sınırını aşan seri ay içinde bölünür, çökme yok. → Task 8 `Build_BurstAcrossMonthEnd_SplitPerMonth`.
5. **Yığının baş karesi atıldı:** galeri yeniden kurulunca yığın kalan karelerle görünür, sayı doğru. → Task 8 `GalleryDiscard_StackHeadRemoved_NextFrameHeads`.
6. **Negatif koordinat** (güney/batı): metin ve URL eksi işaretiyle, nokta ile. → Task 5 `MapLink_Negative_InvariantDots`.

---

### Task 1: Yön tablosu ve yerinde yazma (Core)

**Files:**
- Create: `FotoDuzenleyici.Core/Orientation.cs` (`OrientOp`, `Orientation`, `OrientationCheck`, `OrientationWriter`)
- Modify: `FotoDuzenleyici.Tests/TestMedia.cs`. `Jpeg(...)` şu isteğe bağlı parametreleri alır:
  - `int? orientation` (IFD0'a 0x0112 SHORT);
  - `bool bigEndian` ("MM" ve büyük-sonlu yazım);
  - `string? xmp` (APP1 `http://ns.adobe.com/xap/1.0/\0` + metin).
- Test: `FotoDuzenleyici.Tests/OrientationTests.cs`

**Interfaces:**
- Produces:
  - `public enum OrientOp { RotateRight, RotateLeft, MirrorHorizontal }`
  - `public static class Orientation { public static int Compose(int current, OrientOp op); public static bool SwapsAxes(int o) /* 5–8 */; }`
  - `public sealed record OrientationCheck(bool Ok, int Current, long Offset, bool BigEndian, string? Reason);`
  - `public static class OrientationWriter { public static OrientationCheck Check(string path); public static string? Write(string path, int expectedOld, int newValue); }`
    - `Write`: `null` = başarı, yoksa Türkçe hata metni.
    - `Offset`: değerin dosyadaki bayt konumu.

- [ ] **Step 1: Testleri yaz**

  **`Compose`:**
  - `Compose_AllValues`: 24 beklenen değerin tamamı satır içi tabloyla.
    - `RotateRight`: 1→6, 6→3, 3→8, 8→1, 2→7, 7→4, 4→5, 5→2.
    - `RotateLeft`: tersi.
    - `MirrorHorizontal`: 1↔2, 3↔4, 5↔6, 7↔8.
  - `Compose_FourRightsIdentity`: her o için 4 kez sağa = o.
  - `Compose_MirrorTwiceIdentity`: her o için 2 kez aynala = o.

  **`Check`:**
  - `Check_PlainJpeg_Ok`: `orientation:1` → Ok, Current 1, `Offset > 0`.
  - `Check_NoTag_Refuses`: Reason == "Bu dosyada yön etiketi yok".
  - `Check_Xmp_Refuses`: xmp içinde `tiff:Orientation="1"` → Reason == "Bu dosyada XMP yön bilgisi var".
  - `Check_NotJpeg_Refuses`: `.png` → Reason == "Yalnız JPEG döndürülebilir".
  - `Check_ReadOnly_Refuses`: Reason == "Dosya salt okunur".

  **`Write`:**
  - `Write_LittleEndian_PatchesTwoBytes`:
    - önce/sonra baytlar karşılaştırılır; uzunluk aynı;
    - farklı bayt sayısı ≤ 2 ve hepsi `[Offset, Offset+1]` içinde;
    - `Check(path).Current == 6`.
  - `Write_BigEndian_PatchesTwoBytes`: aynı, `bigEndian:true`.
  - `Write_KeepsFileTimes`: önce `CreationTimeUtc`/`LastWriteTimeUtc` 2020-01-02'ye ayarlanır; sonra aynı.
  - `Write_ExpectedMismatch_Refuses`: dosyada 1 varken `expectedOld:6` → hata metni döner, baytlar aynı.
  - `Write_LockedFile_FailsUnchanged`: `FileShare.None` ile açıkken → hata metni, baytlar aynı.
  - `Write_MetadataStillReadable`: yazmadan sonra `Scanner.ReadFile` aynı Make, Taken ve SubSec'i verir, Orientation 6.

- [ ] **Step 2: Çalıştır, kırmızıyı gör**
  Run: `dotnet test D:\FotoDuzenleyici\FotoDuzenleyici.Tests --filter FullyQualifiedName~OrientationTests`
  Expected: derleme hatası (`Orientation` yok).

- [ ] **Step 3: Uygula**
  - `Check`:
    - İlk 64 KB okunur.
    - SOI'den sonra segmentler gezilir.
    - `Exif\0\0` APP1'de TIFF başlığı (II/MM, 42) ve IFD0 girdileri okunur.
    - 0x0112 girdisinde tür 3 ve sayı 1 aranır; değer konumu girdi + 8.
    - Herhangi bir APP1 XMP içinde `tiff:Orientation` metni aranır.
    - Salt okunurluk `FileAttributes.ReadOnly` ile denetlenir.
  - `Write`:
    1. Zamanlar okunur.
    2. `FileStream(path, Open, ReadWrite, FileShare.None)` açılır; bütün dosya belleğe alınır.
    3. `Check` mantığıyla konum bulunur; eski değer `expectedOld` ile karşılaştırılır.
    4. 2 bayt yazılır, `Flush(true)` yapılır.
    5. Zamanlar geri konur.
    6. Dosya yeniden okunur ve karşılaştırılır (uzunluk + o 2 bayt dışı).
    7. Tutmazsa bellek kopyası yazılır, zamanlar geri konur, "Doğrulama tutmadı; dosya eski hâline döndürüldü" döner.

  IO istisnaları Türkçe metne çevrilir: "Dosya açılamadı: {ex.Message}".

- [ ] **Step 4: Çalıştır, yeşili gör** (aynı komut). Expected: PASS.
- [ ] **Step 5: Commit** — `git commit -m "Core: kayıpsız yön etiketi yazma"`

### Task 2: Döndürme günlüğü ve geri alma (Core)

**Files:**
- Create: `FotoDuzenleyici.Core/RotationJournal.cs`
- Test: `FotoDuzenleyici.Tests/RotationJournalTests.cs`

**Interfaces:**
- Consumes: `OrientationWriter.Check`, `OrientationWriter.Write` (Task 1).
- Produces:
  - `public sealed record RotationEntry(string Path, long Offset, int From, int To, DateTime Time);`
  - `public sealed record RotationUndoResult(int Undone, IReadOnlyList<string> Skipped);`
    - `Skipped`: "ad.jpg: neden" metinleri.
  - `public static class RotationJournal`:
    - `const string Prefix = "Dondur-"`;
    - `static string NewPath(string root, DateTime now)` → `root\_Gunluk\Dondur-yyyyMMdd-HHmmss.jsonl`;
    - `static void Append(string journal, RotationEntry e)` (klasörü oluşturur, satır ekler);
    - `static IReadOnlyList<RotationEntry> Read(string journal)` (bozuk satırı atlar);
    - `static bool IsRotationJournal(string path)` (ad öneki ve ilk geçerli satırda `offset` alanı);
    - `static IEnumerable<string> FindJournals(string dir)`;
    - `static RotationUndoResult Undo(string journal)`.

- [ ] **Step 1: Testleri yaz**
  - `NewPath_Format`: `NewPath(@"C:\a", new(2026,11,30,9,5,7))` == `@"C:\a\_Gunluk\Dondur-20261130-090507.jsonl"`.
  - `AppendRead_RoundTrip`: iki satır yazılır, ikisi okunur; bozuk satır eklenince yine iki satır okunur.
  - `IsRotationJournal_TrueForOurs_FalseForExecutorJournal`: Executor günlüğü gibi bir `.jsonl` (`Source`/`Target` alanları) → false.
  - `Undo_RestoresFromValues_LastFirst`:
    - Bir dosya 1→6→3 döndürülür (iki satır, gerçek `Write` ile).
    - `Undo` sonrası `Check().Current == 1`, `Undone == 2`.
  - `Undo_ChangedFile_Skipped`:
    - Satır 1→6 der ama dosyada 3 var.
    - `Skipped` "x.jpg" içerir, dosyada hâlâ 3 var, `Undone == 0`.
  - `Undo_MissingFile_Skipped`: dosya silinmiş → Skipped'te "artık yok".

- [ ] **Step 2: Kırmızı.** Run: `... --filter FullyQualifiedName~RotationJournalTests`. Expected: derleme hatası.
- [ ] **Step 3: Uygula.** JSON alan adları küçük harf (`JsonNamingPolicy.CamelCase`). Undo satırları sondan başa gezer; her satırda `Write(path, e.To, e.From)` çağırır.
- [ ] **Step 4: Yeşil.**
- [ ] **Step 5: Commit** — `"Core: döndürme günlüğü ve geri alma"`

### Task 3: Açılışta EXIF ayrıntısı (Core)

**Files:**
- Create: `FotoDuzenleyici.Core/MediaInfo.cs`
- Modify: `FotoDuzenleyici.Tests/TestMedia.cs`. `Jpeg(...)` şu isteğe bağlı parametreleri alır (Exif IFD'ye RATIONAL, tür 5):
  - `string? lens` (0xA434);
  - `(int n, int d)? fNumber` (0x829D);
  - `(int n, int d)? exposure` (0x829A);
  - `int? iso` (0x8827);
  - `(int n, int d)? focal` (0x920A);
  - `(double lat, double lon)? gps` (GPS IFD 0x8825: Ref + 3'lü RATIONAL).
- Test: `FotoDuzenleyici.Tests/MediaInfoTests.cs`

**Interfaces:**
- Produces:
  - `public sealed record MediaDetails(string? Lens, double? FNumber, double? ExposureSeconds, int? Iso, double? FocalLength, double? Latitude, double? Longitude, TimeSpan? Duration, int? Width, int? Height, double? Fps);`
  - `public static class MediaInfo`:
    - `static MediaDetails Read(string path)`: okunamazsa bütün alanlar null; istisna atmaz.
    - `static MediaDetails Empty { get; }`

- [ ] **Step 1: Testleri yaz**
  - `Read_ExposureFields`:
    - Girdi: lens "XF33mmF1.4 R LM WR", fNumber (2,1), exposure (1,250), iso 160, focal (33,1).
    - Beklenen: aynı değerler; `ExposureSeconds == 0.004`.
  - `Read_Gps_SouthWestNegative`: gps (-33.8688, -151.2093) → `Latitude ≈ -33.8688` ve `Longitude ≈ -151.2093` (1e-4).
  - `Read_Missing_AllNull`: yalnız make/taken olan JPEG → Lens, FNumber, Latitude null.
  - `Read_Video_Duration`: `TestMedia.Mp4(...)` → `Duration` null değil ya da süre alanı yoksa null; istisna yok.
  - `Read_Garbage_Empty`: rastgele baytlı `.jpg` → `MediaDetails.Empty` ile eşit.

- [ ] **Step 2: Kırmızı.** `--filter FullyQualifiedName~MediaInfoTests`
- [ ] **Step 3: Uygula** (`ImageMetadataReader.ReadMetadata`):
  - `ExifSubIfdDirectory`: LensModel; yoksa LensMake + LensSpecification. FNumber, ExposureTime, ISO, FocalLength.
  - `GpsDirectory.TryGetGeoLocation`.
  - `QuickTimeMovieHeaderDirectory.TagDuration`; `QuickTimeTrackHeaderDirectory` genişlik/yükseklik.
  - QuickTime GPS etiketi MetadataExtractor'da varsa ISO 6709 metni çözülür, yoksa null.
- [ ] **Step 4: Yeşil.**
- [ ] **Step 5: Commit** — `"Core: görüntüleyici için EXIF ayrıntısı"`

### Task 4: Seri çekim gruplama (Core)

**Files:**
- Create: `FotoDuzenleyici.Core/Bursts.cs`
- Test: `FotoDuzenleyici.Tests/BurstsTests.cs` (`MediaFile` nesneleri doğrudan kurulur, dosya gerekmez)

**Interfaces:**
- Produces: `public static class Bursts`:
  - `static readonly TimeSpan MaxGap` (2 s); `const int MinFrames = 3`;
  - `static IReadOnlyList<IReadOnlyList<MediaFile>> Group(IReadOnlyList<MediaFile> files)`:
    - gruplar zamana göre artan sırada;
    - grup içi kareler artan sırada;
    - seri olmayan dosya hiçbir grupta yer almaz.

- [ ] **Step 1: Testleri yaz**
  - `Group_ThreeWithinTwoSeconds_OneGroup`: 10:00:00, :01, :03 → bir grup, 3 kare.
  - `Group_GapOverTwo_Splits`: :00, :01, :04, :05, :06 → bir grup (son üç); ilk ikisi 2 kare olduğu için seri değil.
  - `Group_TwoFrames_NoGroup`.
  - `Group_DifferentCamera_Splits`: aynı saniyelerde iki model → her biri ayrı değerlendirilir.
  - `Group_SameModelDifferentSerial_Splits`.
  - `Group_SubSecSameSecond`: aynı saniye, SubSec "10", "40", "70" → bir grup, SubSec sırasıyla.
  - `Group_NonExifDate_Excluded`: `DateSource.FileName` olanlar gruba girmez.
  - `Group_VideosAndRaw_Ignored`.

- [ ] **Step 2: Kırmızı.** `--filter FullyQualifiedName~BurstsTests`
- [ ] **Step 3: Uygula.**
  - Zaman anahtarı: `Taken + SubSec` (SubSec'in ilk 3 hanesi milisaniye sayılır).
  - (Make, Model, Serial) başına sıralanır; ardışık fark ≤ MaxGap olanlar zincirlenir; ≥ MinFrames olanlar alınır.
- [ ] **Step 4: Yeşil.**
- [ ] **Step 5: Commit** — `"Core: seri çekim gruplama"`

### Task 5: Bilgi satırları, harita bağlantısı, kabuk eklemeleri

**Files:**
- Create: `FotoDuzenleyici.ViewModels/InfoLines.cs` (`InfoLine`, `InfoLines`, `MapLink`)
- Modify:
  - `FotoDuzenleyici.ViewModels/Services.cs`: `IShell` alır:
    - `void OpenUrl(string url)`;
    - `void RevealFile(string path)` (Gezgin'de dosya seçili).
  - `FotoDuzenleyici.App/Shell/WpfServices.cs`:
    - `OpenUrl`: `Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })`;
    - `RevealFile`: `explorer.exe /select,"path"`.
  - `FotoDuzenleyici.Tests/UiFakes.cs`: `FakeShell.Urls`, `FakeShell.Revealed` listeleri.
  - `IShell`'i uygulayan öbür sahteler de güncellenir (`grep -rn ": IShell"`).
- Test: `FotoDuzenleyici.Tests/InfoLinesTests.cs`

**Interfaces:**
- Consumes: `MediaDetails` (Task 3), `Orientation.SwapsAxes` (Task 1).
- Produces:
  - `public sealed record InfoLine(string Label, string Text);`
  - `public static class InfoLines { public static IReadOnlyList<InfoLine> Build(MediaFile file, MediaDetails d); }`
  - `public static class MapLink`:
    - `static string? Coordinates(MediaDetails d)` → "41.00820, 28.97840";
    - `static string? For(MediaDetails d)` → URL, GPS yoksa null.

- [ ] **Step 1: Testleri yaz** (tr-TR)
  - `Build_Photo_AllRows`:
    - Girdi: Taken 2026-08-14 17:32:08 (Exif), Make "FUJIFILM", Model "X-T5", 7728×5152, 14,2 MB, ayrıntılar Task 3'teki gibi.
    - Beklenen satırlar ve sıra:
      - ("Çekim", "14 Ağustos 2026 Cuma, 17:32:08")
      - ("Makine", "FUJIFILM X-T5")
      - ("Objektif", "XF33mmF1.4 R LM WR")
      - ("Ayarlar", "f/2 · 1/250 sn · ISO 160 · 33 mm")
      - ("Dosya", "7728 × 5152 · 14,2 MB")
  - `Build_ModelStartsWithMake_NoRepeat`: Make "Canon", Model "Canon EOS 250D" → "Canon EOS 250D".
  - `Build_LongExposure`: 2,5 s → "2,5 sn"; 1 s → "1 sn".
  - `Build_DateFromFileName_ShowsSource`: `DateSource.FileName` → Çekim metni " (dosya adından)" ile biter; `FileTime` → " (dosya zamanından)".
  - `Build_Rotated_SwapsDimensions`: Orientation 6, 7728×5152 → "5152 × 7728".
  - `Build_Missing_RowsHidden`: ayrıntı boş → "Objektif" ve "Ayarlar" satırı yok.
  - `Build_Video_Duration`: 42 s → ("Süre", "0:42").
  - `MapLink_Format`: (41.0082, 28.9784) → Coordinates "41.00820, 28.97840"; URL `https://www.openstreetmap.org/?mlat=41.00820&mlon=28.97840#map=16/41.00820/28.97840`.
  - `MapLink_Negative_InvariantDots`: (-33.8688, -151.2093) → "-33.86880, -151.20930"; URL'de virgül yok.
  - `MapLink_NoGps_Null`.

- [ ] **Step 2: Kırmızı.** `--filter FullyQualifiedName~InfoLinesTests`
- [ ] **Step 3: Uygula.** Ayarlar satırı mevcut parçaları " · " ile birleştirir. Boyut metni `Sizes.Text`.
- [ ] **Step 4: Yeşil**, sonra tam takım (IShell değişti).
- [ ] **Step 5: Commit** — `"Bilgi paneli satırları ve Haritada aç bağlantısı"`

### Task 6: İşaret oturumu (MarkSession) ay görünümünden ayrılır

**Files:**
- Create: `FotoDuzenleyici.ViewModels/MarkSession.cs`
- Modify:
  - `FotoDuzenleyici.ViewModels/MonthViewModel.Triage.cs`: işaret / Gözden geçir / atma `MarkSession`'a taşınır. Genel üyeler aynı adla yönlendirme olarak kalır:
    - özellikler: `MarkedCount`, `MarkedSize`, `HasMarked`, `MarkedText`, `LeaveQuestion`, `IsReview`, `ReviewLines`, `ReviewTotal`, `HasRejectRoute`, `DiscardButtonText`, `IsDiscarding`, `ResultMessage`, `HasFailures`, `DiscardProgress`, `DiscardTask`, `Discarded`;
    - komutlar: `ToggleMark`, `ToggleKeepRaw`, `OpenReview`, `Unmark`, `CancelReview`, `Discard`.

    `MarkSession.PropertyChanged` aynı adla yeniden yayınlanır.
- Test: `FotoDuzenleyici.Tests/MarkSessionTests.cs` + mevcut `MonthTriageTests` (değişmeden)

**Interfaces:**
- Produces: `public sealed partial class MarkSession : ObservableObject`
  - Kurucu: `MarkSession(Services s, string root, string logDir, Func<IReadOnlyList<MonthPhoto>> photos)`.
    - `photos`: işaret aranacak bütün karolar; galeride gizli seri kareleri dahil.
  - Bugünkü Triage'daki işaret, Gözden geçir ve atma üyeleri aynı ad ve anlamla (yukarıdaki liste).
  - Ek üyeler:
    - `void Refresh()`: karolar değişince abone olur, sayıları yeniler; bugünkü `PhotosChanged` işi.
    - `[RelayCommand] void DropMarks()`: bütün işaretleri kaldırır, `IsReview = false`.
    - `event Action<DiscardResult>? DiscardFinished`.
  - `Discarded`: oturum boyunca atılanlar.
  - `RequestStop()`, `CheckLeave(ref bool ok)`: bugünkü anlamla.
- Consumes: `Discarder.Plan` / `Discarder.Run` (mevcut).

- [ ] **Step 1: Testleri yaz** (`MarkSession` doğrudan, `Fakes` + `FakeBin`)
  - `Marks_CountAcrossHiddenFrames`: `photos` listesi görünmeyen bir kareyi de içerir; o kare işaretlenince `MarkedCount == 1`.
  - `Discard_RaisesFinished_RecordsDiscarded`: 2 işaret → `Discard` → `DiscardFinished` bir kez, `Discarded.Count == 2`, işaretler kalktı.
  - `DropMarks_ClearsAndClosesReview`.
  - `LeaveQuestion_WhenMarked`: "1 dosya atılmak üzere işaretli. Bırakıp çıkılsın mı?".

- [ ] **Step 2: Kırmızı.** `--filter FullyQualifiedName~MarkSessionTests`
- [ ] **Step 3: Taşı.**
  - `MonthViewModel` kurucusunda `Marks = new MarkSession(_s, Root, _logDir, () => Photos)` kurulur; `public MarkSession Marks { get; }` eklenir.
  - `Apply` içindeki karo düşme işi `MonthViewModel`'de `DiscardFinished` işleyicisinde kalır: `SetPhotos(remaining)`, `Current` düzeltmesi.
- [ ] **Step 4: Yeşil.**
  - Run: `--filter "FullyQualifiedName~MarkSessionTests|FullyQualifiedName~MonthTriageTests|FullyQualifiedName~MonthTimelineTests|FullyQualifiedName~GalleryReviewFixTests"`.
  - Expected: PASS. `MonthTriageTests` dosyası **hiç değişmemiş** olmalı (`git diff --stat` ile göster).
- [ ] **Step 5: Commit** — `"İşaret oturumu ay görünümünden ayrıldı"`

### Task 7: Görüntüleyici ViewModel

**Files:**
- Create: `FotoDuzenleyici.ViewModels/ViewerViewModel.cs`
- Modify:
  - `FotoDuzenleyici.ViewModels/MonthPhoto.cs`:
    - `IReadOnlyList<MonthPhoto> Burst { get; internal set; }` (boş: seri değil; dolu: serinin bütün kareleri, kendisi dahil, artan zaman);
    - `bool InBurst`;
    - `[ObservableProperty] int stackCount` (galeride yığın başı ise kare sayısı, değilse 0);
    - `bool IsStack`;
    - `string StackText` ("×12");
    - `public static class BurstLinks { public static void Assign(IReadOnlyList<MonthPhoto> photos); }`: `Bursts.Group` ile her karenin `Burst`'ünü atar. `MonthViewModel.SetPhotos` bunu çağırır; ay ızgarası toplanmaz ama görüntüleyici şeridi çalışır.
  - `FotoDuzenleyici.ViewModels/Settings.cs`: `ViewerInfoOpen = true`, `GalleryStackBursts = true`.
  - `FotoDuzenleyici.ViewModels/MonthViewModel.Triage.cs`:
    - `[ObservableProperty] ViewerViewModel? viewer`.
    - `IsTriage` ⇔ `Viewer != null`.
    - `StartTriage(p)` görüntüleyiciyi `Photos` üzerinde ve `Marks` ile kurar; `CloseTriage` → `Viewer = null`.
    - `Current`, `Position`, `Next1`, `Next`, `Previous`, `MarkAndNext`, `DiscardAndNext`, `KeepAndNext` görüntüleyiciye yönlendirilir.
    - `Viewer.CloseRequested` → `CloseTriage`.
    - Ay görünümünden kapatınca Gözden geçir **açılmaz** (spec).
- Test: `FotoDuzenleyici.Tests/ViewerViewModelTests.cs` + mevcut `MonthTriageTests` (değişmeden)

**Interfaces:**
- Consumes:
  - `MarkSession` (Task 6);
  - `Orientation`, `OrientationWriter` (Task 1);
  - `RotationJournal` (Task 2);
  - `MediaInfo` (Task 3);
  - `InfoLines`, `MapLink` (Task 5).
- Produces: `public sealed partial class ViewerViewModel : ObservableObject`
  - Kurucu: `ViewerViewModel(Services s, AppSettings settings, IReadOnlyList<MonthPhoto> items, MonthPhoto start, MarkSession marks, string root, Func<string, MediaDetails>? readInfo = null, Func<DateTime>? now = null)`.
    - `items`: gezinme listesi; yığın başı ise ← → onu tek öğe sayar.
    - `readInfo` null ise `MediaInfo.Read` arka planda; test kancası verilirse eşzamanlı.
  - Gezinme ve konum:
    - `Items`, `Item` (öğe), `Current` (gösterilen kare);
    - `Position` ("3 / 1.284"), `BurstPosition` ("3 / 12"), `HasBurst` (`Current.InBurst`), `Next1`.
  - Gezinme komutları: `Next`, `Previous`, `First`, `Last`, `BurstNext`, `BurstPrevious`, `ShowFrame(MonthPhoto)`.
  - İşaret komutları: `MarkAndNext`, `DiscardAndNext`, `KeepAndNext`, `ToggleKeepRaw`.
  - RAW: `ShowingRaw`, `ToggleRaw`, `DisplayFile` (`ShowingRaw ? Current.Raws[0] : Current.File`).
  - Bilgi paneli: `IsInfoOpen` (ayara yazılır, `TrySave`), `ToggleInfo`, `InfoRows` (`IReadOnlyList<InfoLine>`), `Coordinates`, `OpenMap`, `RevealFile`, `OpenDefault`.
  - Döndürme: `CanRotate`, `RotateReason`, `RotateError` (`string?`; son döndürme hatası, öğe değişince temizlenir), `RotateRight`, `RotateLeft`, `Mirror`, `event Action<MediaFile>? FileRotated`, `JournalPath` (ilk döndürmeden önce null).
  - Kapatma ve video: `Close`, `event Action? CloseRequested`, `VideoFailed` (görünüm yazar).
- Davranış:
  - Seri öğesine gelince ilk kare gösterilir.
  - `Current` değişince `ShowingRaw = false`; bilgi ve `CanRotate` yenilenir.
  - `CanRotate`: video, RAW gösterimi ya da `Check` reddi varsa false; `RotateReason` = Check metni.
    - Video için: "Videolar döndürülmez".
    - RAW için: "RAW döndürülmez".
  - Döndürme sırası:
    1. `Write(path, file.Orientation, new)`.
    2. Başarıysa `RotationJournal.Append` (dosya `NewPath(root, now())`, ilk seferde sabitlenir).
    3. `file.Orientation = new`; `FileRotated` tetiklenir.
    4. Hata ise `RotateError` özelliğine yazılır, günlük yazılmaz.

- [ ] **Step 1: Testleri yaz** (geçici klasörde `TestMedia.Jpeg` dosyaları; `readInfo` kancası)
  - **Gezinme:**
    - `Next_Previous_Bounds`: ilk öğede Previous etkisiz; sondan Next etkisiz; Home/End.
    - `Position_Text`: 3. öğe / 1284 → "3 / 1.284".
    - `StackItem_ShowsFirstFrame_BurstNav`: öğe yığın başı (Burst 12) → Current == Burst[0]; BurstNext → Burst[1]; BurstPosition "2 / 12"; Next → sonraki öğe.
    - `UnstackedBurstFrame_StripStillWorks`: yığınsız liste, kare seride → HasBurst, BurstNext seri içindeki sonraki kareye gider.
  - **İşaret:**
    - `MarkAndNext_MarksShownFrameOnly`: yığında 2. kare gösterilirken Delete → yalnız o kare işaretli, `Marks.MarkedCount == 1`.
  - **RAW:**
    - `ToggleRaw_OnlyWithRaw`: RAW eşi yoksa etkisiz; varsa `DisplayFile` RAW olur; Next sonrası false.
  - **Bilgi paneli:**
    - `ToggleInfo_PersistsSetting`: `Settings.Stored.ViewerInfoOpen == false`.
    - `OpenMap_CallsShell`: GPS'li ayrıntı → `FakeShell.Urls` tek URL; GPS yoksa `OpenMapCommand.CanExecute == false`.
  - **Döndürme:**
    - `RotateRight_WritesJournalAndUpdates`: orientation 1 JPEG → Orientation 6, `FileRotated` bir kez, günlükte 1 satır (from 1, to 6), JournalPath `root\_Gunluk\Dondur-…`.
    - `Rotate_Video_Disabled`: `CanRotate == false`, RotateReason "Videolar döndürülmez".
    - `Rotate_WriteFails_NoJournalLine`: dosya kilitli → `RotateError` dolu, JournalPath null, Orientation 1.
  - **Kapatma:**
    - `Close_RaisesCloseRequested`.
  - **Ay görünümü:**
    - `Month_BurstLinksAssigned`: ayda 3 karelik seri → her karenin `Burst.Count == 3`, ay `Photos.Count` değişmez.
    - `Month_StartTriage_CreatesViewer_CloseKeepsMarks`: `MonthViewModel` üzerinde; işaretle, kapat → `Viewer == null`, `IsReview == false`, `MarkedCount == 1`.

- [ ] **Step 2: Kırmızı.** `--filter FullyQualifiedName~ViewerViewModelTests`
- [ ] **Step 3: Uygula.**
- [ ] **Step 4: Yeşil:** `ViewerViewModelTests` + `MonthTriageTests` (değişmeden) + tam takım.
- [ ] **Step 5: Commit** — `"Görüntüleyici ViewModel; Ayıkla görüntüleyiciye devredildi"`

### Task 8: Galeride seriler ve galeriden görüntüleyici

**Files:**
- Modify:
  - `FotoDuzenleyici.ViewModels/GalleryViewModel.cs`:
    - imza `Build(MediaCatalog c, KindFilter filter, Services s, bool stackBursts)`;
    - `OpenFile` artık `event Action<MonthPhoto>? ViewerRequested`'i tetikler;
    - yeni `[RelayCommand] OpenDefault(MonthPhoto?)` bugünkü `Shell.OpenFile`;
    - `AllPhotos` (gizli seri kareleri dahil bütün karolar).
  - `FotoDuzenleyici.ViewModels/TimelineViewModel.cs`:
    - `[ObservableProperty] bool stackBursts` (ayardan; değişince ayara yazılır ve `RebuildGallery`);
    - `[ObservableProperty] ViewerViewModel? viewer`;
    - `[ObservableProperty] MarkSession? galleryMarks`;
    - `bool IsGalleryReview`;
    - `Patch(MonthViewModel)` → `Patch(IReadOnlyList<(MediaFile File, bool Moved)> discarded, MonthViewModel? month)`; katalogsuz dal yalnız `month` ile çalışır;
    - `ILeaveGuard`: galeri işaretleri ve atma da sorulur;
    - `RequestStop` galeri oturumunu da durdurur.
- Test: `FotoDuzenleyici.Tests/GalleryViewerTests.cs`; `GalleryTests` çağrıları yeni `Build` imzasına uyarlanır (`stackBursts: false` ile bugünkü beklentiler aynı kalır).

**Interfaces:**
- Consumes:
  - `Bursts.Group` (Task 4);
  - `MonthPhoto.Burst` / `StackCount` (Task 7);
  - `MarkSession` (Task 6);
  - `ViewerViewModel` (Task 7).
- Produces:
  - Yığın kuralı: her ayda `MonthItems.Build` sonrası `Bursts.Group(photos.Select(p => p.File))` çalışır ve her karenin `Burst`'ü atanır.
    - `stackBursts` ise ay `Photos`'unda her seriden yalnız baş (`Burst[0]`) kalır, `StackCount = Burst.Count` olur.
    - Baş, seri karelerinin galeri sırasındaki ilk konumuna yerleşir.
    - `FileCount` değişmez.
  - Galeriden açılış (`ViewerRequested(p)`):
    - `GalleryMarks ??= new MarkSession(_s, Result.Root, logDir, () => Gallery.AllPhotos)`.
    - `Viewer = new ViewerViewModel(..., items: Gallery.Months.SelectMany(m => m.Photos), start: p, marks: GalleryMarks, root: Result.Root)`.
  - `Viewer.CloseRequested`:
    - `Viewer = null`;
    - `GalleryMarks.HasMarked` ise `GalleryMarks.OpenReviewCommand` çalışır.
  - Gözden geçir'de "Vazgeç" (`CancelReview`) görüntüleyiciyi son kareyle yeniden açar; `DropMarks` kapatır.
  - `DiscardFinished` → `Patch(GalleryMarks.Discarded yeni olanlar, null)` → katalog düşer, galeri yeniden kurulur.

- [ ] **Step 1: Testleri yaz**
  - **Yığın kurma:**
    - `Build_Stacked_OneTilePerBurst_CountUnchanged`: 12 karelik seri + 3 tek kare → stacked: ay `Photos.Count == 4`, başta `StackCount == 12`, `Files == 15`; unstacked: `Photos.Count == 15`, seri karelerinde `InBurst`.
    - `Build_BurstAcrossMonthEnd_SplitPerMonth`: 31 Ağu 23:59:59 + 1 Eyl 00:00:00/:01/:02 → Eylül'de 3 karelik seri, Ağustos'ta seri yok; istisna yok.
  - **Ayar:**
    - `StackBursts_TogglePersistsAndRebuilds`: `Settings.Stored.GalleryStackBursts == false`, Gallery yeni örnek.
  - **Görüntüleyici:**
    - `OpenFile_OpensViewerOverWholeArchive`: iki ay → `Viewer.Items.Count` iki ayın toplamı; Position doğru.
    - `CloseWithMarks_OpensGalleryReview`: işaretle + kapat → `Viewer == null`, `IsGalleryReview == true`.
    - `CancelReview_ReopensViewer`.
  - **Atma:**
    - `GalleryDiscard_RemovedFromCatalogAndCounts`: Discard → `Catalog` dosyayı içermez, tablo ve galeri sayısı 1 düştü; `_Ayiklananlar` kökü `Result.Root`.
    - `GalleryDiscard_StackHeadRemoved_NextFrameHeads`: 4 karelik serinin başı atılır → yığın 3 kare, baş eski 2. kare.
  - **Çıkış:**
    - `Leave_WithGalleryMarks_Asks`: `FakeDialogs.Asked` soruyu içerir.

- [ ] **Step 2: Kırmızı.** `--filter "FullyQualifiedName~GalleryViewerTests|FullyQualifiedName~GalleryTests"`
- [ ] **Step 3: Uygula.**
- [ ] **Step 4: Yeşil + tam takım.**
- [ ] **Step 5: Commit** — `"Galeride seriler; galeriden görüntüleyici ve Gözden geçir"`

### Task 9: Geri Al döndürme günlüğünü tanır

**Files:**
- Modify: `FotoDuzenleyici.ViewModels/ShellViewModel.cs` (`Undo`)
- Test: `FotoDuzenleyici.Tests/RotationUndoShellTests.cs`

**Interfaces:**
- Consumes: `RotationJournal.IsRotationJournal`, `Read`, `Undo` (Task 2).
- Davranış:
  - Seçilen günlük döndürme günlüğüyse:
    - Confirm("Geri Al", "Bu günlükteki {n} döndürme geri alınsın mı?").
    - Evet → `RotationJournal.Undo`.
    - Ardından `Info("Geri Al", "{Undone} fotoğrafın yönü geri alındı")`. Atlanan varsa metne "\nAtlananlar: " + ilk 5 satır `"; "` ile eklenir.
    - Sonra `Catalogs.Invalidate()`. `CurrentPage is TimelineViewModel t` ise `t.RecountCommand.Execute(null)`.
  - Düzenle akışına / Uygula sayfasına **geçilmez**.
  - Başlangıç klasörü: bugünkü (son arşivin `_Gunluk`'u); yoksa `LastTimelineFolder\_Gunluk`.

- [ ] **Step 1: Testleri yaz**
  - `Undo_RotationJournal_RestoresAndInforms`: gerçek dosya 1→6, `FakeFiles.Journal` = günlük → dosya 1; `Dialogs.Infos` "1 fotoğrafın yönü geri alındı"; `CurrentPage` Organize değil.
  - `Undo_RotationJournal_SkippedListed`: değişmiş dosya → Infos "Atlananlar:" içerir.
  - `Undo_ExecutorJournal_Unchanged`: bugünkü Düzenle günlüğü yine `OrganizeFlowViewModel`'e gider (mevcut davranış).
- [ ] **Step 2: Kırmızı.** `--filter FullyQualifiedName~RotationUndoShellTests`
- [ ] **Step 3: Uygula.**
- [ ] **Step 4: Yeşil + tam takım.**
- [ ] **Step 5: Commit** — `"Geri Al: döndürme günlükleri"`

### Task 10: Yedekle döndürülen dosyaları yeniden kopyalar

**Files:**
- Modify: `FotoDuzenleyici.Core/ArchiveBackup.cs`. Değişen yerler:
  - önizleme ve iş listesi (~satır 205–225, `Unchanged` kararı);
  - Onar (~satır 307).
- Test: `FotoDuzenleyici.Tests/BackupRotationTests.cs`

**Interfaces:**
- Consumes: `RotationJournal.FindJournals`, `Read` (Task 2).
- Davranış:
  - Yürüyüşte `_Gunluk` klasörlerindeki `Dondur-*.jsonl` dosyaları toplanır. `Walk` bunları atlıyorsa ayrı bir `Directory.EnumerateFiles(arc, "Dondur-*.jsonl", AllDirectories)` taraması yapılır.
  - Satırlardan `rotated[fullPath] = en son Time (UTC)` çıkarılır.
  - Manifestte bulunan ve `Size`/`Modified` tutan bir dosya, `rotated` zamanı `e.BackedUp`'tan sonra ise **değişmiş** sayılır ve iş listesine girer.
  - Onar'da hash tutmazsa ve dosya `rotated`'da ise metin şu olur: "{rel}: arşivde döndürüldü; yeniden yedeklemek için Yedekle'yi çalıştır".

- [ ] **Step 1: Testleri yaz**
  - `Backup_RotatedAfterBackup_Recopied`:
    1. Yedekle.
    2. `OrientationWriter.Write` + `RotationJournal.Append` (zaman = şimdi).
    3. Önizlemede `Work` o dosyayı içerir.
    4. İkinci yedekte yedekteki kopyanın yönü 6.
  - `Backup_RotatedBeforeBackup_NotRecopied`: günlük zamanı `BackedUp`'tan önce → Unchanged.
  - `Repair_RotatedFile_Message`: metin "arşivde döndürüldü" içerir.
- [ ] **Step 2: Kırmızı.** `--filter FullyQualifiedName~BackupRotationTests`
- [ ] **Step 3: Uygula.**
- [ ] **Step 4: Yeşil + `ArchiveBackupTests` + tam takım.**
- [ ] **Step 5: Commit** — `"Yedekle: döndürülen dosyalar yeniden kopyalanır"`

### Task 11: Arayüz — görüntüleyici, Gözden geçir, galeri rozetleri

**Files:**
- Create:
  - `FotoDuzenleyici.App/Shell/ViewerView.xaml(.cs)`;
  - `FotoDuzenleyici.App/Shell/DiscardReviewView.xaml(.cs)`: `MonthView.xaml`'daki "Gözden geçir" bloğu buraya taşınır, `DataContext` = `MarkSession`. Satırlar birden çok aya yayılıyorsa (galeriden) karolar ay başlıklarıyla gruplanır (`CollectionViewSource`, grup anahtarı `Photo.Taken` yıl-ay, "Ağustos 2026").
- Modify:
  - `FotoDuzenleyici.App/Shell/MonthView.xaml(.cs)`:
    - Ayıkla `DockPanel`'i ve sürükleme kodu `ViewerView`'a taşınır, ay görünümünde `<local:ViewerView DataContext="{Binding Viewer}">`.
    - Gözden geçir → `<local:DiscardReviewView DataContext="{Binding Marks}">`.
  - `FotoDuzenleyici.App/Shell/TimelinePage.xaml`:
    - galeri üstünde `ViewerView` (`Viewer` doluysa);
    - `DiscardReviewView` (`IsGalleryReview`);
    - **Serileri topla** `ToggleButton` (`StackBursts`), Galeri | Tablo yanında, yalnız Galeri'de.
  - `FotoDuzenleyici.App/Shell/GalleryView.xaml(.cs)`:
    - karoda ×N rozeti (`IsStack`) ve yığın gölgesi;
    - yığınsızken seri işareti (`InBurst && !IsStack`): sol üstte 8×8 sarı kare;
    - çift tık / Enter → `OpenFileCommand` (artık görüntüleyici);
    - ⋯ menüsünde "Varsayılan uygulamayla aç" → `OpenDefaultCommand`;
    - görüntüleyici kapanınca son `Current` seçili ve görünür (`ScrollToPhoto`).
  - `FotoDuzenleyici.Core/ThumbnailLoader.cs`: `public void Forget(MediaFile f)`. `ThumbTracker`'a `Refresh(IThumbTarget)`: `Forget` + `Thumb = null` + yeniden iste.
  - `ViewerView` tarafı: `FileRotated` → `LargeImage.Forget(path)` (yeni üye: o yolun bütün genişliklerini düşer) + `ThumbTracker.Refresh` + resmi yeniden göster.
- Test: elle deneme (WPF). Gerekirse `ThumbnailLoaderTests.Forget_RemovesFromCache` (birim).

**ViewerView içeriği** (spec'teki taslağa uygun):

- **Üst çubuk:**
  - ← Galeri / ← Ay;
  - başlık: `Current.TakenText · Name · Position`;
  - ⟲ ⟳ ⇋ (`CanRotate`, ipucu `RotateReason`);
  - ⛶, ⓘ (`IsInfoOpen` vurgulu), ⋯ (Varsayılan uygulamayla aç, Gezgin'de göster).
- **Orta (Stage):**
  - `Image` + `ScaleTransform`/`TranslateTransform`;
  - tekerlek imleç noktasında yakınlaştırır (`CompareWindow.ZoomAt` mantığı);
  - yakınken sol tuş sürüklemesi kaydırır; değilse bugünkü sola/sağa atma sürüklemesi;
  - çift tık / 0 → sığdır;
  - %100'ü geçince tam genişlikte yeniden çözülür;
  - işaretliyse resim `Opacity 0.55` ve kırmızı "Atılacak · geri almak için Delete" etiketi;
  - ‹ › kenar okları.
- **Video:**
  - `MediaElement` (`LoadedBehavior=Manual`), kendiliğinden oynamaz;
  - altta ❚❚/▶, geçen süre, `Slider` sarma, toplam süre, ses `ToggleButton` + `Slider`;
  - `MediaFailed` → `VideoFailed = true`, metin ve "Varsayılan uygulamayla aç" düğmesi;
  - öğe değişince / kapanınca `Stop()` + `Source = null`.
- **Sağ panel** (`IsInfoOpen`), 250 px:
  - `InfoRows` (etiket küçük gri, metin);
  - Konum satırında "Haritada aç ↗";
  - Klasör satırı tıklanınca `RevealFile`;
  - RAW eşi kutusu + "RAW'ı tut".
- **Alt seri şeridi:** `HasBurst` iken `Current.Burst` küçük resimleri, seçili vurgulu, işaretli kırmızı ✕, sağda "`BurstPosition` · ↑ ↓ seri içinde".
- **Tuşlar** (spec tablosu):
  - ← → Home End ↑ ↓;
  - Space (video oynat/duraklat, değilse `ToggleRaw`);
  - Delete; R / Shift+R / M; I; F11; 0; Esc.
- **F11 / tam ekran:** pencere `WindowState=Maximized` + `WindowStyle=None`; üst çubuk ve panel gizlenir; Esc önce tam ekrandan çıkar.
- Sıradaki öğe `Next1` ile önceden çözülür.

- [ ] **Step 1:** `ThumbnailLoaderTests.Forget_RemovesFromCache` yaz, kırmızı gör, `Forget` uygula, yeşil.
- [ ] **Step 2:** `DiscardReviewView` çıkar; ay görünümünde Gözden geçir eskisi gibi çalışır (derle).
- [ ] **Step 3:** `ViewerView` yaz; ay görünümü ve zaman çizelgesi sayfasına bağla; galeri rozetleri ve Serileri topla.
- [ ] **Step 4:** Derle ve tam takım.
  - `dotnet build D:\FotoDuzenleyici -c Debug` → 0 hata.
  - Tam takım → PASS.
- [ ] **Step 5: Elle deneme.** Geçici örnek klasörde yapılır: `TestMedia` ile üretilmiş ya da `D:\FotoDuzenleyici` dışında kopyalanmış birkaç JPG, 1 RAW eşi, 1 MP4, 4 karelik seri; gerçek arşiv değil. Denetlenecekler:
  - galeride ×4 rozeti, Serileri topla aç/kapa;
  - çift tık görüntüleyici açar, ← → / ↑ ↓;
  - I paneli kapatır ve yeniden açılışta kapalı gelir;
  - R döndürür, küçük resim döner, `_Gunluk\Dondur-*.jsonl` oluşur;
  - Delete işaretler; Esc → Gözden geçir → at → galeriden düşer;
  - video oynar; ay görünümünde Ayıkla ▶ görüntüleyiciyi açar ve sürükleme çalışır.
  - Ekran görüntüleri alınır ve kullanıcıya gönderilir.
- [ ] **Step 6: Commit** — `"Arayüz: görüntüleyici, ortak Gözden geçir, galeri serileri"`

### Task 12: Belgeler

**Files:**
- Modify: `README.md`, `README.en.md`, `CHANGELOG.md` (`[Yayınlanmamış]`), `YOL_HARITASI.md`

**README / README.en:**

- **Görüntüleyici paragrafı.** "Galeri" paragrafının ardına eklenir; şunları anlatır:
  - çift tık ile açılır;
  - ← → ve ↑ ↓ gezinme;
  - I ile bilgi paneli;
  - Haritada aç tarayıcıyı açar;
  - Space ile RAW;
  - R / Shift+R / M ile döndürme ve aynalama;
  - Delete → Gözden geçir;
  - Serileri topla;
  - video oynatma; oynamazsa varsayılan uygulama.
- **Güvenlik bölümü.** İlk madde şu olur:
  - "Düzenle, Temizle ve Ayıkla dosyaların içeriğini **hiç değiştirmez**: EXIF/GPS/video metadatası olduğu gibi kalır."

  Yeni madde (README.en'de karşılığı):
  - "Görüntüleyicide döndürme / aynalama yalnız JPEG'in yön etiketini (2 bayt) değiştirir; çekim tarihi, GPS ve öbür bilgiler, dosya tarihleri korunur. Döndürülen fotoğraf, döndürülmemiş kopyasıyla artık birebir aynı sayılmaz. Her döndürme `_Gunluk`'a yazılır, Geri Al ile geri alınır."

**CHANGELOG:**

- Eklendi: görüntüleyici, bilgi paneli, video oynatma, seriler, kayıpsız döndürme.
- Değişti:
  - galeride çift tık artık görüntüleyiciyi açar;
  - Ayıkla görüntüleyiciyi kullanır;
  - Yedekle döndürülen dosyaları yeniden kopyalar.

**YOL_HARITASI:** "Fotoğraflar yerine" 2. parça ✅ (sürüm yok).

- [ ] **Step 1:** Düzenle.
- [ ] **Step 2:** Tam takım yeşil.
- [ ] **Step 3: Commit** — `"Belgeler: görüntüleyici"`
