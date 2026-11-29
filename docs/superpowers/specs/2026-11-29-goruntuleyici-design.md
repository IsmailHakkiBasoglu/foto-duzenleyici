# Görüntüleyici — tasarım

Durum: onaylandı (2026-11-29) · Tarih: 2026-11-29 · Yol haritası: "Fotoğraflar uygulaması yerine", 2. sürüm
Önceki parça: [Sürekli galeri](2026-11-20-surekli-galeri-design.md) (1. sürüm, main'de)

## Amaç ve neden

Kullanıcı uygulamayı Windows Fotoğraflar ve Gezgin yerine, fotoğraf ve videoları için **ana galeri** olarak
kullanmak istiyor. 1. sürümde sürekli galeri geldi. Ama galeride bir dosyaya çift tıklayınca hâlâ Windows'un
varsayılan uygulaması açılıyor. Bu sürümde uygulamanın **kendi görüntüleyicisi** gelir. Kullanıcı Fotoğraflar'ı hiç
açmadan şunları yapabilir:

- büyük bakmak, yakınlaştırmak;
- çekim bilgisini ve konumu görmek;
- videoyu oynatmak;
- seri çekimleri toplu görmek;
- yanlış yönde çekilmiş fotoğrafı düzeltmek;
- kötü kareyi atmak.

Kullanıcı kararları (2026-11-29 konuşması):

- **Döndürme / aynalama: A.** JPEG'in EXIF yön etiketi **dosyanın içinde** değiştirilir. Pikseller ve öbür bütün
  meta veriler birebir aynı kalır. Kullanıcının sorusu "çekim/oluşturma tarihi değişir mi?" idi; cevap: hayır,
  dosya tarihleri de korunur.
- **Konum: 1.** Panelde koordinat ve **Haritada aç** düğmesi. Düğme konumu varsayılan tarayıcıda açar. Uygulamanın
  kendisi internete bağlanmaz; yer adı yok.
- **Seriler: 3.** Galeride **Serileri topla** düğmesi, varsayılan açık. Açıkken bir seri tek karo olur ve üstünde
  "×12" yazar. Kapalıyken bütün kareler görünür, seridekilerin köşesinde küçük işaret olur. Görüntüleyicide altta
  seri şeridi.
- **Video: 3.** Önce Windows'un oynatıcısı (WPF `MediaElement`, Media Foundation). Oynatamadığı dosyada açıklama ve
  **Varsayılan uygulamayla aç**. Kullanıcının arşivinde sık takılırsa VLC motoru ayrı bir işte eklenir.
- **Silme: 2.** Delete kareyi "atılsın" diye işaretler. Görüntüleyiciden çıkarken **Gözden geçir** gelir; onaylanınca
  Geri Dönüşüm Kutusu'na gider (Ayıkla ile aynı akış, RAW eşi birlikte gider).
- **Görünüş:** tarayıcıdaki taslak onaylandı ("güzel olmuş"). Taslak `.superpowers/brainstorm/…/goruntuleyici.html`
  (git'e girmez). Taslaktaki düzen:
  - üstte çubuk: ← Galeri, başlık, ⟲ ⟳ ⇋ ⛶ ⓘ ⋯;
  - ortada resim; sağda açılır-kapanır bilgi paneli;
  - altta seri şeridi (videoda oynatma denetimleri);
  - işaretli karede soluk resim ve kırmızı "Atılacak" etiketi.
- Önceden verilmiş: görüntüleyici yalnız uygulama içinden açılır. Gezgin'de çift tık / dosya ilişkilendirme yok;
  sağ tık özellikleri ileride.

## Kapsam

1. **Görüntüleyici sayfası:**
   - Galeriden ve ay görünümünden çift tık / Enter ile açılır; ← → ile gezilir.
   - Tekerlekle yakınlaştırma; F11 tam ekran.
2. **Bilgi paneli:** EXIF çekim bilgisi, dosya bilgisi, konum + Haritada aç, RAW eşi.
3. **Video oynatma:** oynat/duraklat, sarma çubuğu, süre, ses.
4. **Seriler:**
   - Çekim zamanına göre gruplama.
   - Galeride Serileri topla düğmesi ve ×N karosu.
   - Görüntüleyicide seri şeridi.
5. **Kayıpsız döndürme / aynalama:**
   - Yalnız JPEG; yalnız yön etiketi değişir.
   - Günlük yazılır; Geri Al ile geri alınır.
6. **İşaretle + Gözden geçir + at:** Ayıkla'daki akış görüntüleyicide de çalışır, galeriden açılınca bütün arşiv için.

## Hedef dışı

- HEIC, PNG, RAW, video döndürme. Etiketi olmayan JPEG'e etiket ekleme.
- Piksel döndürme (yeniden kodlama), kırpma, renk ayarı, film simülasyonları (ileride ayrı iş).
- Yer adı, harita görünümü, internetten herhangi bir şey indirmek.
- VLC / ek codec. Bu sürümde yalnız Windows'un oynatıcısı.
- Gezgin dosya ilişkilendirmesi, sağ tık "benzerlerini bul".
- Görüntüleyicide yıldız, etiket, albüm, slayt gösterisi.
- Seri tespitinde görüntü karşılaştırma (benzerlik izi). Yalnız zaman ve makine bilgisi.
- Ay görünümü ızgarasında serileri toplamak. Ay görünümü bütün kareleri göstermeye devam eder.

## İstenmeyenler (çalışsa bile başarısızlık sayılır)

- **Döndürmenin yön etiketinin 2 baytı dışında tek bir bayta dokunması** ya da dosyanın oluşturma/değiştirme
  tarihini değiştirmesi.
- Döndürme yarıda kalınca bozuk dosya. Yazma tek ve küçük olmalı, sonra doğrulanmalı. Doğrulama tutmazsa dosya
  eski baytlarına döner.
- Onaysız silme. Delete yalnız işaretler; atma yalnız Gözden geçir'deki düğmeyle olur.
- Uygulamanın internete bağlanması. Haritada aç **tarayıcıyı** açar, uygulama istek yapmaz.
- Görüntüleyiciden dönünce galerinin konum kaybetmesi ya da atılan dosyaları göstermeye devam etmesi.
- Büyük resimler arasında gezerken takılma. Sıradaki resim önceden çözülür (bugünkü `LargeImage` gibi).

## Yaklaşımlar

1. **Galeriye ayrı yeni görüntüleyici; ay görünümünün Ayıkla'sı olduğu gibi kalır.**
   - Az dokunuş.
   - Ama iki ayrı büyük-resim ekranı olur: bilgi paneli, video, döndürme ikisinde ayrı ayrı yapılır ya da biri eksik
     kalır. Kullanıcı ay görünümünde çift tıkladığında da aynı görüntüleyiciyi bekler.
2. **Tek görüntüleyici; Ayıkla da onu kullanır (seçilen).**
   - Görüntüleyici bir dosya listesi üzerinde çalışır: galeriden açılınca bütün arşiv (seriler toplu ise seriler),
     ay görünümünden açılınca o ay.
   - Ayıkla'nın işaretleme ve atma işi ay görünümünden ayrılıp ortak bir parçaya taşınır. Hem ay görünümü hem galeri
     bunu kullanır.
   - Ayıkla'nın bugünkü davranışları görüntüleyicide de kalır: sola/sağa sürükleme, Delete, RAW'ı tut.
   - Bedeli: ay görünümünde bir yeniden düzenleme. Mevcut Ayıkla testleri bunun güvencesi.
3. **Ayrı pencere.** Tam ekran ve çoklu monitör için doğal; ama gezinme, işaretler, galeriye dönüş ve katalog
   güncellemesi pencereler arası olur. Uygulama tek pencereli sayfa düzeninde. Elendi.

## Nasıl çalışır

### Açma ve gezinme

**Açma:**

- **Galeriden:** karoya çift tık ya da Enter görüntüleyiciyi açar. Bugün dosya Windows'ta açılıyor; bu, ⋯ menüsünde
  "Varsayılan uygulamayla aç" olarak kalır.
- **Ay görünümünden:** çift tık / Enter / Ayıkla ▶ görüntüleyiciyi açar. Bugünkü Ayıkla büyük görünümünün yerini alır.

**Görüntüleyici sayfası:**

- Zaman çizelgesi sayfasının içinde galerinin / ay görünümünün üstüne açılır (ayrı pencere değil).
- **← Galeri** (ya da ← Ay) ve Esc kapatır. Galeri kaldığı yere döner ve açılan son dosya seçili gelir.

**Gezinme listesi:** açan ekranın gösterdiği karolar.

- Galeriden: bütün aylar, galeri sırasıyla (yeniden eskiye). Serileri topla açıksa her seri tek öğedir.
- Ay görünümünden: o ayın fotoğrafları, ay görünümü sırasıyla.
- ← → önceki/sonraki öğe. Home/End ilk/son öğe.
- Seri içinde ↑ ↓ ya da şeritteki kareye tıklama.
- Seri öğesine gelince serinin **ilk karesi** gösterilir. *Builder'a bırakılan:* son bakılan kareyi hatırlamak.
- **Toplu olmayan liste** (ay görünümü her zaman; galeride Serileri topla kapalıyken; benim kararım):
  - Her kare ayrı öğedir; ← → kareden kareye gider, başlıktaki sayı kareleri sayar.
  - Gösterilen kare bir serideyse seri şeridi yine görünür (bağlam için); ↑ ↓ ve şeride tıklama serinin içinde gider.
  - Gezinme listesi modeli: öğe = bir kare ya da (toplu ise) bir seri. Her öğe kendi serisini (varsa) bilir.

**Başlık:** tarih, saat, dosya adı ve "3 / 1.284" (öğe sırası / öğe sayısı).

**Büyük resim:**

- Bugünkü `LargeImage` kullanılır: ekran genişliğinde çözme, son 4 sonucun tutulması, sıradakinin önceden yüklenmesi.
- Yakınlaştırma tekerlekle yapılır, fare noktası sabit kalır (`CompareWindow.ZoomAt` mantığı). Yakınken sürükleyerek
  kaydırılır.
- Çift tık ya da 0 tuşu sığdırır. Yakınlaşınca resim tam çözünürlükte yeniden çözülür.
- **Önerim, builder'a bırakılan:** %100'ü geçince tam boy çözme.

**Tam ekran:** F11 (ve ⛶). Pencere tam ekran olur, üst çubuk ve panel gizlenir, Esc çıkar.

### Bilgi paneli

**Gösterme:** ⓘ ya da I açar/kapatır. Açık/kapalı durumu ayarlarda tutulur (`Settings.ViewerInfoOpen`, varsayılan açık).

**Okuma:**

- Bilgiler **dosya açılınca okunur**, katalog okumasına eklenmez. Böylece galeri okuması yavaşlamaz.
- Yeni Core işlevi: `MediaInfo.Read(path) → MediaDetails`, MetadataExtractor ile. Sonuç küçük bir önbellekte
  tutulur (son 50).

**Alanlar** (olmayan satır gizlenir):

| Satır | Kaynak |
|---|---|
| Çekim | `MediaFile.Taken` + gün adı, saniyeli: "14 Ağustos 2026 Cuma, 17:32:08"; tarih EXIF'ten değilse yanında kaynağı ("dosya adından" / "dosya zamanından") |
| Makine | Make + Model (Model, Make ile başlıyorsa Make yazılmaz) |
| Objektif | ExifSubIfd LensModel (yoksa LensMake + LensSpecification) |
| Ayarlar | f/FNumber · ExposureTime (1/250 sn, 1 sn üstü "2,5 sn") · ISO · FocalLength mm |
| Dosya | genişlik × yükseklik (yön uygulanmış hâli) · boyut |
| Video | süre (QuickTime), çözünürlük, fps (varsa) |
| Konum | GPS enlem, boylam (5 ondalık, nokta ile) + **Haritada aç ↗** |
| Klasör | dosyanın klasörü; tıklanınca Gezgin'de dosya seçili açılır |
| RAW eşi | "+ RAW eşi var (DSCF4471.RAF)" ve RAW'ı tut seçeneği |

**Haritada aç:**

- `https://www.openstreetmap.org/?mlat={lat}&mlon={lon}#map=16/{lat}/{lon}` adresini varsayılan tarayıcıda açar.
  Sayılar `CultureInfo.InvariantCulture` ile yazılır.
- Yeni `IShell.OpenUrl(string)`. Uygulama ağ isteği yapmaz.

**Konumun kaynağı:**

- Fotoğrafta `GpsDirectory.GetGeoLocation()`.
- Videoda MetadataExtractor QuickTime konum alanı verirse (ISO 6709 metni) o; vermezse konum satırı görünmez.

### RAW eşi

- JPG'nin RAW eşi bugünkü gibi `MonthItems.Build` / `RawJpgPairs` ile JPG'ye bağlıdır. RAW ayrı öğe olmaz.
- **Space**, JPG ile RAW arasında gidip gelir. RAW için gömülü önizleme ya da `ImageHasher.Decode` ne veriyorsa o
  gösterilir. Çözülemezse "RAW önizlemesi yok" yazar.
- Başlıkta hangisinde olunduğu yazar.
- RAW'ı tut düğmesi: Ayıkla'daki komutun aynısı.
- Yalnız RAW olan dosya (JPG'si yok) normal öğe olarak gösterilir. Döndürme kapalı.

### Seriler

**Kural (benim seçimim):**

- Aynı aydaki fotoğraflar çekim zamanına göre sıralanır.
- Ardışık iki kare şu koşullarda aynı seridir:
  - **aynı makine** (Make + Model + varsa Serial);
  - çekim zamanları arasında **en çok 2 saniye** var (SubSec varsa hesaba katılır);
  - ikisinin tarihi de EXIF'ten.
- Seri en az **3 kare** olur. 2 kare seri sayılmaz, çünkü elle art arda çekilmiş iki kare sık rastlanır.
- Yalnız fotoğraflar seri olur. RAW eşi JPG'sine bağlı kalır, sayılmaz. Videolar seri olmaz.
- Eşikler sabit olarak tek yerde tutulur (`Bursts.MaxGap = 2 s`, `Bursts.MinFrames = 3`). Gerçek arşivde
  denedikten sonra değişebilir.
- Yeni Core işlevi: `Bursts.Group(IReadOnlyList<MediaFile>) → IReadOnlyList<IReadOnlyList<MediaFile>>`.
  Benzerlik izi gerekmez; katalogdaki bilgi yeter.

**Galeri:**

- Ay başlığının yanında **Serileri topla** düğmesi. Tek ayar, bütün aylar için geçerli; ayarlarda tutulur
  (`Settings.GalleryStackBursts`, varsayılan açık). Taslakta ay başlığındaydı. *Builder'a bırakılan:* üst çubuğa
  (Galeri | Tablo yanına) almak.
- **Açıkken:**
  - Seri tek karo olur, küçük resmi serinin ilk karesidir.
  - Sağ üstte "×12" rozeti, arkasında üst üste yığılmış gölge.
  - Ay başlığındaki **sayı değişmez**: tabloyla aynı dosya sayısı.
- **Kapalıyken:** bütün kareler görünür; seridekilerin sol üst köşesinde küçük sarı işaret.
- `GalleryLayout` satırları karo sayısına göre kurar; düğme değişince galeri yeniden kurulur ve görünen ay korunur.

**Görüntüleyici:** gösterilen kare bir serideyse altta seri şeridi çıkar:

- küçük resimler;
- seçili kare vurgulu;
- "3 / 12" ve "↑ ↓ seri içinde" yazısı.

Seri değilse şerit görünmez.

### Video

- Video öğesinde resim yerine `MediaElement` olur. Altta oynat/duraklat, geçen süre, sarma çubuğu, toplam süre ve
  ses (sessiz/açık + düzey) bulunur.
- Space oynat/duraklat yapar.
- Açılınca **kendiliğinden oynamaz**; ilk kare / küçük resim görünür, ▶ ile başlar. *Builder'a bırakılan:*
  kendiliğinden başlatma seçeneği yok.
- Başka öğeye geçince ya da görüntüleyici kapanınca durur ve dosyayı bırakır.
- **Oynatılamazsa** (`MediaFailed`): "Bu video burada oynatılamıyor (Windows bu biçimi açamıyor)" ve
  **Varsayılan uygulamayla aç**.
- Video döndürülmez; ⟲ ⟳ ⇋ pasiftir.

### İşaretleme, Gözden geçir, atma

**Ortak parça:**

- Ay görünümündeki işaret / Gözden geçir / at mantığı (`MonthViewModel.Triage.cs`) ortak bir parçaya taşınır:
  - işaretli öğeler, RAW'ı tut;
  - `Discarder.Plan` / `Discarder.Run`;
  - sonuç iletisi;
  - çıkarken soru (`ILeaveGuard`).
- Ay görünümü ve galeriden açılan görüntüleyici bunu kullanır. Bugünkü Ayıkla testleri ortak parçaya karşı geçmeye
  devam eder.

**Görüntüleyicide işaretleme:**

- **Delete:** işaretler ya da işareti kaldırır ve sonrakine geçer (Ayıkla gibi).
- **Sürükleme:** sola sürükleme atılsın, sağa sürükleme kalsın (Ayıkla gibi). Yakınlaştırılmışken sürükleme
  kaydırmadır.
- İşaretli kare soluk görünür, köşede kırmızı "Atılacak · geri almak için Delete" yazar.
- Seri öğesinde Delete **yalnız gösterilen kareyi** işaretler. Şeritte işaretli kareler kırmızı çizgili olur.
  *Builder'a bırakılan:* "seriyi tümden işaretle" ⋯ menüsünde.

**Kapatırken ve atarken:**

- **Ay görünümünden açıldıysa** (benim kararım): kapatınca bugünkü Ayıkla gibi ay ızgarasına dönülür, işaretler kalır.
  Gözden geçir ay görünümündeki "Atılacaklar" düğmesiyle açılır. Ayıkla'nın akışı ve testleri değişmez.
- **Galeriden açıldıysa** ve işaretli varsa kapatınca **Gözden geçir** ekranı açılır. Bugünkü ay görünümü Gözden geçir ekranının aynısı;
  galeriden açıldıysa karolar ay ay gruplanır.
- Oradan "Vazgeç" işaretleri bırakmadan görüntüleyiciye döner. "İşaretleri bırak" işaretsiz çıkar.
- Galeriden atılan dosyalar için `Discarder.Plan` kökü **zaman çizelgesinin kökü** olur. `_Ayiklananlar\Ayikla`
  oranın altına düşer.
- Atılan dosyalar katalogdan düşer (`MediaCatalog.Remove`); galeri ve tablo sayıları yeniden okumadan güncellenir
  (1. sürümdeki `Patch` gibi).

### Kayıpsız döndürme / aynalama

**Ne zaman açık:** ⟲ (Shift+R), ⟳ (R), ⇋ (aynala, yatay) yalnız şu koşulların hepsi tutunca açıktır. Tutmazsa
düğme pasiftir ve ipucu nedeni yazar.

- Dosya `.jpg`/`.jpeg` ve JPEG başlığı geçerli.
- APP1 Exif içinde IFD0'da **Orientation (0x0112) etiketi var**, türü SHORT, sayısı 1.
- Dosyada **XMP `tiff:Orientation` yok.** Varsa bazı uygulamalar onu okur, iki değer çelişir; bu sürümde dokunulmaz.
- Dosya salt okunur değil ve açılabiliyor.

**Yeni yön:**

- 8 EXIF yönünün döndürme ve aynalama ile birleşimi küçük bir tablodan hesaplanır:
  `Orientation.Compose(int current, OrientOp op) → int`, `OrientOp` = RotateRight, RotateLeft, MirrorHorizontal.
- Tablonun 8 × 3 değeri testle sabitlenir (ör. 1 + Sağa = 6, 6 + Sağa = 3, 1 + Aynala = 2).

**Yazma** (Core, `OrientationWriter.Write(path, newValue) → sonuç`):

1. Dosyanın oluşturma ve son yazma zamanı okunur.
2. Dosya `FileShare.None` ile açılır, belleğe okunur (fotoğraflar küçük). Etiketin değer baytlarının konumu bulunur:
   TIFF başlığı, bayt sırası (II/MM), IFD0 girdisi, girdi + 8.
3. Eski değer okunur; beklenen değerle aynı değilse durulur (dosya başka yerde değişmiş).
4. Yalnız o **2 bayt** yerinde yazılır, `Flush(true)`.
5. Dosya zamanları geri konur.
6. **Doğrulama:** dosya yeniden okunur. Uzunluk aynı olmalı; o 2 bayt dışındaki bütün baytlar bellekteki kopyayla
   aynı olmalı. Tutmazsa bellekteki asıl hâli geri yazılır, zamanlar geri konur ve hata gösterilir.

**Kayıt ve geri alma:**

- **Günlük:** her döndürme günlüğe bir satır yazar:

  ```json
  {"path":…,"offset":…,"from":1,"to":6,"time":…}
  ```

  Dosya görüntüleyicinin her açılışı için bir tane, **zaman çizelgesi kökünün `_Gunluk` klasöründe** (Düzenle ve
  Temizle günlükleriyle aynı yerde; benim kararım): `Dondur-YYYYMMDD-HHmmss.jsonl`. Böylece Geri Al'ın bugünkü
  dosya seçme penceresi onu da gösterir.
- **Geri Al** (benim kararım):
  - Shell'in Geri Al'ı seçilen günlüğün biçimine bakar. Döndürme günlüğüyse Düzenle akışına / Uygula sayfasına
    **gitmez**; satırları sondan başa geri alır: değer hâlâ `to` ise `from` yazılır, aynı yazma ve doğrulama ile.
    Değer değişmişse o dosya atlanır.
  - Sonuç bir ileti penceresinde: "12 fotoğrafın yönü geri alındı" + atlananlar (en çok birkaçı, adlarıyla).
  - Sonra katalog bırakılır (zaman çizelgesi açıksa yeniden okunur), küçük resimler yeni yönle gelir.
  - Görüntüleyicide ters yönde döndürmek de aynı sonucu verir.
- **Yedekle ile ilişki** (benim kararım): Yedekle değişen dosyayı boyut + değiştirme zamanıyla anlar
  (`ArchiveBackup`). Dosya tarihi korunduğu için döndürülen fotoğraf yedeğe yeniden gitmez ve yedek eski yönde kalır.
  Bunu önlemek için Yedekle, arşivin `_Gunluk` klasöründeki `Dondur-*.jsonl` günlüklerinde geçen ve yedeklemeden
  sonra döndürülmüş dosyaları "değişmiş" sayar ve yeniden kopyalar. Doğrula / Onar'da bu dosyalar "arşivde
  döndürüldü" olarak ayrı gösterilir, hata sayılmaz. Kullanıcının "dosya tarihleri değişmesin" kararı korunur.
- **Döndürmeden sonra:**
  - `MediaFile.Orientation` güncellenir;
  - büyük resim önbelleği ve o dosyanın küçük resmi yenilenir;
  - galeri karosu yeni yönle çizilir.

  Benzerlik / kalite önbelleklerinin anahtarı ilk 64 KB'yi içerdiği için kendiliğinden yenilenir.
- **Tekrar basma:** hızlı art arda basmalar her biri ayrı yazma olur. *Builder'a bırakılan:* kısa bir bekleme ile
  birleştirip tek yazmak.
- **RAW eşi:** JPEG döndürülünce RAW'a dokunulmaz. Panelde "RAW döndürülmedi" notu çıkmaz (gereksiz).

**Belgeler:**

- README Güvenlik bölümüne şu madde eklenir: "Görüntüleyicide döndürme / aynalama yalnız JPEG'in yön etiketini
  (2 bayt) değiştirir; çekim tarihi, GPS ve öbür bilgiler, dosya tarihleri korunur. Döndürülen fotoğraf, döndürülmemiş
  kopyasıyla artık birebir aynı sayılmaz."
- "İçerik hiç değiştirilmez" maddesi "Düzenle, Temizle ve Ayıkla dosya içeriğini değiştirmez" diye daraltılır.
  README.en.md'de aynısı.

### Klavye

| Tuş | İş |
|---|---|
| ← → / Home End | önceki / sonraki / ilk / son öğe |
| ↑ ↓ | seri içinde önceki / sonraki kare |
| Space | videoda oynat/duraklat; RAW eşi varsa JPG ↔ RAW |
| Delete | işaretle / işareti kaldır, sonrakine geç |
| R / Shift+R / M | sağa / sola döndür / aynala |
| I | bilgi paneli |
| F11 | tam ekran |
| 0, çift tık | sığdır |
| Esc | tam ekrandan çık; değilse görüntüleyiciyi kapat (işaretliyse Gözden geçir) |

Space'in iki anlamı çakışmaz: videonun RAW eşi olmaz.

## Testler (ViewModels / Core, WPF'siz)

- **`Orientation.Compose`:** 24 değerin tamamı. Dört kez sağa = aynı. Aynala + aynala = aynı.
- **`OrientationWriter`:** test için küçük JPEG'ler üretilir (II ve MM bayt sıralı).
  - Yazdıktan sonra yalnız 2 bayt farklı; dosya zamanları aynı.
  - Etiket yoksa, XMP varsa, salt okunursa reddeder.
  - Beklenen eski değer tutmazsa dokunmaz.
  - Günlük satırı `_Gunluk`'a yazılır; Geri Al bu biçimi tanır, eski değeri koyar, değişmiş dosyayı atlar.
- **Yedekle:** günlükte geçen, yedekten sonra döndürülmüş dosya yeniden kopyalanır; Doğrula onu hata saymaz.
- **`MediaInfo.Read`:** örnek dosyalardan Lens, f, enstantane metni (1/250 sn, 2,5 sn), ISO, GPS, eksik alan.
- **`Bursts.Group`:**
  - 2 s sınırı; 3 kare alt sınırı;
  - farklı makine bölünür;
  - EXIF'siz tarih seri olmaz;
  - SubSec ile aynı saniye.
- **Galeri:** topla açık/kapalı karo sayısı, ×N metni, ay sayısı değişmez, ayar saklanır.
- **Görüntüleyici gezinmesi:**
  - galeriden bütün arşiv, ay görünümünden o ay;
  - seri öğesi ve ↑ ↓;
  - kapatınca seçili öğe.
- **İşaretleme:** Delete, Gözden geçir'e çıkış, galeriden atmada kök = zaman çizelgesi kökü, katalogdan düşme.
  Bugünkü Ayıkla testleri ortak parçayla yeşil.
- **Haritada aç:** URL nokta ile ve `tr-TR` kültüründe doğru; `OpenUrl` çağrılır.
- Testler kültürü `tr-TR` yapar (CI İngilizce Windows).

## Builder'a bırakılanlar

- Yakınlaşınca tam boy çözme eşiği; yakınlaştırma sınırları.
- Seri öğesinde son bakılan kareyi hatırlamak.
- Serileri topla düğmesinin yeri (ay başlığı ya da üst çubuk).
- Hızlı art arda döndürmelerin tek yazmada birleştirilmesi.
- "Seriyi tümden işaretle" menü öğesi.
- Bilgi paneli genişliği, yazı boyları, simgeler (WPF-UI simge setinden).
- `MediaElement` ses düzeyinin hatırlanıp hatırlanmayacağı.

## Belgeler

- CHANGELOG `[Yayınlanmamış]`: görüntüleyici, bilgi paneli, video, seriler, döndürme.
- README / README.en: görüntüleyici paragrafı, Güvenlik maddesi (yukarıda).
- YOL_HARITASI: "Fotoğraflar yerine" 2. parça.
