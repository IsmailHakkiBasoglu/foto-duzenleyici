# Windows + macOS, Aşama 2: Taşınabilir arşiv — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Bir makinede yazılan günlükler (Düzenle, Temizle, Ayıkla, döndürme) ve yedek listesi öbür makinede doğru dosyaları gösterir. Windows'ta yapılan iş Mac'te geri alınabilir ya da kaldığı yerden sürer, Mac'te yapılan iş de Windows'ta. Yazılamayan disk, işlem başlamadan bildirilir.

**Architecture:** Günlükte yollar mutlak değil, **kök kimliği + göreli yol** (`0:2026-01/2026-01-Foto/a.jpg`) olarak yazılır. Kök listesi günlüğün ilk satırındadır. Kök `0` her zaman günlüğün durduğu arşivdir ve günlüğün bulunduğu yerden çözülür. Öbür kökler (Düzenle'nin kaynağı, Temizle'nin öbür klasörleri) bu makinede yoksa kullanıcıya sorulur, tahmin edilmez. Çevirme yalnız günlük okuma/yazma sınırında yapılır: bellekteki `JournalEntry` yine bu makinenin mutlak yollarını taşır, `Executor`'ın iş mantığı değişmez. Eski (mutlak yollu) günlükler okunmaya devam eder.

**Tech Stack:** .NET 10, System.Text.Json, xUnit 2.5.3.

**Spec:** `docs/superpowers/specs/2026-12-01-windows-mac-design.md` (Aşama 2)

## Global Constraints

- Commit'lerde Claude ortak yazar satırı yok. Commit mesajı Türkçe, `Alan: özet` biçiminde.
- Hiçbir dosya kaybolmaz ve kalıcı silinmez. Yolu çözülemeyen satır **tahmin edilmez**: atlanır ve "bu makinede bulunamadı" diye raporlanır.
- Çözülen yoldaki dosya beklenen dosya değilse (SHA-256 ya da boyut tutmuyorsa) o satır işlenmez.
- Eski (0.7.0 ve öncesi, mutlak yollu) günlükler okunmaya devam eder. Windows'ta aynen; Mac'te yalnız günlüğün arşiviyle eşleşen yollar çözülür.
- Yeni günlüklerde ayırıcı her zaman `/`.
- Galeri, zaman çizelgesi ve görüntüleyici yazılamayan diskte de çalışır; yalnız yazan işlemler (Düzenle, Temizle, Ayıkla, döndürme, Geri Al, devam) başlamadan durdurulur.
- Uygulama internete bağlanmaz. Mobil hiçbir belgeye yazılmaz.

## Review Focus

1. **Arşiv bir sürücü / disk kökü** (`E:\` ↔ `/Volumes/FOTO`): eski günlükte kökün adı yoktur. Mac'te bu günlük çözülmeli. → Task 2: `Legacy_DriveRootArchive_ResolvesOnMacVolume`.
2. **Günlük yarıda kesilmiş** (son satır yarım, başlık sağlam): okuma bozulmamalı, devam etmeli. Başlık satırı da yarımsa günlük eski biçim sanılmamalı. → Task 1: `Read_TruncatedLastLine_Ignored`, `Read_TruncatedHeader_NoEntries_NoCrash`.
3. **Kullanıcı yanlış klasör seçer** ("Bu klasör nerede?" sorusuna başka bir klasör): dosyalar SHA / boyutla tutmaz, hiçbir şey taşınmaz, satırlar raporlanır. → Task 2: `Undo_WrongLocatedRoot_NothingMoved`.
4. **Türkçe ve boşluklu klasör adları** (`Fotoğraflar/Şubat Tatili`): göreli yol iki sistemde aynı kalmalı. → Task 1: `RoundTrip_TurkishSpaces`.
5. **Aynı günlük iki kez geri alınır / devam ettirilir** (önce Mac'te kısmen, sonra Windows'ta): ikinci makine ilkinin yazdığı satırları okuyabilmeli. → Task 2: `Resume_PartlyOnOtherMachine_ContinuesRemaining`.

---

### Task 1: Günlük kökleri ve yol çevirme

**Files:**
- Create: `FotoDuzenleyici.Core/JournalRoots.cs`, `FotoDuzenleyici.Tests/JournalRootsTests.cs`

**Interfaces:**
- Produces:
  - Başlık:
    - `public sealed record JournalRoot(string Id, string Path)`
    - `public sealed record JournalHeader(int FormatVersion, IReadOnlyList<JournalRoot> Roots)`
    - JSON tek satır: `{"FormatVersion":2,"Roots":[{"Id":"0","Path":"E:\\Arsiv"},{"Id":"1","Path":"D:\\Kamera"}]}`.
    - Başlık satırı, içinde `"FormatVersion"` geçen ilk satırdır.
  - `public sealed class JournalRoots`:
    - `public static string HomeOf(string journalPath)`: `_Gunluk` klasörünün üstü. O klasörün adı `_Ayiklananlar` ise bir üstü daha (`<kök>/_Ayiklananlar/_Gunluk/x.jsonl` → `<kök>`).
    - `public static JournalRoots Create(string journalPath, IEnumerable<string> paths, IEnumerable<string>? roots = null)`: Yeni günlük için. Kök `0` = `HomeOf(journalPath)`. Ardından `roots` gelir; başka bir kökün içinde kalanlar atılır. `paths` içinde hiçbir köke düşmeyen yol varsa klasörü kök olarak eklenir. Kimlikler `"0"`, `"1"`, … sırasıyla verilir.
    - `public static JournalRoots Resolve(string journalPath, JournalHeader header, Func<string, string?>? locate)`: Var olan günlük için. Kök `0` = `HomeOf(journalPath)`. Öbür kökler şöyle çözülür:
      1. `Directory.Exists(root.Path)` ise kendisi.
      2. Değilse `locate?.Invoke(root.Path)`. Dönen klasör yoksa ya da null ise çözülmemiş.
      3. Çözülmemiş kökler `Unresolved` (`IReadOnlyList<string>`, başlıktaki yol) listesinde.
    - `public JournalHeader Header { get; }`.
    - `public string Encode(string absolutePath)`: `"{id}:{göreli yol, / ile}"`; yolu kapsayan en uzun kök seçilir.
    - `public string? Decode(string stored)`: Bu makinedeki mutlak yol. Kök çözülmemişse ya da biçim bozuksa null. `/` → `Path.DirectorySeparatorChar`.
    - `public bool WasRelocated(string stored)`: Kök `locate` ile bulunduysa true (Task 2'de boyut denetimi için).
  - Eski biçim: `public static string? DecodeLegacy(string absolute, string journalPath)`
    - Yol bu sistemin biçimindeyse (Windows'ta her yol; Unix'te `/` ile başlayan) olduğu gibi döner.
    - Unix'te Windows yolu (`X:\…`) ise: `home = HomeOf(journalPath)`. Eski kök, yolun ilk öyle önekidir ki son parçası `Path.GetFileName(home)` ile büyük/küçük harf duyarsız aynı olsun. `home` bir disk köküyse (`Volumes.RootOf(home) == home`) eski kök sürücü köküdür (`X:\`). Bulunursa `home` + kalan parçalar döner, bulunamazsa null.
- [ ] **Step 1: Testler:**
  - `HomeOf_Gunluk` (`…/Arsiv/_Gunluk/islem-1.jsonl` → `…/Arsiv`) ve `HomeOf_TemizleGunlugu` (`…/Kok/_Ayiklananlar/_Gunluk/t.jsonl` → `…/Kok`).
  - `Encode_UnderHome` → `"0:2026-01/2026-01-Foto/a.jpg"`.
  - `Encode_LongestRoot`: kökler `A`, `A/alt` için `A/alt/x.jpg` → alt kökün kimliği.
  - `Create_AddsFolderForUncoveredPath`.
  - `Create_DropsNestedRoot`.
  - `RoundTrip_TurkishSpaces`: `Fotoğraflar/Şubat Tatili/İzmir 1.jpg` kodlanıp aynen geri çözülür.
  - `Resolve_HomeFromJournalLocation`: başlıkta kök 0 = `Q:\FdArsiv` (bu makinede yok), günlük `tmp/Arsiv/_Gunluk` içinde → `Decode("0:a.jpg") == tmp/Arsiv/a.jpg`.
  - `Resolve_MissingRoot_AsksLocate`: kök 1 = `Q:\FdKamera` → `locate` `tmp/Kamera` döner → çözülür, `WasRelocated` true.
  - `Resolve_MissingRoot_NoLocate_Unresolved`: `Decode("1:a.jpg") == null`, `Unresolved == ["Q:\\FdKamera"]`.
  - `Resolve_LocateReturnsMissingFolder_Unresolved`.
  - `Decode_Malformed_Null` (`"a.jpg"`, `"9:x"`, `""`).
  - `Legacy_WindowsPathOnMac_MapsByArchiveName` (`[MacFact]`): günlük `tmp/Arsiv/_Gunluk/islem.jsonl`, `E:\Arsiv\2026-01\a.jpg` → `tmp/Arsiv/2026-01/a.jpg`; `D:\Kamera\b.jpg` → null.
  - `Legacy_OnWindows_AsIs` (`[WindowsFact]`).
- [ ] **Step 2: Kırmızı.** Run: `dotnet test FotoDuzenleyici.Tests -c Release --filter FullyQualifiedName~JournalRootsTests`. Expected: derleme hatası (`JournalRoots` yok).
- [ ] **Step 3: Uygulama.** `FotoDuzenleyici.Core/JournalRoots.cs`.
- [ ] **Step 4: Yeşil.** Aynı komut, hepsi geçer (yalnız-Windows testi Mac'te atlanır).
- [ ] **Step 5: Commit:** `Çekirdek: günlük kökleri (kök kimliği + göreli yol)`

### Task 2: Executor ve Ayıkla günlükleri taşınabilir

**Files:**
- Modify: `FotoDuzenleyici.Core/Executor.cs`: `JournalEntry` + `Size`, `Run`, `Execute`, `OpenJournal`, `ReadJournal`, `FinalStates`, `Pending`, `FindUnfinished*`, `Abandon`, `Undo`. `FotoDuzenleyici.Core/Discarder.cs:86-100` (Ayıkla çöp kaydı aynı yazıcıyla).
- Create: `FotoDuzenleyici.Tests/PortableJournalTests.cs`

**Interfaces:**
- Consumes: Task 1'in `JournalRoots`, `JournalHeader`, `DecodeLegacy`.
- Produces:
  - `JournalEntry.Size` (`long?`): Plana alınırken kaynağın boyutu. Eski günlükte yok (null).
  - `Executor(string journalPath, Action<string>? recycle = null, IEnumerable<string>? roots = null)`: `roots` yeni günlüğün kökleri (Düzenle: kaynak klasörleri; Temizle: bütün kökler).
  - `public Executor WithLocate(Func<string, string?> locate)`: Var olan günlük çözülürken eksik kök sorulur.
  - Statik okuyuculara son parametre olarak `Func<string, string?>? locate = null` eklenir: `ReadJournal`, `FinalStates`, `Pending`, `Undo`, `Abandon`, `FindUnfinishedIn`, `FindUnfinished`. Statik okuyucular yalnız **çözülebilen** satırları döndürür.
  - `ExecuteResult.NotFoundHere` (`List<string>`): çözülemeyen köklerin başlıktaki yolları. Çözülemeyen her satır `Skipped`'e eklenir.
  - `public static IReadOnlyList<string> UnresolvedRoots(string journalPath)`: `locate`'siz çözülemeyen kökler (arayüz soruyu sormadan önce bilsin diye).
  - Yazım: yeni günlüğün ilk satırı başlık, satırlarda `Source` / `Target` / `Keeper` kodlanmış. Var olan bir günlüğe eklenen satırlar o günlüğün biçimiyle yazılır (eski günlüğe eski biçim).
  - Geri Al'da kök `locate` ile bulunduysa ve `Size` varsa, taşınmış dosyanın boyutu `Size` ile tutmalıdır. Tutmazsa satır işlenmez, hata `"beklenen dosya değil"`. Kopya geri almada mevcut SHA-256 denetimi sürer.
- [ ] **Step 1: Testler.** "Öbür makine", günlüğün başlığına bu makinede olmayan kök yolları (`Q:\FdArsiv`, `/Volumes/FdKamera`) elle yazılarak ve klasörler taşınarak benzetilir.
  - `NewJournal_HasHeader_AndRelativePaths`: ilk satır başlık; satırlarda `0:` ile başlayan hedef.
  - `Undo_ArchiveMovedToOtherMachine_Works`: Düzenle `tmp/A/Arsiv`'e, kaynak `tmp/A/Kamera`; sonra `A` → `B` taşınır, başlık kökleri `Q:\…` yapılır; `Undo(locate: _ => tmp/B/Kamera)`. Sonuç: dosyalar kaynağa döner, SHA tutar.
  - `Undo_SourceRootMissing_NoLocate_ReportsNotFound`: `NotFoundHere == ["Q:\\FdKamera"]`, hiçbir dosya yer değiştirmez.
  - `Undo_WrongLocatedRoot_NothingMoved`: `locate` boş bir klasör döndürür. Taşıma (Temizle) satırlarında boyut tutmaz, kopya satırlarında SHA tutmaz; hiçbir dosya yer değiştirmez, hepsi raporlanır.
  - `Resume_PartlyOnOtherMachine_ContinuesRemaining`: yarım günlük (2 Planned, 1 Recycled) taşınmış klasörde `Resume` ile kalan 2'yi işler; eklenen satırlar kodlanmış biçimde.
  - `Clean_MultiRoot_JournalCoversBothRoots`: Temizle iki kökte (`tmp/K1`, `tmp/K2`); başlıkta ikisi var; `K2` satırları `1:` ile başlar; `Undo` ikisini de geri alır.
  - `Legacy_DriveRootArchive_ResolvesOnMacVolume` (`[MacFact]`): `JournalRoots.DecodeLegacy("E:\\2026-01\\a.jpg", "/Volumes/FdTest/_Gunluk/islem.jsonl")` → `/Volumes/FdTest/2026-01/a.jpg` (`Volumes.RootOf` bağlama listesinde olmayan `/Volumes/X`'i disk kökü sayar).
  - `LegacyJournal_StillUndoes`: Mevcut biçimde (başlıksız, mutlak yollu) elle yazılmış günlük `Undo` ile geri alınır.
  - `Read_TruncatedLastLine_Ignored` ve `Read_TruncatedHeader_NoEntries_NoCrash`: Yarım başlıkta okuyucu boş liste döndürür, istisna atmaz. `FindUnfinishedIn` o günlüğü "bitmemiş" saymaz.
  - `Discard_RecycleJournal_IsPortable`: Ayıkla çöp kaydının ilk satırı başlık.
- [ ] **Step 2: Kırmızı.** Run: `dotnet test FotoDuzenleyici.Tests -c Release --filter FullyQualifiedName~PortableJournalTests`.
- [ ] **Step 3: Uygulama.**
  - Okuma: Başlık varsa `JournalRoots.Resolve`, yoksa her satırda `DecodeLegacy`. Bellekteki `JournalEntry` mutlak yol taşır.
  - Yazma: `Executor` örneği günlüğün `JournalRoots`'unu tutar. `Run` yeni günlükte `Create(journal, planlanan yollar, roots)` ile başlığı yazar.
  - `Discarder.RecyclePhase` satırları aynı kodlamayla yazar.
  - `FinalStates`'in anahtarı çözülmüş mutlak yollardır.
- [ ] **Step 4: Bütün testler yeşil.** Run: `dotnet test FotoDuzenleyici.sln -c Release`.
- [ ] **Step 5: Commit:** `Çekirdek: taşınabilir işlem günlükleri`

### Task 3: Döndürme günlüğü ve yedek listesi taşınabilir

**Files:**
- Modify: `FotoDuzenleyici.Core/RotationJournal.cs` (`Append`, `Read`, `Undo`), `FotoDuzenleyici.Core/BackupManifest.cs` (`Load`, `TryGet`, `Set`, `Save`)
- Modify: `FotoDuzenleyici.Tests/RotationJournalTests.cs`, `FotoDuzenleyici.Tests/ArchiveBackupTests.cs`

**Interfaces:**
- Produces:
  - Döndürme satırında `path` köke göre göreli ve `/` ile yazılır. Kök = günlüğün `_Gunluk` klasörünün üstü (`JournalRoots.HomeOf`). `RotationEntry.Path` bellekte yine mutlaktır. Okumada:
    - Göreli satır → kök + yol.
    - Mutlak satır → `JournalRoots.DecodeLegacy`.
    - Çözülemeyen satır `Undo`'da `"ad: bu makinede bulunamadı"` olarak atlanır.
  - `BackupManifest`:
    - Anahtarlar ve `BackupEntry.Path` her zaman `/` ile. `TryGet` / `Set` gelen yolu `\` → `/` yapar.
    - Dosya `Version = 2` yazılır.
    - `Version 1` dosya okunurken yollardaki `\`, `/` olur.
- [ ] **Step 1: Testler:**
  - `Rotation_Append_WritesRelativePath`.
  - `Rotation_ArchiveMoved_UndoStillWorks`: klasör başka yere taşınır, `Undo` çalışır.
  - `Rotation_LegacyAbsoluteLine_StillReads`.
  - `Manifest_WindowsV1_ReadOnMac_SameKeys`: elle yazılmış v1 dosyada `2026-01\\a.jpg` → `TryGet("2026-01/a.jpg")` ve `TryGet(Path.Combine("2026-01","a.jpg"))` bulur.
  - `Manifest_Save_UsesForwardSlash`.
- [ ] **Step 2: Kırmızı.** Run: `dotnet test FotoDuzenleyici.Tests -c Release --filter "FullyQualifiedName~Rotation_|FullyQualifiedName~Manifest_"`.
- [ ] **Step 3: Uygulama.**
- [ ] **Step 4: Bütün testler yeşil.** Run: `dotnet test FotoDuzenleyici.sln -c Release`.
- [ ] **Step 5: Commit:** `Çekirdek: döndürme günlüğü ve yedek listesi taşınabilir`

### Task 4: Yazılamayan disk ve "Bu klasör nerede?"

**Files:**
- Modify: `FotoDuzenleyici.Core/PathUtil.cs`, `FotoDuzenleyici.ViewModels/Services.cs`, `ApplyStepViewModel.cs` (Run / Resume / Undo), `ConfirmStepViewModel.cs` (bitmemiş iş satırı), `MarkSession.cs` (Ayıkla), `ViewerViewModel.cs` (döndürme, `:314`), `ShellViewModel.cs` (`UndoRotations`, `:143`); App `WpfServices.cs` (yalnız `Services` yapıcı çağrısı derlensin)
- Create: `FotoDuzenleyici.Tests/ReadOnlyDiskTests.cs`, `FotoDuzenleyici.Tests/LocateRootTests.cs`

**Interfaces:**
- Produces:
  - `public static bool PathUtil.CanWrite(string dir)`: Var olan en yakın üst klasörde gizli bir deneme dosyası (`.fd-yazma-denemesi-<guid>`) açıp hemen siler. Başarılıysa true. `UnauthorizedAccessException` / `IOException` alınırsa false. Hiçbir zaman istisna atmaz.
  - `Services` + `Func<string, bool>? CanWrite = null` (null → `PathUtil.CanWrite`) ve `public bool Writable(string dir)`.
  - `public const string ReadOnlyMessage = "Bu diske bu bilgisayardan yazılamıyor"` (ViewModels, `Services` içinde). Mesajın sonuna klasör yolu eklenir.
  - Denetim yerleri:
    - `ApplyStepViewModel`: Düzenle'de arşiv ve (kaynak çöpe gidecekse) her kaynak; Temizle'de her kök; Geri Al / devamda günlüğün arşivi. Yazılamıyorsa iş başlamaz, `ErrorMessage` = mesaj.
    - `MarkSession`: Ayıkla kökü.
    - `ViewerViewModel` döndürme: dosyanın klasörü. Döndürme düğmesinin ipucu mesajı gösterir.
    - `ShellViewModel.UndoRotations`: günlüğün arşivi.
  - "Bu klasör nerede?":
    - `ApplyStepViewModel` Geri Al ve devam, `Executor`'a `locate = root => _s.Folders.PickFolder($"Bu klasör bu bilgisayarda nerede? {root}")` verir. Kullanıcı vazgeçerse null döner, o kökün satırları atlanır.
    - Sonuç ekranındaki hata listesine her bulunamayan kök için `"Bu bilgisayarda bulunamadı, atlandı: {root}"` eklenir.
    - Cli `--undo` / `--resume`: soru yok; bulunamayan kökler aynı metinle yazılır.
- [ ] **Step 1: Testler:**
  - `CanWrite_TempFolder_True`.
  - `CanWrite_ReadOnlyFolder_False` (`[MacFact]`, `chmod 555`, sonda geri açılır).
  - `CanWrite_MissingFolder_UsesNearestExisting`.
  - `Apply_ReadOnlyArchive_DoesNotStart`: sahte `CanWrite` → false; `ErrorMessage` mesajla başlar, hiçbir dosya değişmez.
  - `Undo_ReadOnlyArchive_DoesNotStart`.
  - `MarkSession_ReadOnlyRoot_DoesNotDiscard`.
  - `Viewer_Rotate_ReadOnly_NotWritten`.
  - `Undo_MissingSourceRoot_AsksPicker_AndUndoes`: sahte klasör seçici doğru klasörü verir, dosyalar döner.
  - `Undo_MissingSourceRoot_PickerCancelled_ReportsNotFound`: seçici null döner, hata listesinde "Bu bilgisayarda bulunamadı" satırı var.
- [ ] **Step 2: Kırmızı.** Run: `dotnet test FotoDuzenleyici.Tests -c Release --filter "FullyQualifiedName~ReadOnlyDiskTests|FullyQualifiedName~LocateRootTests"`.
- [ ] **Step 3: Uygulama.**
- [ ] **Step 4: Bütün testler yeşil; çözüm derlenir.** Run: `dotnet test FotoDuzenleyici.sln -c Release`.
- [ ] **Step 5: Commit:** `Arayüz mantığı: yazılamayan disk, bulunamayan klasörü sorma`

### Task 5: Belgeler

**Files:**
- Modify: `README.md`, `README.en.md` (Geri Al bölümü), `CHANGELOG.md` (`[Yayınlanmamış]`), `YOL_HARITASI.md`

- [ ] **Step 1: README / README.en.** Geri Al bölümüne şunlar yazılır:
  - Harici diskte bir bilgisayarda yapılan işlem öbüründe geri alınabilir ya da sürdürülebilir.
  - Kaynak klasör o bilgisayarda yoksa uygulama yerini sorar.
  - Mac'te NTFS disk salt okunurdur; iki sistemde yazmak için exFAT önerilir.
- [ ] **Step 2: CHANGELOG.**
  - **Eklendi:** taşınabilir günlükler; "Bu klasör nerede?" sorusu; yazılamayan diskte işlem başlamadan uyarı.
  - **Değişti:** yedek listesi yolları `/` ile yazılır (eski liste okunur, yeniden yedekleme gerekmez).
- [ ] **Step 3: YOL_HARITASI.** "Taşınabilir arşiv" maddesi ✅ (Aşama 2) olur.
- [ ] **Step 4: Son denetim.** Run: `dotnet test FotoDuzenleyici.sln -c Release`. Expected: yeşil.
- [ ] **Step 5: Commit:** `Belgeler: taşınabilir arşiv, Aşama 2`

## Notlar

- WPF arayüzünde görünür bir değişiklik yalnız iki yerde var: klasör seçici başlığı ve sonuç / hata metinleri. Mac arayüzü Aşama 3'te gelir; bu aşamadaki mantık ViewModels'te olduğu için orada da aynen çalışır.
- Ayıkla'nın Geri Dönüşüm Kutusu / Çöp Sepeti kaydı yalnız bilgi amaçlıdır (çöpten geri alma uygulamanın işi değil); yine de taşınabilir yazılır.
- Klasik pencere (`MainWindow`) Geri Al'ı `locate`'siz çağırır: bulunamayan kökler atlanır ve raporlanır. Klasik görünüm Aşama 4'te kalkıyor.
