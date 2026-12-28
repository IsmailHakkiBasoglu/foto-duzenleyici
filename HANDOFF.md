# Devir notu

İşi devreden doldurur, devralan önce bunu okur. Kurallar: `AGENTS.md`.

## Şu an

Claude Code + Codex ortak çalışma düzeni kuruldu (2026-12-28). Branch `ajan-kurallari`, worktree
`../foto-duzenleyici-ajan-kurallari`. Push edilmedi, PR yok.

## Bitti

- Node, Codex CLI ve `codex@openai-codex` eklentisi kuruldu; Codex girişi ChatGPT hesabıyla, review gate kapalı.
- `AGENTS.md`, `CLAUDE.md`, `HANDOFF.md` yazıldı.
- Codex incelemesi yapıldı (tek bulgu, P2: `--apply` komut satırını salt okunur yapmıyor); `AGENTS.md` ve iki README
  düzeltildi. Düzeltmeden sonra yeniden inceletilmedi.

## Sıradaki adım

1. Kullanıcı onaylarsa `ajan-kurallari` push edilir ve PR açılır; birleştirme kullanıcının.
2. Birleşince `gelen-kutusu` branch'i güncel `main`'i alır, kurallar oraya da ulaşır.
3. `gelen-kutusu` işi sürer. Kodu ve tasarımı (`docs/superpowers/specs/2026-12-11-gelen-kutusu-design.md`) ana klasörde
   (`foto-duzenleyici`) **commit edilmemiş** duruyor: silinmemeli, üzerine yazılmamalı. Günlük / taşıma mantığına
   dokunuyorsa birleşmeden önce adversarial review'dan geçer.

## Açık sorular

- `/codex:review` Türkçe yazma kuralına uyuyor mu? Henüz denenmedi.
- Yerel `main`, `origin/main`'den bir commit geride; güncellenene kadar incelemede `--base origin/main` kullanılmalı.

## Son commit

`1f49e7d` Belgeler: README'de --apply'ın sınırı düzeltildi (bu notun commit'inden önceki)
