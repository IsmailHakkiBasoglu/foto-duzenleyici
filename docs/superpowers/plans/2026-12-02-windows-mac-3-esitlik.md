# Aşama 3 eşitlik listesi: Avalonia arayüzü, Windows ve Mac

> **İşaretler artık kök dizindeki `TEST_LISTESI.md`'de tutulur** (kurulum maddeleriyle birlikte, adım adım).
> Aşağıdaki tablo ilk hâliyle kalır.

Yeni arayüz (`dotnet run --project FotoDuzenleyici.Desktop -c Release`) iki sistemde elle denenir. Her satır
**Windows** ve **Mac** sütununda işaretlenir. Bir madde tutmazsa bu dalda kapanır, sonra Aşama 4 (dağıtım) başlar.
Karşılaştırma ölçüsü: aynı işlemi WPF sürümünde yapınca görülen (Mac'te sistemin sözcükleri ve kısayolları dışında).

Hazırlık: deneme için bir kopya arşiv (gerçek arşiv değil), içinde JPEG, HEIC, en az bir RAW + JPEG eşi, bir seri çekim
(aynı makine, 2 sn içinde 3+ kare), bir `.mp4` / `.mov` video, bir bozuk dosya. Bir de harici disk (Mac'te NTFS biçimli
olanı yazılamayan disk denemesi için).

| # | Madde | Windows | Mac |
|---|-------|:-------:|:---:|
| **Kabuk** ||||
| 1 | Açılış: ana ekran, son klasörler, üst çubuk (Ana ekran, Seçenekler) | ⬜ | ⬜ |
| 2 | Seçenekler: tema Açık / Koyu / Sistem anında değişir, yeniden açınca hatırlanır | ⬜ | ⬜ |
| 3 | Sistem koyu moduna geçince "Sistem" teması izler | ⬜ | ⬜ |
| 4 | Son klasörler ve görünüm seçimleri (Galeri / Tablo, Izgara / Takvim, Bilgi paneli) yeniden açınca hatırlanır | ⬜ | ⬜ |
| **Düzenle** ||||
| 5 | Klasör seç: sistemin klasör seçme penceresi açılır, seçilen yol görünür | ⬜ | ⬜ |
| 6 | Tara → ilerleme, Durdur, sonuç özeti | ⬜ | ⬜ |
| 7 | İnceleme: Yinelenenler (korunacak konum seçimi, çift tık açar) | ⬜ | ⬜ |
| 8 | İnceleme: Benzerler; Enter karşılaştırma penceresini açar; 1–9, Space, ← →, Z, 0, Esc | ⬜ | ⬜ |
| 9 | İnceleme: Kusurlu (tıklayınca karar değişir, çift tık karşılaştırma) ve Hatalar | ⬜ | ⬜ |
| 10 | Onay → Uygula → ilerleme → Bitti; günlük `_Gunluk` altında | ⬜ | ⬜ |
| 11 | Geri Al: günlüğü seç, geri alınır | ⬜ | ⬜ |
| **Temizle / Yedekle** ||||
| 12 | Temizle: tara, gözden geçir, **Geri Dönüşüm Kutusu** (Mac: **Çöp Sepeti**) — dosya oradan geri konabilir | ⬜ | ⬜ |
| 13 | Yedekle: arşiv + yedek seç, özet (gereken / boş yer), başlat, doğrula | ⬜ | ⬜ |
| **Zaman çizelgesi** ||||
| 14 | Galeri: aylar yeniden eskiye, küçük resimler kaydırırken gelir, takılma yok (10.000+ dosya) | ⬜ | ⬜ |
| 15 | Zaman çubuğu: sürükle / tıkla, "Ekim 2026" balonu, yıl etiketleri | ⬜ | ⬜ |
| 16 | Galeri ↔ Tablo seçimi hatırlanır; sayılar aynı | ⬜ | ⬜ |
| 17 | Serileri topla: "×12" rozeti; kapalıyken sarı işaret | ⬜ | ⬜ |
| 18 | Video küçük resimleri görünür (LibVLC) | ⬜ | ✅ |
| **Ay görünümü** ||||
| 19 | Ayıkla ▶ ile aya gir; Izgara / Takvim; takvimde güne tıkla → ızgarada o gün | ⬜ | ⬜ |
| 20 | Seçili karoda Delete (Mac: ⌫) işaretler; Enter Ayıkla'yı açar; Esc zaman çizelgesine döner | ⬜ | ⬜ |
| 21 | ⋯ → "Gezgin'de aç" (Mac: "Finder'da aç"); ay birden çok klasördeyse alt menü | ⬜ | ⬜ |
| 22 | Alt şerit: "N dosya · X MB işaretli"; Gözden geçir; çöp kutusuna at; atılamayanlar `_Ayiklananlar`'a | ⬜ | ⬜ |
| **Görüntüleyici** ||||
| 23 | ← → Home End; ↑ ↓ seri içinde; seri şeridine tıklama | ⬜ | ⬜ |
| 24 | Tekerlek yakınlaştırır (fare altındaki nokta yerinde kalır), yakınken sürükleme, çift tık / 0 sığdırır, netleşir | ⬜ | ⬜ |
| 25 | Ayıkla'da sola sürükle = atılsın, sağa = kalsın | ⬜ | ⬜ |
| 26 | Delete (Mac: ⌫) işaretler ve sonrakine geçer; "Atılacak · geri almak için …" bandı | ⬜ | ⬜ |
| 27 | R / Shift+R / M kayıpsız döndürür; küçük resim yenilenir; Geri Al döndürmeyi geri koyar | ⬜ | ⬜ |
| 28 | Bilgi paneli (I): çekim, makine, objektif, GPS → Haritada aç; klasöre tıklayınca Gezgin / Finder'da seçili | ⬜ | ⬜ |
| 29 | RAW eşi: Space JPG ↔ RAW, "RAW'ı tut" | ⬜ | ⬜ |
| 30 | Tam ekran: F11 (Mac: ⌃⌘F) ya da ⛶; Esc önce tam ekrandan çıkar | ⬜ | ⬜ |
| 31 | Galeriden açıldıysa kapatınca Gözden geçir; Esc ile geri dön | ⬜ | ⬜ |
| **Video** ||||
| 32 | İlk kare görünür, kendiliğinden oynamaz; Space / ▶ oynat-duraklat; sarma çubuğu, süre, ses, sessiz | ⬜ | ✅ |
| 33 | Sona gelince başa döner, yeniden oynatılabilir | ⬜ | ✅ |
| 34 | Oynatılamayan dosya: "Bu video burada oynatılamıyor" + Varsayılan uygulamayla aç | ⬜ | ⬜ |
| 35 | Videodan sonraki fotoğrafa geçince ses / oynatma durur, dosya bırakılır (silinebilir) | ⬜ | ✅ |
| **Diskler ve iki makine** ||||
| 36 | Yazılamayan disk (Mac'te NTFS): Düzenle, Temizle, Ayıkla, döndürme başlamadan "Bu diske bu bilgisayardan yazılamıyor"; döndür düğmesinin ipucu da bunu söyler | — | ⬜ |
| 37 | Harici diskte bir makinede Düzenle → öbür makinede Geri Al (gerekirse "Bu klasör bu bilgisayarda nerede?") | ⬜ | ⬜ |
| 38 | Harici diskte bir makinede döndür → öbüründe Geri Al | ⬜ | ⬜ |
| **Görünüm** ||||
| 39 | Retina / yüksek DPI: yazılar keskin; küçük resimler 256 px (Mac 2× ekranda biraz yumuşak olabilir, bilinen) | ⬜ | ⬜ |
| 40 | Türkçe karakterler (ç ğ ı İ ö ş ü) her ekranda doğru | ⬜ | ⬜ |

Notlar:
- Mac'te `./publish.sh` ile derlenen `Foto Düzenleyici.app` de denenebilir.
- 34 elle denenmedi; otomatik testi var (`Video_Unplayable_ShowsOpenDefault`).
- Windows'ta Setup.exe ve zip artık yeni arayüzü (Avalonia) kurar.
- Mac'te sistem sözcükleri: Çöp Sepeti, Finder; kısayollar: ⌫ (Delete yerine de), ⌃⌘F (F11 yerine de), ⌘ (Ctrl yerine).
