# Devir notu

İşi devreden doldurur, devralan önce bunu okur. Kurallar: `AGENTS.md`.

## Şu an (2026-12-28)

- `ajan-kurallari` (worktree `../foto-duzenleyici-ajan-kurallari`): ortak kurallar. Push edildi, PR'ı açık.
- `gelen-kutusu` (ana klasör `foto-duzenleyici`): gelen kutusu özelliği commit edildi. Push edildi, PR'ı açık.
- `veri-guvenligi` (worktree `../foto-duzenleyici-veri-guvenligi`, `gelen-kutusu`nun üstünde): beş veri güvenliği
  düzeltmesi. Push edildi, PR'ı açık. `gelen-kutusu`ndan sonra birleşir.

## Bitti

- Gelen kutusu: kod, testler, README, CHANGELOG, yol haritası, `TEST_LISTESI.md` 43–44.
- Veri güvenliği: `_Gecici` temizliği, döndürme (önce günlük, yazılamazsa iptal satırı), `--csv` üzerine yazmaz, Ayıkla
  değişen dosyayı atmaz, `--undo` / `--resume` çıkış kodu.
- Codex birkaç tur inceledi; geçerli P0/P1'ler testleriyle düzeltildi. Bilerek kabul edilenler: kopyalanırken içeriği
  değişip boyutu ve tarihi aynı kalan dosya; yedeğin `_Gecici` klasöründe başka programın 32 haneli adlı `.part` dosyası.
- Bütün projenin ilk değerlendirmesi yapıldı (Codex: kod ve mimari; Claude: tasarım ve ürün).

## Sıradaki adım

1. Codex iki dala da "hazır" dedi (açık P0/P1 yok).
2. Üç PR da `main`'e açık; CI (Windows testi ilk kez) geçince kullanıcı birleştirir: önce `gelen-kutusu`, sonra
   `veri-guvenligi`. Squash ile birleşirse `veri-guvenligi` yeni `main`'in üstüne taşınır (yalnız kendi üç commit'i).
3. `main`'de önceden var olan: Temizle, korunan kopya plandan sonra aynı boyutta başka içerikle değişirse eşini yine
   ayıklar (`Executor.ProcessMove` yalnız boyuta bakar).
4. Değerlendirmenin kalanı: küçük arayüz düzeltmeleri, WPF'nin kaldırılması (`TEST_LISTESI.md` bitince), kalıcı katalog.

## Açık sorular

- Gelen kutusu PDF almaz ve Geri Al onu kapatır: Claude'un kararları, kullanıcı henüz onaylamadı.
- WPF kaldırılmadan önce `app.ico` ortak bir yere taşınmalı (Desktop ve kurucu onu kullanıyor).
