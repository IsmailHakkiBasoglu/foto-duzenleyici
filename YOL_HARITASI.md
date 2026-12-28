# Yol Haritası

Hedef: Foto Düzenleyici'yi tek seferlik bir taşıma aracından, tamamen bilgisayarda çalışan
kişisel bir **fotoğraf arşivi yöneticisine** dönüştürmek. Hiçbir fotoğraf dışarı gönderilmez.

Temel ilke: arayüzü güzelleştirmeden önce dosyaların asla kaybolmayacağından emin olmak.

Durum işaretleri: ✅ bitti · 🔄 sürüyor · ⬜ planlandı

## Aşama 1 — Güvenilirlik

- ✅ Uygula ve Geri Al'ı gerçek veride uçtan uca denemek (0.1.2)
- ✅ Tekrar çalıştırmaya uygun yapı: düzenli klasör tekrar işlenince hiçbir şey değişmez,
  elle eklenen dosyalar aynı düzende adlandırılır (0.1.2)
- ✅ Videolarda saat dilimi düzeltmesi (QuickTime tarihleri UTC tutar) (0.1.3)
- ✅ GitHub Actions: her gönderimde derleme ve test, sürüm etiketinde zip'i otomatik yayınlama (0.1.3)
- ✅ Kesintiye dayanıklılık: işlem yarıda kalırsa günlükten kaldığı yerden devam (0.1.3)
- ✅ Uygula / Geri Al için örnek dosyalarla otomatik entegrasyon testi (0.1.3)

## Aşama 2 — Akıllı ayıklama

- ✅ **Aynı EXIF parmak izi:** adı farklı ama kamera ve çekim anı aynı olan dosyaları
  "büyük olasılıkla aynı kare" olarak gruplamak (çözünürlük farklı olabilir: dışa aktarılmış kopyalar) (0.1.4)
- ✅ **Benzer fotoğraflar (algısal hash):** WhatsApp'ın küçülttüğü kopyalar ve seri çekimler (0.1.4)
- ✅ Bu gruplar otomatik taşınmaz; yan yana gösterilir, hangisinin kalacağını kullanıcı seçer
  (küçük resimli şerit, tam ekran karşılaştırma, kararlar kalıcı) (0.1.5)
- ✅ RAW + JPG eşlerini birlikte taşımak: adlar hep eş; Benzerler'de ayıklanan karenin RAW'ı
  Plan'da sorulur; kopyalar bağımsız (0.1.6)
- ✅ Bulanık veya çok karanlık kareleri işaretlemek (yerel hesaplama): seri çekimde en net / bulanık,
  arşiv genelinde Kusurlu sekmesi ve `_Kusurlu` klasörü (0.1.6)

## Şimdiki öncelik — Windows + macOS

Uygulama hem Windows'ta hem Mac'te (Apple Silicon) çalışacak; aynı arşiv iki makinede de açılabilecek.
Geçiş boyunca Windows sürümü her adımda kullanılabilir kalır; WPF'e yeni özellik eklenmez.
Tasarım: `docs/superpowers/specs/2026-12-01-windows-mac-design.md`

- ✅ .NET 10 ve iki sistemli CI (Windows + macOS) (Aşama 0)
- ✅ Windows'tan bağımsız çekirdek (Aşama 1): SkiaSharp, HEIC / TIFF ve bütün yaygın RAW biçimleri (LibRaw) iki sistemde
  aynı sonuçla; Geri Dönüşüm Kutusu / Çöp Sepeti, Gezgin / Finder; testler Mac'te de koşar
- ✅ Taşınabilir arşiv (Aşama 2): günlükler köke göre göreli yol tutar; bir makinede yapılan işlem öbüründe geri alınır
  ya da sürer; yazılamayan disk (Mac'te NTFS) işlem başlamadan bildirilir
- ✅ Avalonia arayüzü (Aşama 3): bütün ekranlar iki sistemde; video LibVLCSharp. Eşitlik listesi
  `docs/superpowers/plans/2026-12-02-windows-mac-3-esitlik.md`
- 🔄 Dağıtım (Aşama 4): ✅ Mac'te `.app` (`publish.sh`); ✅ Windows'ta Setup.exe ve zip yeni arayüzü kurar; ⬜ eşitlik listesi
  (`TEST_LISTESI.md`) bitince WPF kaldırılır

## Aşama 3 — Görsel arayüz

- ✅ Plan tablosunun yanında küçük resim önizleme (0.1.6)
- ✅ Kopya ve benzer grupları yan yana karşılaştırma ekranı (benzerler 0.1.5; Yinelenenler
  grup kartları ve korunacak konumu seçme, 0.1.6)
- ✅ Ay ay zaman çizelgesi: yıl × ay tablosu, ay başına sayı ve boyut; klasör adlarından ya da çekim
  tarihinden sayım (0.7.0)
- ✅ Zaman çizelgesinde aya girme: dolu bir aya tıklayınca ay görünümü (Izgara / Takvim), **Ayıkla** ile tek tek
  hızlı işaretleme (Delete, sürükleme, RAW'ı tut), **Gözden geçir** ve Geri Dönüşüm Kutusu'na atma (alamadığı
  dosyalar `_Ayiklananlar`'a). Tasarım: `docs/superpowers/specs/2026-11-18-ay-gorunumu-ayikla-design.md`
  (0.7.0)
- 🔄 **Fotoğraflar uygulaması yerine:** tam ekran görüntüleyici, yakınlaştırma, video oynatma, döndürme,
  klasörler arasında gezinme; Gezgin'e gitmeden taşıma / yeniden adlandırma. Kullanıcı hedefi (2026-11-18);
  ay görünümündeki Ayıkla ekranı ilk parçası. 🔄 1. parça: sürekli galeri, zaman çubuğu, oturum kataloğu,
  video küçük resimleri (tasarım `docs/superpowers/specs/2026-11-20-surekli-galeri-design.md`). Kalanlar Avalonia'da sürer
  (galeri, ay görünümü ve görüntüleyici Avalonia'da da var). ✅ 2. parça
  (sürüm yok): görüntüleyici, bilgi paneli + Haritada aç, video oynatma, seri çekim yığınları, JPEG yön etiketiyle kayıpsız döndürme / aynalama + Geri Al (tasarım
  `docs/superpowers/specs/2026-11-29-goruntuleyici-design.md`).
- 🔄 Koyu tema, modern görünüm (WPF-UI / Fluent): 1. parça kabuk + Düzenle akışı (0.2.0); 2. parça
  inceleme ekranları (Yinelenenler, Benzerler, Kusurlu, 0.3.0); Temizle ekranı (0.4.0); Yedekle ekranı (0.5.0); kalanlar Avalonia'da sürer
  (Avalonia'da Fluent tema, açık / koyu sistemle birlikte; bütün ekranlar taşındı)

- ✅ Setup.exe: Türkçe/İngilizce kurulum, sağ tık "Foto Düzenleyici ile aç", komut satırı PATH'e
  (0.6.0)

## Aşama 4 — Otomatik içe aktarma ve yedek

- 🔄 SD kart veya telefon takılınca "içe aktar": ✅ disk olarak bağlanan kart ve makineler (uygulama açıkken bant,
  İçe aktar → kaynağı kart olan Düzenle; tasarım `docs/superpowers/specs/2026-12-09-kart-ice-aktar-design.md`);
  ⬜ telefonlar (Windows'ta MTP, Mac'te ImageCaptureCore: disk olarak görünmezler)
- ✅ Gelen kutusu klasörünü izleyip yeni dosyaları otomatik yerleştirme (uygulama açıkken; tasarım
  `docs/superpowers/specs/2026-12-11-gelen-kutusu-design.md`)
- ✅ Arşivi ikinci bir diske yedekleme ve yedeği hash ile doğrulama (çekirdek, komut satırı ve yeni
  arayüzde Yedekle ekranı, 0.5.0)
- ✅ **Temizle:** bir klasördeki kopya, benzer ve kusurlu kareleri tarih klasörüne taşımadan, yerinde
  `_Ayiklananlar`'a ayıklama (çekirdek, komut satırı ve yeni arayüzde ekranı)

## Aşama 5 — Arşiv kütüphanesi (uzun vade)

- ⬜ İsteğe bağlı katalog dosyası (hash → ad): kullanıcı dosyayı elle yeniden adlandırsa
  bile tanınır
- ⬜ Küçük bir SQLite veritabanıyla tarih, kamera, konum ve etikete göre arama
- ⬜ GPS bilgisinden harita görünümü
- ⬜ Yerel yapay zekâ ile yüz gruplama ve içerik etiketleri ("deniz", "doğum günü")

## Bilinen veri notları

- `18.10.2026 CANON 250D` klasörü, düzenlenmiş `100CANON_DUZENLI` ile birebir aynı
  içerikte (~28,7 GB). Bir sonraki çalıştırmada `_Tekrarlar`'a ayrılması beklenir.
- 258 videonun yalnızca biri (`MVI_3028`, iki kopyası var) UTC düzeltmesinden etkileniyor:
  19 Mart olarak adlandırılmış, gerçek çekim 20 Mart 00:45. Ay değiştiren video yok.
