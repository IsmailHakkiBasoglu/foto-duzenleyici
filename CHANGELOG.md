# Değişiklik Günlüğü

Bu projedeki önemli değişiklikler bu dosyada tutulur.
Biçim [Keep a Changelog](https://keepachangelog.com/tr-TR/1.1.0/), sürüm numaraları
[Anlamsal Sürümleme](https://semver.org/lang/tr/) kurallarına uyar.

## [Yayınlanmamış]

### Eklendi
- **Gelen kutusu:** Ana ekranda bir klasör gelen kutusu yapılır; uygulama açıkken oraya gelen fotoğraf ve videolar
  kendiliğinden arşivin tarih klasörlerine yerleşir, arşivde olanlar `_Tekrarlar`'a gider. Yazılması süren dosya
  beklenir. Sonuç üstteki bantta: **Arşivi aç**, **Geri al**. Geri alınca ya da dosyalar çöpe gönderilemiyorsa gelen
  kutusu kapanır; arşiv diski takılı değilse bekler. Kapatınca süren yerleştirme de durur.
- **Kart takılınca içe aktar:** uygulama açıkken fotoğraf makinesi kartı (kökünde `DCIM` olan disk) takılınca
  pencerenin üstünde "… takıldı · İçe aktar" bandı çıkar. İçe aktar, kartı kaynak ve son arşivi hedef alan Düzenle'yi
  açar; karttaki dosyaları çöp kutusuna atma bu akışta kapalı başlar. Telefonlar disk olarak görünmediği için henüz yok.
- **Mac uygulaması:** `./publish.sh` Apple Silicon Mac'te `Foto Düzenleyici.app`'i ve `fotoduzenle` komut satırı aracını
  derler; uygulama Uygulamalar klasörüne sürüklenir. VLC'nin eklenti listesi pakette hazır gelir: ilk video beklemeden
  açılır.
- **Yeni arayüz (Avalonia), Mac'te de çalışır.** Ana ekran, Düzenle, inceleme bölümleri
  (Yinelenenler, Benzerler + karşılaştırma penceresi, Kusurlu, Hatalar), Temizle, Yedekle, zaman çizelgesi (sürekli
  galeri, zaman çubuğu, tablo), ay görünümü (Izgara / Takvim, Ayıkla, Gözden geçir) ve görüntüleyici iki sistemde
  aynı. Video oynatma ve video küçük resimleri LibVLC ile. Mac'te kısayollar sistemin: ⌫ işaretler, ⌃⌘F tam ekran,
  "Çöp Sepeti" ve "Finder" denir. Windows'ta Setup.exe ve zip bu arayüzle gelir.
- **Taşınabilir arşiv:** Düzenle, Temizle, Ayıkla ve döndürme günlükleri yolları arşive göre yazar. Harici diskte bir
  bilgisayarda yapılan işlem öbüründe (Windows ↔ Mac) geri alınabilir ya da kaldığı yerden sürer. Eski günlükler
  okunmaya devam eder.
- **"Bu klasör bu bilgisayarda nerede?"**: Geri Al ya da devam ederken günlüğün kaynak klasörü bu bilgisayarda
  yoksa sorulur. Gösterilen klasördeki hiçbir dosyanın üzerine yazılmaz; taşınacak ya da kopyalanacak dosyanın boyutu
  plandakiyle tutmazsa dokunulmaz. Vazgeçilirse o klasörün dosyaları atlanır ve sonuçta "Bu bilgisayarda bulunamadı"
  diye yazılır. Eski günlükte başka sürücüdeki yol tahmin edilmez, "bulunamadı" sayılır.
- **Yazılamayan disk:** bu bilgisayardan yazılamayan diskte (Mac'te NTFS) Düzenle, Temizle, Ayıkla, döndürme ve
  Geri Al başlamadan "Bu diske bu bilgisayardan yazılamıyor" denir; hiçbir dosyaya dokunulmaz.
- **Kodak** (`.dcr`, `.kdc`, `.k25`) ve **Nikon** `.nrw` RAW dosyaları tanınır.
- **Sürekli galeri** (zaman çizelgesinin yeni varsayılan görünümü): seçilen klasördeki bütün aylar tek bir uzun
  ızgarada, yeniden eskiye; ay başlığında dosya sayısı ve **Ayıkla ▶** (o ayın ay görünümünü açar, dönünce galeri
  aynı yerde kalır). Sağ kenarda **zaman çubuğu**: yıl etiketleri ve ay çentikleri; tutup sürükleyince ya da
  tıklayınca o tarihe atlar, sürüklerken yanda "Ekim 2026" balonu. **Galeri | Tablo** seçimi hatırlanır; tablo ve
  galeri aynı sayıları gösterir.
- **Görüntüleyici:** galeride ya da ay görünümünde çift tık / Enter fotoğrafı uygulamanın içinde büyük açar
  (Windows Fotoğraflar açılmaz). ← → gezinir, tekerlek yakınlaştırır (yakınken sürükleyerek kaydırılır, çift tık
  sığdırır), F11 tam ekran. **Bilgi paneli** (I): çekim tarihi, makine, objektif, diyafram · enstantane · ISO ·
  odak, çözünürlük ve boyut, klasör (tıklayınca Gezgin'de seçili açılır), GPS varsa koordinat ve **Haritada aç**
  (konumu tarayıcıda OpenStreetMap'te açar; uygulama internete bağlanmaz). RAW eşi varsa Space JPG ↔ RAW önizlemesi.
  Delete kareyi "atılsın" diye işaretler; galeriden açıldıysa kapatınca **Gözden geçir** gelir (ay ay gruplu,
  "İşaretleri bırak" da var), onaylanınca Geri Dönüşüm Kutusu'na gider.
- **Video oynatma:** görüntüleyicide oynat/duraklat (Space), sarma çubuğu, süre, ses. Windows'un açamadığı biçimde
  "Varsayılan uygulamayla aç".
- **Seri çekimler:** aynı makineyle en çok 2 saniye arayla çekilmiş en az 3 kare bir seri sayılır. Galeride
  **Serileri topla** (varsayılan açık) her seriyi tek karoda "×12" rozetiyle gösterir; kapalıyken seri karelerinin
  köşesinde sarı işaret. Görüntüleyicide altta seri şeridi, ↑ ↓ seri içinde gezer.
- **Kayıpsız döndürme / aynalama:** görüntüleyicide R (sağa), Shift+R (sola), M (aynala). Yalnız JPEG'de ve yalnız
  EXIF yön etiketinin 2 baytı değişir; pikseller, çekim tarihi, GPS ve öbür bilgiler, dosya tarihleri olduğu gibi
  kalır. Yazdıktan sonra dosya doğrulanır. Her döndürme `_Gunluk\Dondur-….jsonl` günlüğüne yazılır; **Geri Al** bu
  günlüğü seçince yönler geri konur. Yön etiketi olmayan, XMP yön bilgisi taşıyan, salt okunur JPEG'ler ile RAW ve
  videolar döndürülmez (düğmenin ipucu nedenini yazar).
- **Videolara küçük resim:** Gezgin'in kullandığı Windows küçük resmi (galeride ve ay görünümünde); codec yoksa
  eskisi gibi 🎬 yer tutucusu.

### Değişti
- **Windows kurulumu yeni arayüzü kurar.** Eski sürümün üzerine kurulur; ayarlar, kısayollar, sağ tık menüsü ve PATH
  girdisi kalır, eski arayüzün dosyaları temizlenir. Video oynatıcı (VLC) pakette geldiği için indirme ve kurulum
  büyür. Zip'te `FotoDuzenleyici.exe`'nin yanında artık bir `libvlc` klasörü var.
- **Yedek listesi** (`.fotoduzenleyici-yedek.json`) yolları her zaman `/` ile yazar. Eski liste okunur, yeniden
  yedekleme gerekmez; Mac'te de aynı dosyalar "değişmemiş" sayılır.
- **Fotoğraf çözme:** fotoğraflar artık Windows'un görüntü bileşeni (WIC) yerine Windows'ta ve Mac'te aynı
  kütüphanelerle açılır: JPEG / PNG / WebP / GIF / BMP SkiaSharp ile; HEIC, TIFF ve bütün RAW'lar Magick.NET ile.
  HEIC için Windows'ta ek kurmak gerekmez. Benzerlik ve kalite önbelleği ilk taramada yeniden hesaplanır (dosyalar
  `benzerlik-onbellek-2.json`, `kalite-onbellek-2.json`); benzerlerde verdiğin kararlar korunur. Benzer grupları ve
  bulanık / karanlık puanları önceki sürümden çok az farklı çıkabilir.
- **Düzenle'de kaynak kaldırma:** Geri Dönüşüm Kutusu'na gidemeyen kaynak dosya (ör. kutusu olmayan SD kart)
  artık kalıcı silinmez: kopya arşive alınıp doğrulanır, kaynak yerinde kalır ve sonuçta "yerinde bırakıldı" uyarısı
  görünür. Kartı kendin boşaltabilirsin.
- Mac'in exFAT disklerde bıraktığı `._ad` ekleri ve `.DS_Store` dosyaları taranmaz.
- **.NET 10:** uygulama .NET 10 ile derlenir (.NET 8'in desteği bitti). Kullanıcı için değişen bir şey yok; kurulum
  yine .NET gerektirmez.
- Zaman çizelgesi dosyaları **bir kez okur** ve uygulama açık kaldıkça bellekte tutar: sayfaya dönünce, ay
  görünümüne girince yeniden okunmaz. "Yeniden say" düğmesi **Yeniden tara** oldu ve her şeyi baştan okur.
  Düzenle, Temizle ya da Geri Al başlayınca bellekteki bilgi bırakılır, zaman çizelgesine dönünce yeniden okunur.
  Gezgin'de yapılan değişiklikler için Yeniden tara.
- Galeride çift tık / Enter artık görüntüleyiciyi açar; Windows'un varsayılan uygulaması karonun sağ tık menüsünde
  ("Varsayılan uygulamayla aç").
- Ay görünümündeki **Ayıkla** görüntüleyiciyi kullanır: sürükleyerek atılsın / kalsın, Delete, RAW'ı tut aynen
  çalışır; bilgi paneli, yakınlaştırma, seri şeridi ve döndürme de gelir.
- **Yedekle** döndürülen fotoğrafları yeniden kopyalar (döndürme dosya tarihini değiştirmediği için döndürme
  günlüklerine bakar); Onar'da bu dosyalar "arşivde döndürüldü" diye ayrı yazılır.

### Kaldırıldı
- **Klasik görünüm** (eski pencere) ve `--klasik` seçeneği: oradaki bütün incelemeler yeni arayüzde var.

### Düzeltildi
- **Veri güvenliği:** Yedekle, yedekteki `_Gecici` klasöründe yalnız kendi yarım kopyalarını temizler. Ayıkla, gözden
  geçirildikten sonra değişen dosyayı atmaz. Döndürme önce günlüğe yazılır, yazılamazsa dosyaya dokunulmaz. Komut
  satırında `--csv` var olan dosyanın üzerine yazmaz, yeni rapora sıra ekler (`plan-2.csv`); `--undo` ve `--resume`, klasörü bulunamayan dosya kaldıysa
  çıkış kodu 2 döner.
- Uygula ve Geri Al, adı geçici kopyanınkine benzeyen (`….kopya_tmp`, `….geri_tmp`) ve o işe ait olmayan bir dosyayı
  silebiliyordu.
- Dosya kopyalanırken başka bir uygulama kaynağı değiştirirse yeni hâli çöpe gitmez, yerinde kalır.
- Çökmeyle yarım kalan işten vazgeçilince, taşınmış ama sonucu yazılamamış dosya Geri Al'dan düşmez.
- Aynı saniyede başlayan iki iş tek günlükte birleşmez.

## [0.7.0] - 2026-11-19

### Eklendi
- **Zaman çizelgesi** (ana ekranda dördüncü kart): seçilen klasördeki fotoğraflar yıl × ay tablosunda; kutu ne
  kadar koyuysa o ay o kadar çok fotoğraf. Sayım yolu seçilir: **Klasör adlarından** (Düzenle'nin `Yıl-Ay`
  klasörleri, hızlı) ya da **Çekim tarihinden** (EXIF; klasör düzenli olmasa da çalışır, ilerleme ve Durdur var).
  Foto / Raw / Video / Hepsi süzgeci; kutunun üstüne gelince sayı, boyut ve tür dağılımı; tıklayınca ay
  görünümü açılır (aşağıda). `_Tekrarlar` gibi özel klasörler ve Yıl-Ay dışında kalan dosyalar ayrıca yazılır;
  art arda boş yıllar tek satıra toplanır. Hiçbir dosyaya dokunmaz; son seçilen klasör hatırlanır.
- **Ay görünümü ve hızlı ayıklama:** zaman çizelgesinde dolu bir aya tıklayınca o ayın fotoğrafları küçük
  resimlerle açılır (günlere bölünmüş Izgara ya da Takvim; son seçilen hatırlanır). **Ayıkla** tek tek büyük
  görünüm: ← → gezinme, Delete ya da sola sürükleme "atılsın", sağa sürükleme "kalsın". JPG'nin RAW eşi onunla
  gider; **RAW'ı tut** ile yerinde kalır. **Gözden geçir** ekranında onaylanan dosyalar Geri Dönüşüm Kutusu'na
  gider; kutunun alamadığı dosyalar (çıkarılabilir / ağ sürücüsü, kutu kapalı, dosya kutudan büyük) kalıcı
  silinmez, `_Ayiklananlar\Ayikla`'ya taşınır (günlüklü, Geri Al ile geri alınır). Dönüşte ayın sayısı yeniden
  sayılmadan güncellenir; işaretli dosya varken çıkarken sorulur.

### Değişti
- Ana ekran kartları 2 × 2 düzende.

## [0.6.0] - 2026-11-11

### Eklendi
- **Setup.exe** (Türkçe / İngilizce kurulum): yalnız bu kullanıcıya (yönetici izni yok) ya da tüm kullanıcılara
  kurulur; Başlat menüsü kısayolu, isteğe bağlı masaüstü kısayolu, klasör ve sürücü sağ tık menüsünde
  **Foto Düzenleyici ile aç**, komut satırı aracını PATH'e ekleme. Yeni sürüm eskisinin üzerine kurulur,
  ayarlar kalır; uygulama açıksa kurulum önce kapatılmasını ister. Kaldırırken ayarların silinmesi sorulur
  (varsayılan: kalır). Taşınabilir zip de yayınlanmaya devam eder.
- Sağ tıkla (ya da `FotoDuzenleyici.exe <klasör>` ile) açılınca klasör ana ekranda seçili gelir: Düzenle
  kartında kaynak, Temizle kartında temizlenecek klasör olur; × ile bırakılır.

### Değişti
- Komut satırı aracının adı `fotoduzenle.exe` (önce `FotoDuzenleyici.Cli.exe`).

## [0.5.0] - 2026-11-10

### Eklendi
- **Yedekle ekranı** (yeni arayüz, ana ekrandaki Yedekle kartı ve Düzenle'nin Bitti ekranı): arşiv ikinci bir
  diske artımlı kopyalanır. Kopyalama başlamadan önce özet gösterilir (yeni, değişmiş, aynı, arşivde yok,
  gereken ve boş alan); onaylamadan hiçbir şey kopyalanmaz. Durdurulan yedek kaldığı yerden sürer. **Yedeği
  doğrula** yedeği baştan okuyup eksik ve bozuk dosyaları bulur, **Onar** bunları arşivden yeniden kopyalar.
  Son arşiv ve yedek klasörü hatırlanır.
- Yedek diski dolar ya da koparsa sonuç ekranı "Yedekleme yarıda kaldı" der ve **Kaldığı yerden devam et**
  sunar; başlatılamayan yedekleme ve doğrulama da kendi başlığıyla gösterilir.
- Doğrulamada okunamayan dosyalar "okunamadı" diye ayrı sayılır, nedenleri listelenir.

### Düzeltildi
- Üst çubuktaki Geri Al'dan sonra Bitti ekranındaki **Yedekle…** düğmesi çalışmıyordu.
- Yedekleme başında arşiv yeniden taranırken ilerleme "%0" görünüyordu; artık "Arşiv yeniden taranıyor…" yazar.
- Önceki yarım kopyalar (`_Gecici`) boş alana sayılmıyordu; özet yanlışlıkla "yer yetmiyor" diyebiliyordu.
- Klasörler iç içeyken özet anlamsız 0'lar ve "Diskte boş: 0 B" gösteriyordu; artık yalnız engel yazılır.

## [0.4.0] - 2026-11-08

### Eklendi
- Yeni arayüzde Benzerler'e klasikteki toplu düğmeler: **Önerileri uygula (yalnız ★ kalsın)**, **Bulanıkları
  ayıkla** (seri çekimlerde; en net kareye ve incelenmiş gruplara dokunmaz) ve **Hepsini koru**.
- **Temizle ekranı** (yeni arayüz, ana ekrandaki Temizle kartı): seçilen klasörlerdeki birebir kopyaları,
  benzer kareleri ve bulanık / karanlık fotoğrafları Düzenle'deki inceleme ekranlarıyla ayıklar. Ayıklananlar
  her klasörün kendi `_Ayiklananlar\Tekrarlar|Benzerler|Kusurlu` klasörüne, göreli yoluyla **taşınır**
  (kopyalanmaz, silinmez); düzen olduğu gibi kalır. Kopyalarda öncelikli klasörler seçilebilir. Durdur,
  kaldığı yerden devam et ve Geri Al çalışır. Son temizlenen klasörler ayrıca hatırlanır.
- Okunamayanlar bölümünde küçük resim, dosya adı ve neden; çift tık dosyayı açar.

### Değişti
- Düzenle ve Temizle aynı sihirbazı paylaşır (iş türü katmanı `IScanJob`); Düzenle'nin davranışı değişmedi.
- Geri Al, boş kalan klasörleri kaldırır. Temizle'de her şey yerine döndüyse günlükle birlikte `_Ayiklananlar` da
  silinir; içinde başka dosya olan klasöre dokunulmaz. Düzenle'de arşiv klasörü ve günlüğü kalır.

## [0.3.0] - 2026-11-08

### Eklendi
- **Yeni arayüz (2. parça): inceleme ekranları.** "Tara ve incele" adımının sol menüsünde Özet ve Plan,
  Yinelenenler, Benzerler, Kusurlu ve Okunamayanlar bölümleri. Klasikteki davranış aynen:
  - **Yinelenenler:** her grupta korunacak konum seçilir; "düzenli" ve "elle seçildi" etiketleri, Öneriye dön.
  - **Benzerler:** aynı kare, küçültülmüş kopya ve seri çekim grupları; tıkla kalsın ↔ ayıkla, çift tık ya da
    Enter ile tam ekran karşılaştırma, "Yalnız incelenmemişler" süzgeci. Her grupta en az bir kare kalır.
  - **Kusurlu:** bulanık / karanlık kareler; süzgeçler ve tıkla ayıkla.
- Tarama dört aşamaya çıktı: metadata, kopyalar, benzerlik izi, netlik. Benzerlik ve netlik Düzen
  seçeneklerinden kapatılabilir; durdurulursa inceleme bulunanlarla açılır, hesaplananlar önbellekte kalır.
- İncelemedeki kararlar Onayla'ya geçerken plana yansır; ayıklanan karelerin RAW eşi varsa bir kez sorulur.
  Onayla özetinde "_Benzerler'e / _Kusurlu'ya ayrılacak" satırları; plan süzgecinde Benzer ve Kusurlu.
- Kararlar Klasik görünümle aynı dosyada saklanır; biri ötekinin kararını görür.

### Değişti
- Benzer / kusurlu grup kurma mantığı, iki pencerenin ortak kullandığı Core sınıfına (`ReviewBuilder`) taşındı.

## [0.2.0] - 2026-11-07

### Eklendi
- **Yeni arayüz (1. parça):** Windows 11 görünümünde (WPF-UI, koyu / açık / sistem teması) yeni bir pencere.
  Ana ekranda modüller: Düzenle hazır; Temizle ve Yedekle ekranları sonraki parçalarda. Düzenle dört adımlı:
  - **Klasörler:** birden çok kaynak + arşiv; var olmayan klasör uyarıyla gösterilir, taranmaz. Düzen
    seçenekleri ve son kullanılan klasör çiftleri hatırlanır.
  - **Tara ve incele:** özet kutucukları, dikkat listesi, süzülebilir ve aranabilir plan tablosu, CSV.
  - **Onayla:** ne yapılacağının özeti; yer, başka disk ve yarım kalmış işlem denetimleri. Yer yetmezse ya
    da yarım işlem çözülmeden Uygula açılmaz; yarım işlem buradan devam ettirilir ya da bırakılır.
  - **Uygulanıyor / Bitti:** ilerleme, kalan süre, güvenli Durdur; sonuç, yapılamayanlar, bu işlemi Geri Al.
- Eski pencere **Klasik görünüm** olarak ayarlar menüsünden açılır (benzerler, kusurlu ve yinelenenlerde
  korunacak konum seçimi şimdilik orada). `FotoDuzenleyici.exe --klasik` doğrudan eski pencereyi açar.
- "Klasik görünümde incele" ve ayarlar menüsündeki Klasik görünüm, yeni akışta seçili kaynakları, arşivi ve
  düzen seçeneklerini eski pencereye taşır ve taramayı kendiliğinden başlatır (önceden boş açılıyordu).
- Ekran mantığı test edilebilen ayrı bir katmanda (`FotoDuzenleyici.ViewModels`); Düzenle akışı uçtan uca
  testli.
- **Yedekleme (çekirdek ve komut satırı):** `--root <arşiv> --backup <yedek>` arşivi ikinci bir diske
  artımlı kopyalar. Her dosya kopyalanırken SHA-256 ile doğrulanır; doğrulanmayan dosya yedeklendi
  sayılmaz. Hiçbir şey silinmez: arşivden silinen dosya yedekte kalır, değişen dosyanın eski hali
  `_EskiSurumler\yyyy-MM-dd` altına taşınır. `_Tekrarlar` varsayılan olarak atlanır
  (`--include-duplicates`). Yer yetmiyorsa ya da yedek klasörü arşivle iç içeyse hiç başlamaz; yarıda
  kesilirse kaldığı yerden sürer. Yedek listesi yedek kökünde `.fotoduzenleyici-yedek.json`.
- `--verify-backup <yedek>`: yedeği baştan sona okuyup eksik ve bozuk dosyaları bulur (sorun varsa
  çıkış kodu 1). Çekirdekte bozuk dosyaları arşivden onarma da var (bozuk kopya `_Bozuk`'a taşınır);
  yedek ekranı yeni arayüzle gelecek.
- **Arşiv her zaman taranır:** hedef klasör taranan klasörün dışında olsa da taramaya katılır. Başka bir
  oturumda arşive girmiş bir fotoğrafın aynısı yeniden gelirse `_Tekrarlar`'a ayrılır, arşivdeki kalır;
  arşive elle atılmış dosyalar da aynı adlandırmaya uyar. İç içe klasörler iki kez taranmaz.
- Çekirdekte `OrganizeSession`: birden çok kaynak klasör + arşiv ile tara → kopya bul → planla akışı,
  arayüzden bağımsız (yeni arayüzün temeli). Komut satırı da arşivi tarıyor.
- **Temizle (çekirdek ve komut satırı):** `--clean <klasör>` (birden çok) birebir kopyaları dosyaları tarih
  klasörüne taşımadan bulur; `--priority <klasör>` ile kopyalardan hangisinin kalacağı belirlenir
  (öncelikli klasördeki, yoksa en eski). `--apply` fazla kopyaları temizlenen klasörün
  `_Ayiklananlar\Tekrarlar\<asıl yol>` altına taşır: aynı diskte yeniden adlandırma, anında biter, silinmez;
  `--undo <günlük>` yerine döndürür. Çekirdek benzer ve kusurlu kareleri de `_Ayiklananlar\Benzerler` /
  `\Kusurlu`'ya ayıklamayı destekliyor; ekranı yeni arayüzle gelecek.
- `_Ayiklananlar` klasörleri hiçbir taramaya girmez (Düzenle dahil): ayıklanan bir dosya sonraki
  düzenlemede arşive geri gelmez.

### Değişti
- Adında çekim günü başka biçimde zaten yazılı olan dosyalara (`IMG-20240312-WA0007`, `12.03.2024 doğum
  günü`, `IMG_20240312_101500`) "ada tarih ekle" seçeneğinde ikinci bir tarih öneki eklenmiyor. Farklı bir
  günün tarihi yazılıysa önek eklenir. İsim çakışmasında tarih yine zorunlu.
- Kaynak (model) adı, dosya adında herhangi bir yerde ayrı bir sözcük olarak geçiyorsa (`Canon_IMG_0001`,
  `Canon IMG_0001`) sona tekrar eklenmiyor.

## [0.1.6] - 2026-11-07

### Eklendi
- **RAW + JPG eşleri birlikte:** aynı klasörde aynı adı taşıyan RAW ve JPG (ya da HEIC) aynı kare
  sayılıyor. Düzenli arşivde `2026-01-Raw` klasörü kardeş `2026-01-Foto` klasörüyle eşleniyor; tekrar
  çalıştırmada da eşler tanınıyor.
- Benzerler'de ayıklanan karenin RAW eşi varsa Plan'a basınca soruluyor: RAW'lar da `_Benzerler`'e
  gitsin mi (Evet), normal klasörüne mi (Hayır), yoksa plan hiç oluşturulmasın mı (İptal).
- Benzerler şeridinde RAW eşi olan karelerin köşesinde **RAW** rozeti.
- Özette ve komut satırında "RAW+JPG eşi" sayısı; komut satırı adı eşinden ayrılan eş varsa sayıyor.
- **Bulanık ve karanlık kareler:** tarama her fotoğrafın netliğini (en net bölgelerine bakarak; arkası flu
  portre bulanık sayılmaz) ve karanlığını yerelde ölçüyor. Yeni seçenek "Bulanık / karanlık kareleri
  işaretle" (varsayılan açık). Ölçümler `%LOCALAPPDATA%\FotoDuzenleyici\kalite-onbellek.json`
  dosyasında saklanıyor; dosya taşınıp yeniden adlandırılsa da bulunuyor. Gerçek arşivde ilk ölçüm
  ~2 dakika, sonrakiler anında.
- Seri çekim gruplarında kareler netliğe göre kıyaslanıyor: en net kare **◎**, en netin yarısının
  altında kalan kareler **BULANIK** rozeti alıyor; kareler birbirine çok yakınsa işaret konmuyor.
  Karşılaştırma penceresinde her karenin başlığında netlik yüzdesi ("3 · Netlik %42").
- **Bulanıkları ayıkla** düğmesi: seri çekimlerde yalnız BULANIK rozetli kareleri ayıklar; en net
  kareye, incelenmiş gruplara ve en net karesini elle ayıkladığın gruplara dokunmaz. "Önerileri uygula"
  seri çekimlere eskisi gibi dokunmuyor.
- **Kusurlu** sekmesi: Benzerler dışında kalan, tek başına bulanık ya da çok karanlık kareler
  ("Bulanıklar" / "Karanlıklar" süzgeci). Varsayılan olarak hepsi kalır; ayıklananlar Uygula'da
  `_Kusurlu\yyyy-MM` klasörüne gider (silinmez, Geri Al çalışır) ve sonraki taramalarda yerinde kalır.
  Çift tıklama kareyi tam ekran açar (yakınlaştırma, ← → sonraki). Eşikler gerçek arşivde
  örneklere bakılarak seçildi: netlik 25'in altı, parlaklık 30'un altında ve piksellerin %60'tan
  fazlası karanlık.
- Plan'daki RAW sorusu artık Benzerler'de ve Kusurlu'da ayıklanan kareleri birlikte soruyor; RAW,
  JPG'sinin gittiği klasöre gidiyor.
- Komut satırına `--quality`: ölçüm, en düşük netlikli kareler, bulanık / karanlık sayıları;
  `--csv` ile `…-kalite.csv` (tüm ölçümler) ve `…-kusurlu.csv`.
- **Plan önizlemesi:** Plan sekmesinin sağında önizleme paneli. Satıra tıklayınca (ya da ok tuşlarıyla
  gezinince) küçük resim ve dosyanın bilgisi: boyut, çözünürlük, tarih, kamera, nereye gideceği, kopyanın
  korunan dosyası, netlik / parlaklık, RAW+JPG eşi. Windows'un açamadığı RAW yerine JPG eşi gösteriliyor;
  video ve PDF için resim yok. Çift tıklama dosyayı Windows'un varsayılan uygulamasında açıyor. Panel
  genişliği sürüklenerek ayarlanıyor.
- Plan tablosundaki "Eylem" sütunu Türkçe: Taşı / Kopya / Yerinde / Benzer / Kusurlu.
- **Yinelenenler ekranı:** düz tablo yerine grup kartları. Her grupta tek küçük resim (içerik bayt bayt
  aynı), boyut, konum sayısı ve boşa giden alan; sağda her konum bir satır. Kalacak konum radyo
  düğmesiyle seçiliyor, ötekiler Uygula'da `_Tekrarlar`'a gidiyor. Gruplar en çok yer kazandırandan
  başlıyor; üstte "N grup · N kopya · X GB kazanılacak" özeti ve "Önerilere dön" düğmesi. Düzenli
  klasördeki kopyalar "düzenli" etiketi taşıyor; satıra çift tıklama dosyayı açıyor. Elle seçimler
  yalnız o tarama boyunca tutuluyor.

### Düzeltildi
- Yinelenenler sekmesi "Korunan" diye en eski dosyayı gösteriyordu, oysa Plan düzenli klasördeki
  kopyayı tutuyordu. Artık ikisi aynı kuralı kullanıyor; Plan'a basınca öneriler güncel hedef klasöre
  göre yenileniyor.
- Eşin bir dosyası isim çakışması yüzünden tarih ya da `(2)` alınca diğeri eski adında kalıyordu;
  artık ikisi aynı adı alıyor ("RAW ayrı klasör" açıkken de). Saniye farkıyla ay sınırına düşen
  eşler de ayrı aylara bölünmüyor.

### Değişti
- Birebir kopyalar eşten bağımsız: `_Tekrarlar`'a giden bir JPG'nin RAW'ı kendi yerine gidiyor
  (RAW'ın kendisi kopya değilse).

## [0.1.5] - 2026-11-04

### Eklendi
- Benzerler sekmesi artık **küçük resimli şerit**: her grup bir sıra kart. Karta tıklamak
  Kalsın ↔ Ayıkla arasında geçiş yapar; kalan kare yeşil çerçeveli, ayıklanan soluk ve ✗ işaretli.
  Grubun son karesi ayıklanamaz.
- **Karşılaştırma penceresi:** bir karta çift tıklayınca (ya da grup seçiliyken Enter) grup
  tam ekran açılır, kareler yan yana büyük gösterilir. Tuşlar: 1–9 ya da tıklama Kalsın ↔ Ayıkla,
  Boşluk yalnız bu kalsın, Enter grubu incelendi yapıp sonrakine geçer, ← → gruplar arasında,
  Esc kapatır. Fare tekerleği ya da Z ile bütün kareler aynı noktaya birlikte yakınlaşır
  (netlik kıyası), 0 sıfırlar; yakınlaşınca tam çözünürlük yüklenir, sürükleyerek birlikte
  kaydırılır.
- Kararlar (kalsın / ayıkla, incelendi) uygulama kapanınca da hatırlanıyor:
  `%LOCALAPPDATA%\FotoDuzenleyici\benzer-kararlar.json`. Dosya kimliği yoldan bağımsız; dosya
  taşınıp yeniden adlandırılsa da karar bulunur. Gruba yeni kare eklenirse grup yeniden
  "incelenmedi" görünür, eski işaretler korunur.
- "Yalnız incelenmemişler" süzgeci ve "İncelenen: n / toplam" sayacı.

### Değişti
- Benzerler sekmesindeki satır listesi ve sağdaki tek önizleme paneli kaldırıldı; yerini şerit
  ve karşılaştırma penceresi aldı.

## [0.1.4] - 2026-11-04

### Eklendi
- "Muhtemelen aynı kare" sekmesi: adı ya da baytları farklı ama kamerası, modeli ve çekim anı
  aynı olan fotoğraflar (yeniden kaydedilmiş, dışa aktarılmış, başka yerden tekrar gelmiş)
  gruplanıyor. Saniye kesri ve gövde seri numarası farklıysa (seri çekim, iki gövde) gruplanmıyor;
  RAW + JPG eşleri ve videolar hiç gruplanmıyor.
- Gruplar otomatik taşınmıyor: her dosyanın "Kalsın" işareti var, işareti kaldırılan dosya
  Uygula'da `_Benzerler` klasörüne gidiyor (silinmiyor, Geri Al çalışıyor). ★ ile önerilen
  dosya en yüksek çözünürlüklü, eşitlikte orijinal (ilk yazılan) olanı; "Önerileri uygula"
  düğmesi tek tıkla yalnızca önerileri bırakıyor.
- Tarama artık fotoğrafların piksel boyutunu, saniye kesrini ve gövde seri numarasını da okuyor.
- Komut satırı aracı bu grupları raporluyor.
- **Benzer fotoğraflar:** görüntünün kendisine bakılarak (algısal iz) iki yeni grup türü:
  - *Küçültülmüş kopya* — WhatsApp, mesaj ya da yedekten gelen, EXIF'i silinmiş, küçültülmüş
    kopyalar. Önce 64 bitlik iz, sonra 16×16 küçük resim karşılaştırılır; alakasız ama sade
    görüntüler (gradyan, gökyüzü) kopya sanılmıyor.
  - *Seri çekim* — aynı kameranın 10 saniye içinde çektiği çok benzer kareler. Öneri yok;
    hangisinin kalacağını önizlemeye bakıp sen seçiyorsun, "Önerileri uygula" bunlara dokunmuyor.
- Sekmenin adı artık "Benzerler"; yeni Tür sütunu ve sağda seçili fotoğrafın önizlemesi
  (ok tuşlarıyla gezilir). EXIF'teki yön bilgisi uygulanıyor.
- Benzerlik izleri `%LOCALAPPDATA%\FotoDuzenleyici\benzerlik-onbellek.json` dosyasında
  saklanıyor (fotoğrafın kendisi değil); sonraki taramalar çok daha hızlı. Dosyalar taşınıp
  yeniden adlandırılsa da önbellek geçerli kalıyor.
- Tarama için **Durdur** düğmesi. Benzerlik adımında durdurulursa hesaplanan izler saklanıyor.
- "Benzer fotoğrafları da ara" seçeneği (varsayılan açık); komut satırında `--similar`.
- Tek renk ya da ayrıntısız görüntülerin (siyah kare, yumuşak gradyanlı gökyüzü) izi
  çıkarılmıyor; özette sayılıyor.
- Seri çekim kareleri hiçbir durumda ★ almıyor: aynı saniyede çekilmiş kareler (saniye kesri
  farklı) de, bir karenin kopyası üzerinden gruba bağlanan kareler de.

- Komut satırında `--similar` ile `--csv` birlikte verilince tüm benzer grupları ayrı bir
  `…-benzerler.csv` dosyasına yazılıyor (tür, grup, öneri, çözünürlük, çekim anı).

### Düzeltildi
- Saniye kesri yazmayan kameralarda (Fuji X-H2) aynı saniyede çekilmiş ardışık kareler
  (`DSCF8746` / `DSCF8747`) "aynı kare" ya da "küçültülmüş kopya" sanılıp ★ alıyordu;
  "Önerileri uygula" ayrı bir fotoğrafı `_Benzerler`'e taşıyacaktı. Kamera dosya numarası
  (aynı ön ek, farklı numara) artık ayrı kare sayılıyor; bu kareler ★'sız seri çekim olarak
  gösteriliyor. Gerçek arşivde 10 grup etkileniyordu.

### Değişti
- Core, komut satırı ve test projeleri `net8.0-windows` oldu (görüntü çözme için Windows'un
  kendi bileşeni WIC kullanılıyor; yeni paket yok).

## [0.1.3] - 2026-10-30

### Düzeltildi
- Video tarihleri artık yerel saate çevriliyor. Kameralar (Canon ve Fuji'de doğrulandı)
  video tarihini UTC yazıyor; bu yüzden akşam 21:00'den sonra çekilen videolar bir önceki güne,
  ay sonundaysa önceki aya düşüyordu.
- iPhone gibi cihazların saat dilimiyle birlikte yazdığı video tarihi varsa o kullanılıyor.
- Tarihi sonradan düzelen bir dosyanın adındaki eski tarih öneki yenisiyle değiştiriliyor;
  önceden `2023-03-20 2023-03-19 MVI_3028.MP4` gibi çift tarihli ad oluşuyordu.
- Planlayıcıdaki bozuk Türkçe karakterler düzeltildi; arayüzdeki "İsim çakışması: tarih
  eklendi" notu artık düzgün görünüyor.
- Uygula yarıda kesilince (elektrik, çökme) kalan izler artık sorun çıkarmıyor: hedefte kalan
  yarım `.kopya_tmp` dosyası temizleniyor, hedefe yerleşmiş ama günlüğe yazılamamış dosya
  yeniden kopyalanmadan tamamlanıyor ve Geri Al'a dahil oluyor.
- Günlüğün son satırı yarım kalmışsa Geri Al artık günlüğü okuyabiliyor.

### Eklendi
- Kesintiye dayanıklılık: Uygula başlarken planın tamamı günlüğe yazılıyor. İşlem yarıda
  kalırsa hedef klasör seçildiğinde veya Plan'a basıldığında "Yarım kalan işlem var, devam
  edilsin mi?" diye soruluyor; yeniden tarama ve hash olmadan kalan dosyalarla sürüyor.
  "Hayır" denirse kalan dosyalara dokunulmuyor ve bir daha sorulmuyor.
- Komut satırı aracına `--resume <günlük>` seçeneği; `--apply` yarım kalan işlem varsa uyarıyor.
- Uçtan uca entegrasyon testi: EXIF'li fotoğraflar, UTC tarihli video, birebir kopya ve aynı
  adlı farklı dosyalarla Tara → Plan → Uygula (kaynaklar silinerek) → tekrar çalıştır → Geri Al.
  Örnek dosyalar test sırasında üretiliyor; Geri Dönüşüm Kutusu yerine geçici klasör kullanılıyor.
- GitHub Actions: her gönderimde derleme ve test; `v*` etiketi gönderilince zip derlenip
  sürüm notuyla birlikte GitHub sürümüne ekleniyor.

## [0.1.2] - 2026-10-27

### Düzeltildi
- Düzenlenmiş bir klasör tekrar çalıştırıldığında artık hiçbir şey değişmiyor. Klasör yolu
  `C:/...` biçiminde verildiğinde uygulama kendi dosyalarını tanımıyor ve hepsine "(2)"
  eklemeye kalkıyordu.
- "Kaynak adını ekle" açıkken her çalıştırmada ad uzuyordu (`... Canon Canon`). Önceki turda
  eklenmiş kaynak adı artık tanınıyor.
- Birebir kopyalarda düzenli klasördeki dosya her zaman kalıyor; dışarıdan gelen eşi
  `_Tekrarlar`'a gidiyor. Önceden seçim dosya oluşturma tarihine göre yapılıyordu.

### Eklendi
- Düzenli klasöre elle eklenen yeni dosyalar, tekrar çalıştırıldığında diğerleriyle aynı
  düzende adlandırılıyor.
- Komut satırı aracına `--apply`, `--keep-source` ve `--undo <günlük>` seçenekleri.
- Tekrar çalıştırma, elle eklenen dosya ve kopya önceliği için testler.

## [0.1.1] - 2026-10-25

### Eklendi
- Uygulama simgesi (exe, pencere ve görev çubuğu).

## [0.1.0] - 2026-10-25

### Eklendi
- İlk sürüm: EXIF / video metadatasına göre tarama, `Yıl-Ay` klasörlerine planlama,
  SHA-256 ile birebir kopya tespiti, kopyala → doğrula → Geri Dönüşüm Kutusu ile güvenli
  taşıma, işlem günlüğü ve Geri Al, WPF arayüzü.

[Yayınlanmamış]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.7.0...HEAD
[0.7.0]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.6.0...v0.7.0
[0.6.0]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.5.0...v0.6.0
[0.5.0]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.4.0...v0.5.0
[0.4.0]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.1.6...v0.2.0
[0.1.6]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.1.5...v0.1.6
[0.1.5]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.1.4...v0.1.5
[0.1.4]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.1.3...v0.1.4
[0.1.3]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.1.2...v0.1.3
[0.1.2]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.1.1...v0.1.2
[0.1.1]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/compare/v0.1.0...v0.1.1
[0.1.0]: https://github.com/IsmailHakkiBasoglu/foto-duzenleyici/releases/tag/v0.1.0
