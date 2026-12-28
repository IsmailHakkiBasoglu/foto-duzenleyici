# Ajan kuralları

Bu depoda çalışan iki ajanın (Claude Code ve Codex) ortak kural dosyası. `CLAUDE.md` yalnız bu dosyayı içeri alır;
kurallar burada değişir.

## Proje

Foto Düzenleyici: dağınık klasörlerdeki fotoğraf ve videoları çekim tarihine göre `Yıl-Ay` klasörlerine toplayan,
kopyaları bulan masaüstü uygulaması. .NET 10, Avalonia; Windows ve macOS (Apple Silicon). Her şey bilgisayarda çalışır,
uygulama internete bağlanmaz.

- `FotoDuzenleyici.Core`: tarama, tarih okuma, kopya bulma, planlama, güvenli uygulama, günlük, yedek
- `FotoDuzenleyici.ViewModels`: ekran mantığı; arayüz kitaplığına bağlı değil, testli
- `FotoDuzenleyici.Desktop`: güncel arayüz (Avalonia), iki sistemde
- `FotoDuzenleyici.App`: eski arayüz (WPF); paketlenmez, `TEST_LISTESI.md` bitince kaldırılacak
- `FotoDuzenleyici.Cli`: komut satırı (`fotoduzenle`). `--apply` yalnız Düzenle (`--root`) ve Temizle (`--clean`) planının
  uygulanmasını denetler; verilmezse plan uygulanmaz. **`--undo`, `--resume` ve `--backup` ise `--apply` olmadan da hemen
  çalışır ve dosyalara dokunur**; `--csv` rapor dosyası yazar.
- `FotoDuzenleyici.Tests`: Core ve ViewModels testleri
- `FotoDuzenleyici.Desktop.Tests`: arayüz testleri (Avalonia Headless)
- `docs/superpowers/specs`: tasarımlar; `docs/superpowers/plans`: uygulama planları

Kullanıcıya dönük davranış `README.md`'de anlatılır.

## Komutlar

.NET 10 SDK gerekir (`global.json`).

| İş | Komut | macOS | Windows |
|---|---|---|---|
| Derleme | `dotnet build FotoDuzenleyici.sln` | ✅ (WPF yalnız derlenir) | ✅ |
| Bütün testler | `dotnet test FotoDuzenleyici.sln` | ✅ | ✅ |
| Tek test sınıfı | `dotnet test FotoDuzenleyici.Tests --filter FullyQualifiedName~SinifAdi` | ✅ | ✅ |
| Uygulamayı açma | `dotnet run --project FotoDuzenleyici.Desktop` | ✅ | ✅ |
| Mac paketi (`dist/mac`) | `./publish.sh` | ✅ | ❌ |
| Zip ve Setup.exe (`dist`) | `./publish.ps1` (Setup için Inno Setup 6) | ❌ | ✅ |
| Eski WPF arayüzünü açma | `dotnet run --project FotoDuzenleyici.App` | ❌ | ✅ |

CI (`.github/workflows/build.yml`) `main`'e giden her PR'da iki sistemde test eder ve paketleri dener.
Mac'te yeni bir worktree'de ilk `dotnet test` sırasında `VideoTests` zaman aşımına uğrayabilir: macOS, VLC kitaplıklarını ilk
açılışta tek tek denetler. Bir kez daha çalıştırınca geçmelidir; yine düşerse gerçek hatadır.
`installer/test-install.ps1` elle çalıştırılmaz: kurulu Foto Düzenleyici'yi kaldırır.

## Proje kuralları

- **Dosyalar asla kaybolmaz.** Kullanıcı dosyasına dokunan her işlem geri alınabilir olmalı: önce günlüğe yazılır,
  var olan dosyanın üzerine yazılmaz, kalıcı silme yapılmaz (Geri Dönüşüm Kutusu / Çöp Sepeti ya da `_Ayiklananlar`).
- **WPF'e yeni özellik eklenmez.** Yeni iş Core, ViewModels ve Desktop'a girer.
- **Önce tasarım.** Yeni özelliğin tasarımı, kod yazılmadan önce `docs/superpowers/specs/YYYY-AA-GG-konu-design.md`
  olarak yazılır.
- Denemeler gerçek fotoğraf arşivinde değil, geçici ya da kopya klasörde yapılır.
- **Commit mesajları Türkçe:** `Konu: ne değişti` (ör. `Mac paketi: imzalamadan önce Microsoft'un imzası kaldırılır`).
  Gerekiyorsa gövdede nedeni anlatılır.
- `main`'e doğrudan commit, push ya da merge yapılmaz; bunları kullanıcı onaylar.

## İş birliği

- **Claude yazar, Codex inceler.** Kullanıcı işi Codex'e devrettiyse Codex yazar.
- Dosya taşıma, Geri Al, günlük (journal) ya da yedekleme mantığına dokunan **her değişiklik** birleştirilmeden önce
  Codex'in adversarial review'undan geçer (`/codex:adversarial-review --base main`). Başlıca yerler, Core'da:
  `Executor`, `JournalFile`, `JournalRoots`, `RotationJournal`, `Discarder`, `CleanSession`, `ArchiveBackup`,
  `BackupManifest`, `RecycleBins`, `WindowsRecycleBin`, `MacTrash`, `PathUtil`. Liste tam değildir; ölçü, değişikliğin
  bu mantığa dokunmasıdır.
- Codex incelemelerini **Türkçe** yazar: özet, bulgu başlıkları ve açıklamalar. Kod, dosya adları, komutlar ve `[P1]` gibi
  önem etiketleri olduğu gibi kalır.
- İnceleme bulguları körü körüne uygulanmaz: her biri koda bakılarak değerlendirilir, katılınmayanlar gerekçesiyle
  kullanıcıya yazılır.
- İşi devretmeden önce `HANDOFF.md` güncellenir ve commit atılır. İşi devralan önce `HANDOFF.md`'yi ve `git status`'u okur.
- Kullanım limiti dolmak üzereyse yeni işe başlanmaz: `HANDOFF.md` güncellenir, commit atılır, kullanıcıya haber verilir.
- Paralel çalışma yalnız ayrı git worktree'lerde yapılır; aynı anda en fazla iki ajan çalışır.
- Görev listesi `YOL_HARITASI.md` (özellikler) ve `TEST_LISTESI.md`'dir (elle denenecekler); ayrı `TASKS.md` açılmaz.
- Yalnız abonelikler kullanılır: API anahtarı tanımlanmaz, kredi ya da ek kullanım açılmaz. Codex'e ChatGPT hesabıyla
  girilir.
