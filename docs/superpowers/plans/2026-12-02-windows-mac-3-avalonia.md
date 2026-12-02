# Windows + macOS, Aşama 3: Avalonia arayüzü — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Bütün ekranlar Avalonia'da, aynı ViewModels ile, Windows'ta ve Mac'te çalışır. Bu, WPF uygulamasıyla özellik eşitliğidir.

**Architecture:**
- Yeni `FotoDuzenleyici.Desktop` projesi (`net10.0`) WPF projesinin yanında durur. WPF'teki her görünümün Avalonia karşılığını (`.axaml`) aynı düzen ve metinlerle içerir. ViewModels ve Core değişmez.
- ViewModels'in eşzamanlı (sync) arayüzleri (`IFolderPicker`, `IDialogs`, `ICompare`) korunur. Avalonia'nın async diyalogları iç içe bir olay döngüsüyle (`DispatcherFrame`) beklenir. Bu yöntem macOS'ta ve başsız (headless) testte denenip doğrulandı.
- Video LibVLC ile oynatılır. Kareler LibVLC geri çağrılarıyla bir `WriteableBitmap`'e çizilir; yerli pencere gömülmez, bu yüzden düğmeler videonun üstünde de görünür.

**Tech Stack:**
- .NET 10
- Avalonia 12.1.6 (Desktop, Themes.Fluent, Skia)
- LibVLCSharp 3.10.2 + VideoLAN.LibVLC.Windows 3.0.24 (win-x64) + VideoLAN.LibVLC.Mac 3.1.3.2 (osx-arm64; paket arm64 kitaplıklarını içeriyor)
- Testler: xunit.v3 3.2.2, xunit.runner.visualstudio 3.1.5, Microsoft.NET.Test.Sdk 17.8.0, Avalonia.Headless.XUnit 12.1.6 + Avalonia.Skia

**Spec:** `docs/superpowers/specs/2026-12-01-windows-mac-design.md` (Aşama 3)

## Global Constraints

- **Commit:** Claude ortak yazar satırı yok. Mesaj Türkçe, `Alan: özet` biçiminde.
- **Paket sürümleri:**
  - Avalonia **12.1.6**. 12.2.x 2026-12-01'de çıktı; çok yeni olduğu için kullanılmaz.
  - LibVLCSharp **3.10.2**. `LibVLCSharp.Avalonia` kullanılmaz: Avalonia 11'e karşı derlenmiş ve yerli pencere gömüyor.
- **WPF uygulaması:** dokunulmaz, derlenmeye devam eder. Windows kullanıcısı Aşama 4'e kadar WPF sürümünü kullanır.
- **ViewModels ve Core:** değişmez. Değişiklik zorunluysa en küçüğü yapılır ve `FotoDuzenleyici.Tests`'te testi yazılır.
- **Ekranlar:** WPF'teki düzen, metin ve davranışla aktarılır; yeniden tasarım yok. Türkçe metinler WPF XAML'den aynen kopyalanır.
- **Bağlamalar:** derlenmiş bağlamalar (`AvaloniaUseCompiledBindingsByDefault=true`), her görünümde `x:DataType`.
- **Klavye:**
  - Windows'taki Ctrl, Mac'te ⌘.
  - Delete, Mac'te ⌫ ile de çalışır.
  - F11 tam ekran; Mac'te ⌃⌘F de çalışır.
- **Klasik görünüm** (eski `MainWindow`) aktarılmaz. Ayarlar menüsünde bu madde Desktop'ta yoktur; spec Aşama 4'te kaldırılıyor.
- **Tema:** Sistem / Açık / Koyu (Fluent). Mica yok; standart pencere çerçevesi kullanılır.
- Uygulama internete bağlanmaz. Mobil hiçbir belgeye yazılmaz.

## Review Focus

1. **Diyalog açıkken ikinci tıklama.** Eşzamanlı bekleme iç içe döngüyle yapılıyor; o sırada ana penceredeki düğme yeniden tetiklenmemeli. Diyalog modal olmalı. → Task 1: `Confirm_WhileOpen_OwnerBlocked`.
2. **Çok büyük galeri** (10.000+ fotoğraf): yalnız görünen satırlar oluşturulmalı, kaydırma ve bellek WPF'ten kötü olmamalı. → Task 6: `Gallery_10000Photos_RealizesFewRows`.
3. **Uygulama sürerken pencereyi kapatmak** (Mac'te ⌘Q, Windows'ta X): WPF'teki gibi sorulmalı, o anki dosya bitince kapanmalı. → Task 2: `Close_WhileApplyRunning_AsksThenWaits`.
4. **Türkçe sayı ve tarih biçimi** (`12.458`, `214,6 GB`): bağlamalar bilgisayarın diliyle biçimlenmeli. → Task 1: `Converters_TurkishCulture`.
5. **Açılamayan video ya da LibVLC kitaplığı yok:** görüntüleyici çökmemeli; "Varsayılan uygulamayla aç" görünmeli. → Task 9: `Video_Unplayable_ShowsOpenDefault`.

---

### Task 1: Proje, kabuk, Ana ekran, hizmetler

**Files:**
- Create:
  - `FotoDuzenleyici.Desktop/FotoDuzenleyici.Desktop.csproj` (WinExe, `net10.0`, `AssemblyName` `FotoDuzenleyici.Desktop`, `app.ico` AvaloniaResource olarak bağlanır)
  - `Program.cs`, `App.axaml(.cs)`, `Styles.axaml` (WPF `ShellResources.xaml` stilleri: H1, H2, Muted, Small, Mono, TileValue, Panel, Row, Warn, Safe, Bad, NavItem; Avalonia'da stil sınıfı olarak)
  - `Icons.axaml`: kullanılan Fluent simgelerinin `StreamGeometry` yolları, WPF'teki adlarla (`Home24`, `ArrowUndo24`, …). Kaynak Fluent UI System Icons (MIT); lisans notu dosyada.
  - `Shell/ShellWindow.axaml(.cs)`, `Shell/HomePage.axaml(.cs)`, `Shell/Converters.cs`, `Shell/AvaloniaServices.cs`, `Shell/MessageDialog.axaml(.cs)`, `Shell/UiWait.cs`, `Shell/PlatformShell.cs`, `Shell/KeyMap.cs`
- Create (testler):
  - `FotoDuzenleyici.Desktop.Tests/FotoDuzenleyici.Desktop.Tests.csproj` (Exe, xunit.v3)
  - `TestApp.cs`: `[assembly: AvaloniaTestApplication]`, `UseSkia().UseHeadless(UseHeadlessDrawing=false)`
  - `ShellTests.cs`, `ConvertersTests.cs`, `KeyMapTests.cs`, `PlatformShellTests.cs`
  - Linkle paylaşılan dosyalar: `..\FotoDuzenleyici.Tests\UiFakes.cs`, `TestMedia.cs`, `TestPaths.cs`. İki test projesi aynı sahteleri kullanır; xunit 2 ↔ 3 çakışmasın diye proje başvurusu yapılmaz.
- Modify: `FotoDuzenleyici.ViewModels.csproj` ve `FotoDuzenleyici.Core.csproj` (`<InternalsVisibleTo Include="FotoDuzenleyici.Desktop.Tests" />`; testler `OnApplyProgressForTest` gibi iç kancaları kullanır), `FotoDuzenleyici.sln` (iki proje), `.github/workflows/build.yml` (değişiklik gerekmez: `dotnet test FotoDuzenleyici.sln` yeni testleri iki sistemde koşar; yalnız doğrulanır)

**Interfaces — Produces:**
- `ShellWindow(ShellViewModel vm)`. `Program` `new ShellViewModel(AvaloniaServices.Create(), StartArgs.Folder(args, Directory.Exists))` verir.
- Sayfa eşlemeleri `App.axaml`'da: `DataTemplate DataType=vm:HomeViewModel → HomePage`. Sonraki görevler kendi sayfalarını buraya ekler.
- Kabuk düzeni:
  - Üst satırda sağda "Ana ekran", "Geri Al…", Ayarlar menüsü (tema maddeleri, "Sürüm x.y.z").
  - `ErrorMessage` şeridi, "Kapat" düğmesiyle (`DismissErrorCommand`).
  - Altında `CurrentPage`.
- `static T UiWait.Run<T>(Task<T> task)`: UI iş parçacığında `DispatcherFrame` ile bekler.
- `AvaloniaServices : IFolderPicker, IFilePicker, IDialogs, IShell` ve `static Services Create()`:
  - Klasör, günlük (`*.jsonl`) ve CSV seçimi: `StorageProvider` + `UiWait.Run`. Diyalog sahibi etkin pencere.
  - `Confirm` / `Info` / `Ask`: `MessageDialog` (Evet/Hayır, Tamam, Evet/Hayır/İptal), `ShowDialog` + `UiWait.Run`.
  - `Schedule`: `DispatcherTimer`. `FreeSpace` → `Volumes.FreeSpace(path) ?? long.MaxValue`.
  - `OpenClassic` → `Info("Klasik görünüm", "Klasik görünüm yalnız Windows'taki eski pencerede var.")`.
- `PlatformShell`: saf işlevler, Windows ve Mac için.
  - `static (string File, string[] Args) Reveal(string path, bool mac)`: Windows `("explorer.exe", ["/select,\"{path}\""])`; Mac `("open", ["-R", path])`.
  - `OpenFolder(path, mac)`: Windows `("explorer.exe", ["\"{path}\""])`; Mac `("open", [path])`.
  - `OpenFile` / `OpenUrl`: Windows'ta `UseShellExecute`; Mac'te `("open", [x])`.
- `KeyMap` (saf, `bool mac` parametreli):
  - `IsDelete(Key, KeyModifiers, mac)`: Delete; Mac'te Back de.
  - `IsFullscreen(Key, KeyModifiers, mac)`: F11; Mac'te Ctrl+Meta+F de.
  - `CommandModifier(mac)`: Windows'ta Control, Mac'te Meta.
- Dönüştürücüler (`Converters.cs`), WPF `Converters.cs`'teki her sınıfın karşılığı, aynı adlarla:
  - `Visibility` döndürenler `bool` döndürür (`IsVisible` için): `EqualsVisibility` → `EqualsConverter`, `HasValueVisibility` → `HasValueConverter`.
  - Avalonia'da hazır olanlar kullanılır (`BoolConverters.Not`, `ObjectConverters.IsNotNull`).
- Biçim: `App` başlangıcında `CultureInfo.CurrentCulture` aynen kalır. Avalonia bağlamaları onu kullanır; test doğrular.
- Beklenmeyen hata: `Dispatcher.UIThread.UnhandledException` → `MessageDialog` ile WPF'teki metin, `Handled = true`.
- `RunningMarker.Hold()` `Program.Main`'de çağrılır.

- [ ] **Step 1: Testler (`[AvaloniaFact]`).**
  - `Shell_StartsOnHome`: `ShellWindow(new ShellViewModel(fakes.Services, null))` gösterilir → içerikte `HomePage` var.
  - `Home_OrganizeCard_OpensFlow`: "Başla →" (Düzenle kartı) tıklanır → `vm.CurrentPage is OrganizeFlowViewModel`.
  - `ErrorBanner_ShowsAndDismisses`: `ErrorMessage = "x"` → şerit görünür; Kapat → `ErrorMessage == null`.
  - `Theme_Koyu_SetsDarkVariant`: `vm.Theme = "Koyu"` → `Application.Current.RequestedThemeVariant == ThemeVariant.Dark`. `"Sistem"` → `Default`.
  - `Settings_HasNoClassicItem`: Ayarlar menüsünde "Klasik görünüm" yok.
  - `UiWait_ReturnsTaskResult`: `Task.Delay(50)` sonrası 7 dönen görev → 7; bekleme sırasında bir `DispatcherTimer` en az bir kez çalışır.
  - `Confirm_WhileOpen_OwnerBlocked`: `Confirm` başka bir iş olarak çağrılır; diyalog açıkken ana pencerede düğmeye tıklanır → komut çalışmaz; diyalog "Hayır" ile kapanır → `false`.
  - `Converters_TurkishCulture`: `CultureInfo.CurrentCulture = tr-TR`. `BytesConverter(230_000_000_000L)` == WPF testindeki biçim (`"214,2 GB"`; değer WPF `BytesConverter`'ının çıktısıyla aynı olmalı). Bir `TextBlock` `{Binding N, StringFormat={}{0:N0}}` ile `12458` → `"12.458"`.
  - `KeyMap_*`:
    - Mac'te Back = delete, Windows'ta değil.
    - Mac'te Ctrl+Meta+F = fullscreen.
    - F11 iki sistemde fullscreen.
  - `PlatformShell_Reveal_Mac` / `_Windows`: yukarıdaki argümanlar.
- [ ] **Step 2: Kırmızı.** Run: `dotnet test FotoDuzenleyici.Desktop.Tests -c Release`. Expected: derleme hatası (proje / türler yok).
- [ ] **Step 3: Uygulama.**
- [ ] **Step 4: Yeşil + elle deneme.**
  - Run: `dotnet test FotoDuzenleyici.sln -c Release`. Expected: hepsi geçer.
  - Run: `dotnet run --project FotoDuzenleyici.Desktop -c Release`. Expected: Mac'te pencere Ana ekranla açılır, tema değişir, ⌘Q kapatır.
- [ ] **Step 5: Commit:** `Avalonia: proje, kabuk ve Ana ekran`

### Task 2: Düzenle / Temizle akışı ve Geri Al

**Files:**
- Create (`FotoDuzenleyici.Desktop/Shell/`):
  - `OrganizeFlowView`, `FoldersPage`, `OptionsDialog`, `ReviewPage` (yalnız adım çerçevesi ve sekmeler; bölümler Task 3–4), `ErrorsSection`, `ConfirmPage`, `ApplyPage` (`.axaml` + `.axaml.cs`)
  - `AvaloniaImages.cs`, `ThumbTracker.cs`, `LargeImage.cs`
- Test: `FotoDuzenleyici.Desktop.Tests/OrganizeFlowViewTests.cs`, `ImagesTests.cs`

**Interfaces:**
- Consumes: Task 1 kabuğu, stilleri, dönüştürücüleri ve `AvaloniaServices`.
- Produces:
  - `static Bitmap? AvaloniaImages.ToBitmap(DecodedImage?)`: `WriteableBitmap`, `PixelFormat.Bgra8888`, `AlphaFormat.Unpremul`, 96 DPI. Aynı nesne bir kez çevrilir (`ConditionalWeakTable`).
  - `DecodedImageConverter` (anahtar `Img`).
  - `ThumbTracker.Attach(Control card)`:
    - WPF mantığı: `AttachedToVisualTree` / `DetachedFromVisualTree` / `DataContextChanged`.
    - `Refresh(IThumbTarget)`, `Clear()`, `Pause(bool)`.
    - Video küçük resmi Task 9'a kadar `null`.
  - `LargeImage.Get(MediaFile, int width) → Task<Bitmap?>`, `Forget(path)`, `Clear()`.
  - `App.axaml` eşlemesi: `OrganizeFlowViewModel → OrganizeFlowView`. Akışın adım görünümleri `OrganizeFlowView` içinde `Step`'e göre seçilir (WPF'teki gibi).

- [ ] **Step 1: Testler.**
  - `ToBitmap_PixelsMatch`: 2×1 BGRA `[1,2,3,255, 4,5,6,128]` → `WriteableBitmap.Lock()` ile okunan baytlar aynı.
  - `ToBitmap_SameObject_Cached`.
  - `Folders_AddSource_UsesPicker`: sahte seçici `tmp/k` döner → "Kaynak ekle" → `Folders.Sources` tek satır.
  - `Folders_ScanDisabled_WithoutSource`.
  - `Confirm_ShowsSpaceAndUnfinished`: yarım günlüklü arşivde Onayla ekranında "Yarım kalan işlem" satırı ve Devam / Vazgeç görünür.
  - `Apply_RunsAndShowsDone`: küçük gerçek plan (iki PDF), Uygula → Bitti ekranında "2" tamam sayısı.
  - `Close_WhileApplyRunning_AsksThenWaits`: `OnApplyProgressForTest` ile ilk dosyada bekletilen uygulama sürerken pencere `Close()` → sahte `Dialogs.Ask` bir kez sorulur ve "Evet" döner → pencere iş bitene kadar açık kalır, sonra kapanır.
  - `Undo_FromShell_RunsInApplyPage`: sahte `Files.Journal` bir günlük → "Geri Al…" → `CurrentPage is OrganizeFlowViewModel` ve sonuçta geri alınan sayı.
  - `Clean_FlowKind_ShowsCleanTitles`: Temizle kartı → başlıklar WPF'teki Temizle metinleri ("Ayıklananları aç" vb.).
- [ ] **Step 2: Kırmızı.** Run: `dotnet test FotoDuzenleyici.Desktop.Tests -c Release --filter "FullyQualifiedName~OrganizeFlowViewTests|FullyQualifiedName~ImagesTests"`
- [ ] **Step 3: Uygulama.**
- [ ] **Step 4: Yeşil.** Run: `dotnet test FotoDuzenleyici.sln -c Release`. Elle: Mac'te küçük bir klasörde Düzenle → Uygula → Geri Al.
- [ ] **Step 5: Commit:** `Avalonia: Düzenle, Temizle ve Geri Al akışı`

### Task 3: İnceleme bölümleri (Yinelenenler, Kusurlu)

**Files:**
- Create: `Shell/DuplicatesSection`, `Shell/FlawedSection`, `Shell/FrameCard` (`.axaml` + `.cs`)
- Test: `ReviewSectionsTests.cs`

**Interfaces:**
- Consumes: Task 2'nin `ReviewPage`, `ThumbTracker`, `Img`.
- Produces: `FrameCard` (Kusurlu ve Benzerler'in ortak kartı; tıklama ve sağ tık davranışı WPF `FrameCard.xaml.cs` ile aynı).

- [ ] **Step 1: Testler.**
  - `Duplicates_RowClick_SelectsKeeper`: satıra tıklanınca VM'de korunan konum değişir (WPF `Row_MouseDown` davranışı).
  - `Flawed_CardClick_TogglesDecision`.
  - `FrameCard_ThumbLoaded_ShowsImage`: `TestMedia.Jpeg` dosyası → kart görsel ağaca girince `Thumb` dolar (yükleyici beklenir).
- [ ] **Step 2–4:** Kırmızı (`--filter FullyQualifiedName~ReviewSectionsTests`) → uygulama → `dotnet test FotoDuzenleyici.sln -c Release` yeşil.
- [ ] **Step 5: Commit:** `Avalonia: Yinelenenler ve Kusurlu bölümleri`

### Task 4: Benzerler ve karşılaştırma penceresi

**Files:**
- Create: `Shell/SimilarSection` (`.axaml` + `.cs`), `CompareWindow` (`.axaml` + `.cs`), `Shell/AvaloniaCompare.cs`
- Test: `CompareTests.cs`

**Interfaces:**
- Produces: `AvaloniaCompare : ICompare`. `Open(...)`, `CompareWindow`'u ana pencerenin üstünde modal açar (`ShowDialog` + `UiWait.Run`) ve `(Current, FinishedAll)` döner. `AvaloniaServices.Create()` `Compare:` olarak verir.
- `CompareWindow` klavyesi (WPF `CompareWindow.xaml.cs:195-235` ile aynı):
  - 1–9: kareyi seç.
  - Space, Enter (son grupta `FinishedAll = true`).
  - ← →, Z, 0 (yakınlaştırmayı sıfırla), Escape.

- [ ] **Step 1: Testler.**
  - `Compare_Keys_NavigateAndFinish`: üç grup; → → Enter → `FinishedAll == true`, `Current` son grup.
  - `Compare_Digit_PicksFrame`: `2` → ikinci kare korunan olur, `changed` bir kez çağrılır.
  - `Similar_Enter_OpensCompare`: seçili grupta Enter → sahte `ICompare.Open` çağrılır.
- [ ] **Step 2–4:** Kırmızı → uygulama → yeşil (`dotnet test FotoDuzenleyici.sln -c Release`). Elle: Mac'te Benzerler'de karşılaştırma penceresi.
- [ ] **Step 5: Commit:** `Avalonia: Benzerler ve karşılaştırma penceresi`

### Task 5: Yedekle

**Files:**
- Create: `Shell/BackupPage` (`.axaml` + `.cs`)
- Test: `BackupPageTests.cs`

**Interfaces:**
- `App.axaml` eşlemesi: `BackupFlowViewModel → BackupPage`.

- [ ] **Step 1: Testler.**
  - `Backup_PreviewShowsNeededAndFree`: arşiv ve yedek seçilince (sahte seçici) `NeededText` / `FreeText` ekranda.
  - `Backup_RunThenVerify_ShowsFinished`: iki dosyalık arşiv → Başlat → bitti başlığı `FinishedTitle`; Doğrula → sorun yok metni.
- [ ] **Step 2–4:** Kırmızı → uygulama → yeşil.
- [ ] **Step 5: Commit:** `Avalonia: Yedekle`

### Task 6: Zaman çizelgesi, sürekli galeri, zaman çubuğu

**Files:**
- Create: `Shell/TimelinePage`, `Shell/GalleryView`, `Shell/DiscardReviewView` (`.axaml` + `.cs`), `Shell/TimeScrubber.cs`
- Test: `TimelineTests.cs`, `TimeScrubberTests.cs`

**Interfaces:**
- `App.axaml` eşlemesi: `TimelineViewModel → TimelinePage`.
- Galeri:
  - `ListBox` + `VirtualizingStackPanel`. Satırlar `GalleryLayout.Build(vm.Months, columns, HeaderHeight, RowHeight)`'tan gelir; sütun sayısı genişlikten (WPF `GalleryView.Columns`).
  - Bağlam menüsü: "Görüntüleyicide aç" (Enter), varsayılan uygulama, ay.
  - Klavye: Home / End / PageUp / PageDown / Enter.
  - Yeniden kurulumda görünen ay korunur (WPF `CurrentAnchor`).
- `TimeScrubber : Control` (çizim `Render(DrawingContext)`):
  - Herkese açık API WPF ile aynı: `SetLayout(GalleryLayout?, double viewport, double offset)`, `SetOffset(double)`.
  - Olaylar: `Scrubbed(double)`, `DragStarted`, `DragEnded`.
  - `IsDragging`. Sürüklerken `ThumbTracker.Pause(true)`.

- [ ] **Step 1: Testler.**
  - `Gallery_10000Photos_RealizesFewRows`: 10.000 fotoğraflık `GalleryViewModel` (diske dokunmadan, sahte `MonthPhoto`) → `ListBox`'ın oluşturduğu kapsayıcı sayısı < 60.
  - `Gallery_Enter_OpensViewer`: seçili karoda Enter → `TimelineViewModel.Viewer != null`.
  - `Scrubber_Drag_RaisesScrubbedWithOffset`: 1000 px yükseklik, layout verilir; ortaya sürükle → `Scrubbed` değeri `OffsetOfRow`'a göre ortadaki ay; `DragStarted` / `DragEnded` birer kez.
  - `Timeline_GalleryTableToggle_Remembered`: Tablo'ya geçilince ayar kaydedilir (`Settings.Saves` artar).
  - `GalleryDiscard_Escape_CancelsReview`.
- [ ] **Step 2–4:** Kırmızı → uygulama → yeşil. Elle: Mac'te büyük bir arşivde kaydırma ve zaman çubuğu.
- [ ] **Step 5: Commit:** `Avalonia: zaman çizelgesi, galeri ve zaman çubuğu`

### Task 7: Ay görünümü ve Ayıkla

**Files:**
- Create: `Shell/MonthView` (`.axaml` + `.cs`)
- Test: `MonthViewTests.cs`

**Interfaces:**
- Klavye (WPF `MonthView.xaml.cs:184-206`):
  - Delete (Mac'te ⌫ de; `KeyMap.IsDelete`): işaretle.
  - Enter: Ayıkla.
  - Escape: geri / incelemeden çık.
  - ← →: seçim.

- [ ] **Step 1: Testler.**
  - `Month_Delete_MarksSelected_Mac`: `KeyMap` Mac kipinde Back tuşu → seçili fotoğraf işaretli.
  - `Month_Enter_StartsTriage`.
  - `Month_Escape_InReview_Cancels`.
- [ ] **Step 2–4:** Kırmızı → uygulama → yeşil.
- [ ] **Step 5: Commit:** `Avalonia: ay görünümü ve Ayıkla`

### Task 8: Görüntüleyici (fotoğraf)

**Files:**
- Create: `Shell/ViewerView` (`.axaml` + `.cs`)
- Test: `ViewerViewTests.cs`

**Interfaces:**
- WPF `ViewerView.xaml.cs` davranışı, video hariç:
  - Büyük resim `LargeImage` ile; netleştirme 250 ms sonra.
  - Tekerlekle yakınlaştırma, yakınken sürükleme, çift tık sığdır.
  - Bilgi paneli, seri şeridi, döndürme ipuçları (`RotateReason` dahil, yazılamayan disk iletisi).
- Klavye (WPF `HandleKey` ile aynı):
  - ← → Home End ↑ ↓ Space.
  - Delete / ⌫: `MarkAndNext`.
  - R, Shift+R, M, I, 0, Escape.
  - Tam ekran: `KeyMap.IsFullscreen`, `WindowState.FullScreen`.
- `FileRotated` olunca `ThumbTracker.Refresh` ve `LargeImage.Forget`.

- [ ] **Step 1: Testler.**
  - `Viewer_RightKey_NextPhoto`.
  - `Viewer_R_RotatesAndRefreshesThumb`: `TestMedia.Jpeg` → R → dosyanın yön etiketi 6, karo `Thumb` yeniden istenir.
  - `Viewer_Back_OnMac_MarksAndNext`.
  - `Viewer_CtrlMetaF_OnMac_Fullscreen`: pencere `WindowState.FullScreen`; Escape geri alır.
  - `Viewer_ReadOnlyDisk_RotateTooltipShowsMessage`: `Fakes.CanWrite = _ => false` → döndür düğmesinin ipucu `Services.ReadOnlyMessage` ile başlar.
- [ ] **Step 2–4:** Kırmızı → uygulama → yeşil.
- [ ] **Step 5: Commit:** `Avalonia: görüntüleyici`

### Task 9: Video (LibVLC)

**Files:**
- Create:
  - `Video/VlcRuntime.cs`: tek `LibVLC`; `Core.Initialize()` başarısızsa `null` ve neden.
  - `Video/VlcFrames.cs`: geri çağrılarla kare → `WriteableBitmap`.
  - `Video/VlcThumbnails.cs`
  - `Shell/VideoPlayer` (`.axaml` + `.cs`): oynat / duraklat, sarma çubuğu, süre, ses, sessiz.
- Create (test verisi):
  - `tools/test-video.swift`: AVAssetWriter ile 1 sn, 64×48, H.264, düz kırmızı kareler.
  - `FotoDuzenleyici.Desktop.Tests/Data/kisa.mp4`: bu betikle bir kez üretilip depoya konur.
- Modify: `Shell/ViewerView`, `Shell/ThumbTracker.cs` (video küçük resmi)
- Test: `VideoTests.cs`

**Interfaces:**
- `VlcFrames`:
  - `SetVideoFormatCallbacks` ile `RV32`. Genişlik `min(kaynak, 1920)`, oran korunur.
  - Kareler kilitli bir tampona yazılır; `Dispatcher.UIThread.Post` ile `WriteableBitmap`'e kopyalanır ve yeniden çizilir.
- `static DecodedImage? VlcThumbnails.Get(string path, int size)`:
  - Sessiz oynatılır, %10 konumundaki ya da ilk kare alınır.
  - En çok 5 sn beklenir; başarısızsa null. Aynı anda tek video.
- `ThumbTracker` yükleyicisi: `ThumbnailLoader.DefaultDecoder(VlcThumbnails.Get)`.
- LibVLC yoksa ya da dosya açılamazsa `ViewerViewModel.VideoFailed = true` ve WPF'teki "Varsayılan uygulamayla aç" görünür.
- Paketler:
  - `VideoLAN.LibVLC.Windows` yalnız Windows'ta derlenirken.
  - `VideoLAN.LibVLC.Mac` yalnız Mac'te derlenirken (`Condition` `$([MSBuild]::IsOSPlatform(...))`).
  - Aşama 4 yayını `RuntimeIdentifier`'a göre seçer.

- [ ] **Step 1: Testler.**
  - `VlcThumbnail_TestMp4_RedFrame`: `kisa.mp4` → `DecodedImage` boş değil, ortadaki piksel kırmızıya yakın (R > 200, G < 60).
  - `VideoPlayer_Plays_FirstFrameArrives`: oynat → 3 sn içinde `WriteableBitmap` güncellenir.
  - `Video_Unplayable_ShowsOpenDefault`: içi bozuk `.mp4` → `VideoFailed == true`, düğme görünür, istisna yok.
  - `Video_SpaceTogglesPlay`.
- [ ] **Step 2–4:** Kırmızı → uygulama → yeşil. İki CI işi bu testleri koşar: LibVLC kitaplıkları paketten gelir.
- [ ] **Step 5: Commit:** `Avalonia: LibVLC ile video oynatma ve küçük resim`

### Task 10: Belgeler ve eşitlik denetimi

**Files:**
- Modify:
  - `README.md`, `README.en.md` ("Kaynaktan derleme": Mac'te `dotnet run --project FotoDuzenleyici.Desktop`; Windows sürümü kurulumla WPF'te kalır, Aşama 4'te değişir)
  - `CHANGELOG.md` (`[Yayınlanmamış]` → Eklendi: "Yeni arayüz (Avalonia), Mac'te de çalışır; henüz kurulum yok")
  - `YOL_HARITASI.md`: "Avalonia arayüzü" ✅ (Aşama 3); "Koyu tema" ve "Fotoğraflar uygulaması yerine 1. parça" maddelerine "Avalonia'da" notu
- Create: `docs/superpowers/plans/2026-12-02-windows-mac-3-esitlik.md`. Kullanıcının iki sistemde elle deneyeceği eşitlik listesi: her ekran, her kısayol, video, tema, yazılamayan disk, Geri Al öbür makinede.

- [ ] **Step 1: Belgeler.**
- [ ] **Step 2: Son denetim.** Run: `dotnet test FotoDuzenleyici.sln -c Release`. Expected: hepsi geçer. CI'da Windows ve Mac işleri yeşil.
- [ ] **Step 3: Commit:** `Belgeler: Avalonia arayüzü, Aşama 3`

## Notlar

- **Aşama 3'ün çıkışı:** Kullanıcı eşitlik listesini Windows'ta ve Mac'te dener; eksik kalan madde bu dalda kapanır, sonra Aşama 4 başlar. Spec'teki "Windows'ta da Avalonia sürümü denenir" adımı budur.
- **Retina:** küçük resimler WPF'teki gibi 256 px çözülür. Mac'te 2× ekranda biraz yumuşak görünebilir; eşitlik dışında iyileştirme bu aşamada yok.
- **Ön doğrulama (2026-12-02, Mac):** Avalonia 12.1.6 ile `DispatcherFrame` / `PushFrame` gerçek pencerede ve başsız testte çalıştı. Başsız testte tıklama, kare yakalama; LibVLC geri çağrı API'si ve `StorageProvider` derlendi.
