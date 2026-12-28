# Gelen kutusu klasörü — tasarım

Yol haritası Aşama 4: "Gelen kutusu klasörünü izleyip yeni dosyaları otomatik yerleştirme". Kullanıcı "sıradaki işe
geç" dedi; aşağıdaki seçimler benim kararım, işaretli.

## Amaç

Kullanıcı bir klasörü gelen kutusu yapar (indirilenler, telefonun eşitlendiği klasör, AirDrop klasörü). Uygulama
açıkken bu klasöre düşen fotoğraf ve videolar, kimse bir şeye basmadan arşivin tarih klasörlerine yerleşir. Motor
yenisi değildir: kaynağı gelen kutusu olan bir **Düzenle** işidir (tara, kopyaları tanı, kopyala-doğrula, kaynağı
Geri Dönüşüm Kutusu'na at, günlük, Geri Al); yalnız İnceleme ve Onayla ekranları atlanır.

## Kapsam

- Var: tek gelen kutusu, tek arşiv; Windows + Mac; uygulama açıkken.
- Yok: arka plan servisi / uygulama kapalıyken yerleştirme; birden çok gelen kutusu; benzer ve kusurlu kare ayıklaması
  (onlar kullanıcı kararı ister; Temizle ile sonra yapılır). *(benim kararım)*

## Güvenlik kararları

- **Onay bir kez, kurulurken alınır:** "Gelen kutusu yap…" klasörü ve arşivi sorar, ne olacağını yazan bir onay
  penceresi gösterir. Kapatmak tek tık. *(benim kararım)*
- **Yalnız gelen kutusundaki dosyalara dokunulur:** plan arşivi de tarar (kopyaları tanımak için) ama arşivde yeri
  yanlış olan dosyalar bu işte taşınmaz; uygulanan satırlar yalnız kaynağı gelen kutusunda olan Taşı / Kopya satırları.
  Kopyada arşivdeki dosya korunur (Düzenle'nin bugünkü kuralı), gelen kutusundaki `_Tekrarlar`'a gider.
- **Yarım dosya alınmaz:** her yoklamada gelen kutusunun medya listesi (yol, boyut, yazılma anı) alınır. İki ardışık
  yoklamada liste aynıysa ve en yeni dosya en az 10 sn önce yazıldıysa yerleştirilir. `.crdownload`, `.part` gibi
  inen dosyalar medya sayılmadığından beklenmez; adı değişince yeni dosya olarak görünür.
- **Aynı hata döngüye girmez:** iş bittikten sonra gelen kutusunda kalanların listesi saklanır; liste değişmedikçe
  yeniden denenmez (kilitli dosya, salt okunur arşiv).
- **Başka işle çakışmaz:** yalnız Ana ekran ya da Zaman çizelgesi açıkken çalışır. Yerleştirme sürerken Düzenle,
  Temizle, Yedekle, Geri Al ve kart içe aktarma başlamaz (hata şeridi "birazdan yeniden dene" der). Pencere kapatılırsa
  iş durdurulur, o anki dosya biter; günlük yarım kalırsa bugünkü "Devam et" yolu çalışır.
- Arşiv yazılamıyorsa (Mac'te NTFS) iş başlamadan şeritte bildirilir.
- **Geri alınan geri gelmez:** dosyaları gelen kutusuna döndüren her Geri Al, gelen kutusunu kapatır; yoksa birkaç saniye
  sonra yeniden yerleşirlerdi. *(benim kararım, 2026-12-28)*
- **Çöpe gönderilemeyen kaynak:** dosya arşive kopyalanır, gelen kutusu kapanır; yoksa her yeni dosyada kopya sayılıp
  `_Tekrarlar`'a bir daha düşerdi. *(benim kararım, 2026-12-28)*
- **Arşiv klasörü yoksa** (çıkarılmış disk) yaratılmaz, bir kez bildirilir; geri gelince sürer.
- **Yarıda kesilen iş:** gelen kutusu günlükleri `gelen-…` adını taşır; yarım kalanı sonraki yerleştirme üstlenir. Kullanıcının
  kendi yarım Düzenle işine ait dosyalara dokunulmaz, bildirilir.
- **Yalnız görülen dosya:** iki yoklamadan geçen liste `Place`'e verilir; sonradan gelen ya da değişen dosya sonraki
  yoklamaya kalır. Kopyalanırken değişen kaynak çöpe gitmez.
- **PDF alınmaz:** İndirilenler'deki belgeler sormadan taşınmasın. *(benim kararım, 2026-12-28; Codex incelemesi)*
- **Bağlantılar:** klasörler gerçek yollarıyla karşılaştırılır; arşive giden bir bağlantı gelen kutusu olamaz.
- Yerleştirme sürerken zaman çizelgesinde atma ve döndürme, atma sürerken de yerleştirme başlamaz. Bir onay penceresi
  açıkken yoklama iş başlatmaz.

## Arayüz

- **Ana ekran:** kartların altında "Gelen kutusu" paneli. Kapalıyken kısa açıklama ve "Gelen kutusu yap…"; açıkken
  "gelen kutusu → arşiv" ve "Kapat".
- **Bant:** iş sürerken "Gelen kutusu arşive yerleştiriliyor…"; bitince "Gelen kutusundan **12 dosya** arşive
  yerleşti · 3 kopya _Tekrarlar'a" + "Arşivi aç", "Geri al", ×. Geri al bugünkü Geri Al'ı o günlükle çalıştırır
  (günlük seçme penceresi açılmaz).
- **Yoklama (Desktop):** 5 sn'de bir, listeleme iş parçacığında (kart yoklamasıyla aynı kalıp).

## Parçalar

- Core `Inbox`: `Snapshot(folder)`, `Problem(inbox, archive)` (aynı ya da iç içe klasör), `Place(inbox, opt, recycle,
  now, ct)` → `InboxResult` (yerleşen, kopya, hatalı, günlük, hatalar).
- ViewModels `InboxWatcher`: "şimdi yerleştir mi" kararı (iki eş yoklama, 10 sn sessizlik, aynı kalan liste).
- `AppSettings.InboxFolder` / `InboxArchive`; `ShellViewModel` bant ve kurulum; `HomeViewModel` paneli.

## Bilinen bedel

Her yerleştirmede arşiv de taranır (kopyaları tanımak için); büyük arşivde dakikalar sürebilir. Gelen kutusu seyrek
dolduğundan şimdilik kabul; ileride oturum kataloğu ya da hash önbelleğiyle kısaltılır.

## Bitti sayılır

- Core testleri: yalnız gelen kutusu dosyaları taşınır, arşivdeki dağınık dosyaya dokunulmaz, arşivde olanın kopyası
  `_Tekrarlar`'a, gelen kutusu boşalır (çöpe), günlük Geri Al ile geri döner; `Problem` iç içe klasörleri yakalar;
  `Snapshot` medya dışını almaz.
- İzleyici testleri: tek yoklamada yerleştirmez, iki eş yoklamada yerleştirir, yeni yazılan dosyayı bekler, aynı kalan
  listeyi yeniden denemez, liste değişince yeniden dener.
- Kabuk testleri: kurulum ayarı yazar, akış açıkken yerleştirmez, bant metni, iş sürerken Düzenle açılmaz.
- `TEST_LISTESI.md`'ye elle deneme maddesi; README, CHANGELOG, yol haritası.
