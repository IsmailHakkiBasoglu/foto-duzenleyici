# Devir notu

İşi devreden doldurur, devralan önce bunu okur. Kurallar: `AGENTS.md`.

## Şu an (2026-12-28)

- `ajan-kurallari` (worktree `../foto-duzenleyici-ajan-kurallari`): ortak kurallar. Push edilmedi, PR yok.
- `gelen-kutusu` (ana klasör `foto-duzenleyici`): gelen kutusu özelliği commit edildi. Push edilmedi, PR yok.

## Bitti

- Gelen kutusu: kod, testler, README, CHANGELOG, yol haritası, `TEST_LISTESI.md` 43–44.
- Codex incelemesi birkaç tur sürdü; bulunan P0/P1'ler düzeltildi. `Executor` da değişti: geçici dosya adı günlükte (`Temp`),
  kopyalanırken değişen kaynak çöpe gitmez, çökmede yarım kalan satır Geri Al ile döner, `Unverified` durumu.
- Bütün projenin ilk değerlendirmesi yapıldı (Codex: kod ve mimari; Claude: tasarım ve ürün). Uygulanmadı.

## Sıradaki adım

1. `gelen-kutusu` için Codex'in son kararı (`git diff main...gelen-kutusu`): son commit'in incelemesi bitmemişti.
2. Kullanıcı onaylarsa iki dal push edilir, PR açılır; birleştirme kullanıcının. Windows testi CI'da ilk kez koşacak.
3. Değerlendirme bulguları, kullanıcının seçtiği sırayla. Kodda doğrulanan veri güvenliği maddeleri:
   - Yedekleme, yedekteki `_Gecici` klasöründe duran kullanıcı dosyasını siler (`ArchiveBackup.CleanLeftovers`).
   - Döndürmenin kurtarma yolu `<ad>.fd-geri` dosyasının üzerine yazar; döndürme günlüğe sonradan yazılır.
   - `--csv` var olan dosyanın üzerine sormadan yazar (`Cli/Program.cs`).
   - Ayıkla, gözden geçirmeden sonra değişen dosyayı denetlemeden çöpe gönderir (`Discarder`).
   - `--undo` / `--resume` bulunamayan kökte de 0 döner.

## Açık sorular

- Gelen kutusu PDF almaz ve Geri Al onu kapatır: Claude'un kararları, kullanıcı henüz onaylamadı.
- WPF kaldırılmadan önce `app.ico` ortak bir yere taşınmalı (Desktop ve kurucu onu kullanıyor).
