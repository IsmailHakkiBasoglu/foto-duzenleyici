# SD kart takılınca içe aktar — tasarım

Yol haritası Aşama 4: "SD kart veya telefon takılınca içe aktar penceresi". Kullanıcı soru turunu atladı
("doğrudan başla"); aşağıdaki seçimler benim kararım, işaretli.

## Amaç

Uygulama açıkken fotoğraf makinesi kartı (ya da diske benzeyen bir makine) takılınca, kullanıcı klasör seçmeden tek
tıkla kartı arşive aktarabilsin. Aktarma yeni bir motor değildir: kaynağı kart olan bir **Düzenle** akışıdır (tara,
kopyaları ayıkla, tarih klasörlerine kopyala-doğrula, günlük, Geri Al).

## Kapsam

- Var: disk olarak bağlanan kartlar ve makineler, Windows + Mac, uygulama açıkken.
- Yok (ayrı parça): iPhone / Android. İki sistemde de disk olarak görünmezler (Windows'ta MTP/WPD, Mac'te
  ImageCaptureCore); ayrı bir aygıt katmanı gerekir.
- Yok: arka planda çalışan servis, uygulama kapalıyken kendiliğinden açılma, otomatik (sormadan) aktarma.

## Yaklaşımlar

1. **Yoklama (seçilen):** 2 sn'de bir bağlı diskleri listele (`DriveInfo.GetDrives`), yeni bağlananlarda kökte `DCIM`
   var mı bak. İki sistemde aynı kod, yerel API yok. Bedeli: en çok 2 sn gecikme, her yoklamada disk listesi.
2. Sistem olayları (Windows `WM_DEVICECHANGE`, Mac `DiskArbitration`): anında, ama iki ayrı yerel katman ve P/Invoke.
   Gecikme kazancı bu iş için önemsiz.
3. Sistemin kendi "otomatik kullan" kaydı (Windows AutoPlay işleyicisi, Mac Görüntü Yakalama): uygulama kapalıyken de
   açılır, ama kurulum ve kayıt işi büyük; Mac'te disk olarak bağlanan kartta çalışmaz. Sonraya.

## Tasarım

- **Kart tanıma (Core, `CameraCards`):** bağlı, hazır, ağ olmayan disk; Mac'te yalnız `/Volumes/…`. Kökünde `DCIM`
  klasörü olan disk kart sayılır (DCF standardı; USB bellek ve arşiv diskleri karışmaz). Ad: disk etiketi, yoksa kök.
- **İzleme (ViewModels, `CardWatcher`):** son görülen kart listesiyle farkı alır. Yeni kart → bant; çıkarılan kart →
  bandı kalkar. × ile kapatılan kart, çıkarılıp yeniden takılana kadar bir daha sorulmaz. Uygulama açılırken takılı
  olan kart da sorulur. *(benim kararım)*
- **Bant (kabuk):** hata şeridi gibi pencerenin üstünde: "**NIKON D750** takıldı · İçe aktar · ×". Birden çok kart
  takılıysa en son takılan.
- **İçe aktar:** başka bir iş sürüyorsa ya da ay görünümünden çıkılmak istenmezse olmaz (öbür düğmelerle aynı kural).
  Düzenle akışı açılır: kaynak = kartın kökü (Sony videoları `PRIVATE` altında, yalnız `DCIM` yetmez), arşiv = son
  kullanılan. Onay ekranında "kaynağı Geri Dönüşüm Kutusu'na at" bu akışta **kapalı başlar**: kartı makine biçimlendirir,
  bilgisayarın karttan silmesi beklenmez. Kullanıcı açabilir. *(benim kararım)*
- **Zaten arşivde olanlar:** Düzenle bunu bugün de yapıyor (arşivdeki aynı dosya "kopya" sayılır, yeniden kopyalanmaz).
- **Yoklama (Desktop):** `DispatcherTimer` 2 sn; listeleme iş parçacığında, önceki bitmeden yenisi başlamaz.

## Bitti sayılır

- Core ve ViewModels testleri: kart tanıma (DCIM var/yok, Mac'te `/Volumes` dışı), izleyici farkı (yeni, çıkarılan,
  kapatılan, yeniden takılan), İçe aktar'ın akışı doğru kaynak / arşiv / kaynak-kapalı ile açması, iş sürerken açmaması.
- `TEST_LISTESI.md`'ye elle deneme maddesi; README, CHANGELOG, yol haritası.
