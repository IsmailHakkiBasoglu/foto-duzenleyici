# Kullanıcı test listesi

Yeni arayüzün (Avalonia) Windows ve Mac'te elle denenmesi gerekenler. Her madde iki sistemde ayrı işaretlenir:
`- [ ]` → `- [x]`. Tutmayan bir maddenin altına **Sorun:** satırı yazılır; düzeltilince silinir.

Liste bitince eski WPF arayüzü kaldırılır ve sürüm 0.8.0 olur (Aşama 4, `YOL_HARITASI.md`).
Karşılaştırma ölçüsü: aynı işlemi eski WPF sürümünde yapınca görülen. Mac'te sistemin sözcükleri ve kısayolları
kullanılır: Çöp Sepeti, Finder, ⌫ (Delete yerine), ⌃⌘F (F11 yerine), ⌘ (Ctrl yerine).

## Hazırlık

- Gerçek arşiv değil, bir **kopya klasör**. İçinde:
  - JPEG ve HEIC fotoğraflar
  - en az bir RAW + JPEG eşi (aynı ad, iki uzantı)
  - bir seri çekim: aynı makine, 2 saniye içinde 3 ya da daha çok kare
  - bir `.mp4` ve bir `.mov` video
  - bir bozuk dosya (örneğin adı `.jpg` olan bir metin dosyası)
- Bir harici disk (36–38 için). Mac'te NTFS biçimli bir disk de olursa 36 denenir.
- Windows: Setup.exe GitHub Actions'taki son `main` derlemesinin **Setup** yapıtında ya da yayın sayfasında.
- Mac: `./publish.sh` → `dist/mac/Foto Düzenleyici.app`, Uygulamalar'a kopyalanır.

## Kurulum

### K1. Kurulum
Windows: Setup.exe'yi çalıştır (SmartScreen çıkarsa "Ek bilgi" → "Yine de çalıştır"). Eski 0.7.0'ın üzerine kurulur.
Mac: uygulamayı Uygulamalar'dan aç.
Beklenen: yeni arayüz açılır; "Video oynatıcı hazırlanıyor..." adımı (Windows) takılmadan geçer.
- [ ] Windows
- [ ] Mac

### K2. Sağ tık ve komut satırı (Windows)
Bir klasöre sağ tıkla → "Foto Düzenleyici ile aç". Kurulumda "PATH'e ekle" de işaretlendiyse (varsayılan kapalı),
yeni bir komut isteminde `fotoduzenle --root <kopya klasör>` (`--apply` olmadan hiçbir dosya taşınmaz).
Beklenen: uygulama o klasörle açılır; komut satırı tarama özeti yazar.
- [ ] Windows

### K3. Zip sürümü (Windows)
Zip'i bir klasöre çıkar, `FotoDuzenleyici.exe`'yi çalıştır, bir video aç.
Beklenen: uygulama ve video çalışır (`libvlc` klasörü exe'nin yanında kalmalı).
- [ ] Windows

### K4. Kaldırma (Windows)
Ayarlar → Uygulamalar → Foto Düzenleyici → Kaldır.
Beklenen: kurulum klasörü tamamen silinir; fotoğraflara dokunulmaz.
- [ ] Windows

## Kabuk

### 1. Açılış
Uygulamayı aç.
Beklenen: ana ekran, son klasörler, üst çubukta Ana ekran ve Seçenekler.
- [ ] Windows
- [ ] Mac

### 2. Tema
Seçenekler → tema Açık / Koyu / Sistem. Uygulamayı kapatıp aç.
Beklenen: tema anında değişir, yeniden açınca hatırlanır.
- [ ] Windows
- [ ] Mac

### 3. Sistem teması
Tema "Sistem"deyken işletim sistemini koyu moda geçir, sonra açığa.
Beklenen: uygulama kendiliğinden izler.
- [ ] Windows
- [ ] Mac

### 4. Hatırlanan seçimler
Galeri / Tablo, Izgara / Takvim, Bilgi paneli seçimlerini değiştir; kapatıp aç.
Beklenen: son klasörler ve bütün seçimler yerinde.
- [ ] Windows
- [ ] Mac

## Düzenle

### 5. Klasör seç
Düzenle → Klasör seç.
Beklenen: sistemin klasör seçme penceresi açılır, seçilen yol ekranda görünür.
- [ ] Windows
- [ ] Mac

### 6. Tara
Tara; bir kez yarıda Durdur, sonra baştan sonuna tara.
Beklenen: ilerleme çubuğu, Durdur çalışır, sonunda özet.
- [ ] Windows
- [ ] Mac

### 7. Yinelenenler
İnceleme → Yinelenenler. Korunacak konumu değiştir; bir dosyaya çift tıkla.
Beklenen: seçim kalır; çift tık dosyayı açar.
- [ ] Windows
- [ ] Mac

### 8. Benzerler
İnceleme → Benzerler; bir grupta Enter. Karşılaştırmada 1–9, Space, ← →, Z, 0, Esc.
Beklenen: karşılaştırma penceresi açılır, bütün kısayollar çalışır, Esc kapatır.
- [ ] Windows
- [ ] Mac

### 9. Kusurlu ve Hatalar
İnceleme → Kusurlu: bir kareye tıkla, bir kareye çift tıkla. Hatalar sekmesine bak.
Beklenen: tıklama kararı değiştirir, çift tık karşılaştırmayı açar; bozuk dosya Hatalar'da.
- [ ] Windows
- [ ] Mac

### 10. Uygula
Onay → Uygula.
Beklenen: ilerleme, sonra Bitti; klasörde `_Gunluk` altında günlük dosyası.
- [ ] Windows
- [ ] Mac

### 11. Geri Al
Geri Al → az önceki günlüğü seç.
Beklenen: dosyalar eski yerlerine döner.
- [ ] Windows
- [ ] Mac

## Temizle ve Yedekle

### 12. Temizle
Temizle: tara, gözden geçir, Geri Dönüşüm Kutusu'na (Mac: Çöp Sepeti) at. Bir dosyayı oradan geri koy.
Beklenen: dosyalar çöp kutusunda; geri konan dosya eski yerinde.
- [ ] Windows
- [ ] Mac

### 13. Yedekle
Arşiv ve yedek klasörü seç, özete bak, başlat, sonra doğrula.
Beklenen: özette gereken ve boş yer; yedek biter, doğrulama hatasız.
- [ ] Windows
- [ ] Mac

## Zaman çizelgesi

### 14. Galeri
Büyük bir klasörü (10.000+ dosya) aç, galeride hızlıca kaydır.
Beklenen: aylar yeniden eskiye; küçük resimler kaydırırken gelir; takılma yok.
- [ ] Windows
- [ ] Mac

### 15. Zaman çubuğu
Sağdaki çubuğu sürükle, bir yere tıkla.
Beklenen: "Ekim 2026" gibi bir balon, yıl etiketleri; galeri o aya gider.
- [ ] Windows
- [ ] Mac

### 16. Galeri ↔ Tablo
Tablo'ya geç, sayılara bak; kapatıp aç.
Beklenen: seçim hatırlanır; sayılar galeridekiyle aynı.
- [ ] Windows
- [ ] Mac

### 17. Seriler
"Serileri topla"yı aç, kapat.
Beklenen: açıkken seri karosunda "×12" gibi rozet; kapalıyken seri karelerinde sarı işaret.
- [ ] Windows
- [ ] Mac

### 18. Video küçük resimleri
Videolu bir ayı galeride göster.
Beklenen: videoların küçük resimleri görünür.
- [ ] Windows
- [x] Mac

## Ay görünümü

### 19. Aya girme
Bir ayda Ayıkla ▶; Izgara / Takvim arasında geç; takvimde bir güne tıkla.
Beklenen: ızgara o güne kayar.
- [ ] Windows
- [ ] Mac

### 20. Kısayollar
Bir karo seçiliyken Delete (Mac: ⌫), Enter, Esc.
Beklenen: Delete işaretler; Enter Ayıkla'yı açar; Esc zaman çizelgesine döner.
- [ ] Windows
- [ ] Mac

### 21. Klasörde aç
⋯ → "Gezgin'de aç" (Mac: "Finder'da aç"). Birden çok klasöre dağılmış bir ayda da dene.
Beklenen: klasör açılır; çok klasörlü ayda alt menü çıkar.
- [ ] Windows
- [ ] Mac

### 22. Atma
Birkaç dosya işaretle; alt şeride bak; Gözden geçir → çöp kutusuna at.
Beklenen: "N dosya · X MB işaretli"; dosyalar çöp kutusunda; atılamayanlar `_Ayiklananlar`'da.
- [ ] Windows
- [ ] Mac

## Görüntüleyici

### 23. Gezinme
← → Home End; seri karesinde ↑ ↓; seri şeridindeki bir kareye tıkla.
Beklenen: hepsi doğru kareye gider.
- [ ] Windows
- [ ] Mac

### 24. Yakınlaştırma
Fare tekerleğiyle yakınlaş, sürükle, çift tıkla, 0'a bas.
Beklenen: fare altındaki nokta yerinde kalır; yakınken sürüklenir; çift tık / 0 sığdırır; görüntü netleşir.
- [ ] Windows
- [ ] Mac

### 25. Ayıkla'da sürükleme
Ayıkla'da kareyi sola, sonra başka bir kareyi sağa sürükle.
Beklenen: sola = atılsın, sağa = kalsın.
- [ ] Windows
- [ ] Mac

### 26. İşaretleme
Delete (Mac: ⌫).
Beklenen: kare işaretlenir, sonrakine geçer; "Atılacak · geri almak için …" bandı.
- [ ] Windows
- [ ] Mac

### 27. Döndürme
R, Shift+R, M; sonra Geri Al.
Beklenen: kayıpsız döner / aynalanır; küçük resim yenilenir; Geri Al eski hâline koyar.
- [ ] Windows
- [ ] Mac

### 28. Bilgi paneli
I'ya bas. GPS'li bir karede "Haritada aç"; klasör adına tıkla.
Beklenen: çekim, makine, objektif, GPS; harita açılır; dosya Gezgin / Finder'da seçili.
- [ ] Windows
- [ ] Mac

### 29. RAW eşi
RAW + JPEG eşli karede Space; "RAW'ı tut".
Beklenen: JPG ↔ RAW geçişi; RAW tutulur.
- [ ] Windows
- [ ] Mac

### 30. Tam ekran
F11 (Mac: ⌃⌘F) ya da ⛶; sonra Esc, bir Esc daha.
Beklenen: ilk Esc tam ekrandan çıkar, ikincisi görüntüleyiciden.
- [ ] Windows
- [ ] Mac

### 31. Galeriden açma
Galeriden bir kare aç, birkaç işaret koy, kapat.
Beklenen: Gözden geçir açılır; Esc ile geri dönülür.
- [ ] Windows
- [ ] Mac

## Video

### 32. Oynatma
Bir video aç; Space ve ▶; sarma çubuğu, ses, sessiz.
Beklenen: ilk kare görünür, kendiliğinden oynamaz; hepsi çalışır, süre doğru.
- [ ] Windows
- [x] Mac

### 33. Sona gelme
Videoyu sonuna kadar oynat, yeniden oynat.
Beklenen: başa döner, yeniden oynar.
- [ ] Windows
- [x] Mac

### 34. Oynatılamayan video
Bozuk bir video (örneğin adı `.mp4` olan bir metin dosyası) aç.
Beklenen: "Bu video burada oynatılamıyor" ve "Varsayılan uygulamayla aç". (Otomatik testi var.)
- [ ] Windows
- [ ] Mac

### 35. Videodan çıkma
Video oynarken sonraki fotoğrafa geç; sonra o videoyu silmeyi dene.
Beklenen: ses ve oynatma durur; dosya silinebilir.
- [ ] Windows
- [x] Mac

## Kart içe aktarma

### 41. Kart takılınca bant
Uygulama açıkken makinenin SD kartını tak. Sonra × ile kapat, kartı çıkarıp yeniden tak.
Beklenen: birkaç saniye içinde üstte "<kart adı> takıldı · İçe aktar"; × kapatır; yeniden takınca yine çıkar.
USB bellek ya da arşiv diski takınca çıkmaz (kökünde `DCIM` yok).
- [ ] Windows
- [ ] Mac

### 42. İçe aktar
Bantta İçe aktar → Tara → Onay → Uygula. Aynı kartla bir kez daha İçe aktar → Tara.
Beklenen: kaynak kart, arşiv son kullanılan; onayda "kaynağı çöp kutusuna at" kapalı; dosyalar arşive kopyalanır,
kart olduğu gibi kalır. İkinci taramada aynı dosyalar arşivde kopya sayılır, yeniden kopyalanmaz.
- [ ] Windows
- [ ] Mac

## Gelen kutusu

### 43. Kurma ve yerleştirme
Ana ekran → Gelen kutusu yap… → boş bir deneme klasörü seç, onayla. İçine birkaç fotoğraf ve bir video kopyala.
Beklenen: 10–20 saniye içinde bant "Gelen kutusundan … dosya arşive yerleşti"; dosyalar tarih klasörlerinde, gelen kutusu
boş, asılları çöp kutusunda. Aynı fotoğrafı yeniden koyunca `_Tekrarlar`'a gider.
- [ ] Windows
- [ ] Mac

### 44. Geri al ve kapatma
Banttaki Geri al'a bas. Sonra gelen kutusunu yeniden kur, arşiv klasörünün adını geçici olarak değiştirip yeni dosya koy.
Beklenen: dosyalar gelen kutusuna döner ve orada kalır, gelen kutusu kapanır. Arşiv yokken "arşiv bulunamadı" denir, yeni
klasör yaratılmaz; adı geri verilince dosya yerleşir.
- [ ] Windows
- [ ] Mac

## Diskler ve iki makine

### 36. Yazılamayan disk (Mac)
NTFS biçimli diskte Düzenle, Temizle, Ayıkla ve döndürmeyi dene; döndür düğmesinin ipucuna bak.
Beklenen: işlem başlamadan "Bu diske bu bilgisayardan yazılamıyor"; ipucu da bunu söyler.
- [ ] Mac

### 37. Düzenle → öbür makinede Geri Al
Harici diskte bir makinede Düzenle → Uygula; diski öbür makineye tak, Geri Al.
Beklenen: geri alınır (gerekirse "Bu klasör bu bilgisayarda nerede?" sorulur).
- [ ] Windows'ta yap, Mac'te geri al
- [ ] Mac'te yap, Windows'ta geri al

### 38. Döndür → öbür makinede Geri Al
Harici diskte bir makinede bir kareyi döndür; öbüründe Geri Al.
Beklenen: kare eski hâline döner.
- [ ] Windows'ta yap, Mac'te geri al
- [ ] Mac'te yap, Windows'ta geri al

## Görünüm

### 39. Keskinlik
Yüksek çözünürlüklü (Retina / yüksek DPI) ekranda bütün ekranlara bak.
Beklenen: yazılar keskin; küçük resimler net (Mac 2× ekranda biraz yumuşak olabilir, bilinen).
- [ ] Windows
- [ ] Mac

### 40. Türkçe karakterler
Bütün ekranlarda ç ğ ı İ ö ş ü; Türkçe adlı bir klasörle de dene.
Beklenen: her yerde doğru.
- [ ] Windows
- [ ] Mac
