# Windows + macOS, Aşama 0: .NET 10 ve iki sistemli CI — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Bütün projeler .NET 10'a geçer; çözüm Mac'te derlenir; CI Windows'ta test eder ve Mac'te derler. Davranış değişmez.

**Architecture:** Hedef çerçeve `net8.0-windows` → `net10.0-windows` (Core'un Windows'tan kurtulması Aşama 1'in işi). Kökte `global.json` SDK'yı sabitler, `Directory.Build.props` Windows dışında derlemeye izin verir. CI aynı SDK'yı `global.json`'dan okur.

**Tech Stack:** .NET 10 SDK (10.0.404 yerelde), WPF, xUnit, GitHub Actions (windows-latest, macos-latest).

**Spec:** `docs/superpowers/specs/2026-12-01-windows-mac-design.md` (Aşama 0)

## Global Constraints

- Commit'lerde Claude ortak yazar satırı yok. Commit mesajı Türkçe, `Alan: özet` biçiminde.
- Uygulama internete bağlanmaz; davranış ve kullanıcı arayüzü bu aşamada değişmez.
- Hedef: **.NET 10** (LTS). Windows sürümü her adımda derlenir ve testleri geçer.
- Mac yalnız derler: WPF Mac'te çalışmaz, testler bu aşamada yalnız Windows CI'da koşar.
- Mobil hiçbir belgeye yazılmaz.

## Review Focus

1. **Tek dosyalı yayın:** `publish.ps1` .NET 10 ile hâlâ tek `FotoDuzenleyici.exe` ve Setup.exe üretmeli; CI'daki "Kur, denetle, kaldır" işi geçmeli (Task 2 doğrulaması).
2. **`EnableWindowsTargeting` Windows'u etkilememeli:** özellik yalnız Windows dışında açılır; Windows derlemesi aynı çıktıyı verir (Task 1 koşulu).
3. **.NET 10 uyarıları hataya dönmemeli:** yeni çözümleyici uyarıları (ör. eskimiş API) derlemeyi kırmamalı; çıkan yeni uyarılar listelenir, bu aşamada düzeltilmez (Task 1 doğrulaması).
4. **Eski ayar / önbellek dosyaları** (`%LOCALAPPDATA%\FotoDuzenleyici\*.json`) .NET 10'daki System.Text.Json ile okunmaya devam etmeli: mevcut `Settings` / `HashCache` / `QualityCache` / `ReviewStore` gidiş-dönüş testleri Windows CI'da geçmeli (Task 2 doğrulaması).
5. **Kurulu sürümün üzerine kurulum:** 0.7.0 kuruluyken yeni Setup.exe ayarları korumalı — Inno Setup betiği değişmediği için CI'daki kurulum testi yeterli; ek test yok.

---

### Task 1: .NET 10'a geçiş ve Mac'te derleme

**Files:**
- Create: `global.json`
- Create: `Directory.Build.props`
- Modify: `FotoDuzenleyici.Core/FotoDuzenleyici.Core.csproj:4`, `FotoDuzenleyici.ViewModels/FotoDuzenleyici.ViewModels.csproj:4-5`, `FotoDuzenleyici.App/FotoDuzenleyici.App.csproj:10`, `FotoDuzenleyici.Cli/FotoDuzenleyici.Cli.csproj:11`, `FotoDuzenleyici.Tests/FotoDuzenleyici.Tests.csproj:4`

**Interfaces:**
- Produces: `global.json` (Task 2'deki CI `global-json-file` ile okur).

- [ ] **Step 1: `global.json`** — `{"sdk": {"version": "10.0.100", "rollForward": "latestFeature"}}`.
- [ ] **Step 2: `Directory.Build.props`** — tek özellik: `<EnableWindowsTargeting Condition="'$(OS)' != 'Windows_NT'">true</EnableWindowsTargeting>`, üstünde Türkçe yorum ("Mac'te derlenebilsin; WPF orada çalışmaz").
- [ ] **Step 3: Beş csproj'da** `net8.0-windows` → `net10.0-windows`. ViewModels'deki yorum "Core net10.0-windows olduğu için" olur. Paket sürümlerine dokunulmaz.
- [ ] **Step 4: Mac'te temiz derleme**

Run: `rm -rf */bin */obj && dotnet build FotoDuzenleyici.sln -c Release`
Expected: `0 Hata`. .NET 8'de olmayan yeni uyarılar varsa bu planın sonundaki "Notlar" bölümüne yazılır (bu aşamada düzeltilmez).

- [ ] **Step 5: `git status` temiz olmalı** (bin/obj yok sayılıyor) — yalnız 7 dosya değişmiş/eklenmiş.
- [ ] **Step 6: Commit** — `Derleme: .NET 10'a geçiş, Mac'te derlenebilir`

### Task 2: İki sistemli CI

**Files:**
- Modify: `.github/workflows/build.yml` (üç `setup-dotnet` adımı; yeni iş)

**Interfaces:**
- Consumes: `global.json` (Task 1).

- [ ] **Step 1:** Üç `actions/setup-dotnet@v4` adımında `dotnet-version: '8.0.x'` → `global-json-file: global.json`.
- [ ] **Step 2:** Yeni iş `mac` (`runs-on: macos-latest`, ad: `Mac'te derleme`): checkout, setup-dotnet (`global-json-file`), `dotnet build FotoDuzenleyici.sln -c Release`. `release` işinin `needs`'ine eklenmez (Mac paketi yayınlanmıyor).
- [ ] **Step 3: Yerel YAML denetimi** — Run: `python3 -c "import yaml,sys;yaml.safe_load(open('.github/workflows/build.yml'))"` → hata yok.
- [ ] **Step 4: Commit** — `CI: .NET 10, Mac'te derleme işi`
- [ ] **Step 5: CI doğrulaması** — dal GitHub'a gönderilir (**kullanıcı onayıyla**), PR açılır; `test`, `kurulum`, `mac` üç işi de yeşil olmalı. Kırmızıysa düzeltilir, bu adım tekrarlanır.

### Task 3: Belgeler

**Files:**
- Modify: `README.md` ("Kaynaktan derleme"), `README.en.md` (aynı bölüm), `CHANGELOG.md` (`[Yayınlanmamış]` → `### Değişti`), `YOL_HARITASI.md` (ilk madde)

- [ ] **Step 1: README / README.en** — ".NET 8 SDK gerekir" → ".NET 10 SDK gerekir"; altına: Mac'te `dotnet build` çalışır, uygulama ve testler şimdilik yalnız Windows'ta çalışır (Windows + macOS geçişi sürüyor, `YOL_HARITASI.md`).
- [ ] **Step 2: CHANGELOG** — `### Değişti` altına: "**.NET 10:** uygulama .NET 10 ile derlenir (.NET 8'in desteği bitti). Kullanıcı için değişen bir şey yok; kurulum yine .NET gerektirmez."
- [ ] **Step 3: YOL_HARITASI** — "⬜ .NET 10 ve iki sistemli CI" → "✅ … (Aşama 0)".
- [ ] **Step 4: Commit** — `Belgeler: .NET 10`

## Notlar

- Task 1: .NET 10 ile yeni uyarı yok. Derlemede yalnız .NET 8'de de olan iki test uyarısı var (xUnit2013, xUnit1031).
