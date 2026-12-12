# Gemini CLI kurulumu

Kurallar tek yerde: **`AGENTS.md`**. Gemini CLI onu `settings.json` → `context.fileName` ile
doğrudan okur; `GEMINI.md` kopyası tutulmaz (kopyalar ayrışır).

- `commands/*.toml` — süreç komutları (`/new-feature`, `/analyze`, `/plan`, `/build`, `/review`,
  `/verify`, …). `.claude/commands/*.md`'den üretilir; biri değişince diğeri de güncellenir.
- Gemini'de salt okunur inceleme alt ajanı yoktur: REVIEW ve plan denetimi **yeni bir Gemini
  oturumunda** yapılır (AGENTS.md, değişmez kural 3; `adapters/generic/README.md`).
- Claude Code'daki izin listesi ve kancaların (`.claude/settings.json`, `.claude/hooks/`) Gemini'de
  karşılığı kurulmadı: `git push --force`, `git reset --hard`, `rm -rf` gibi komutları onaylamadan
  çalıştırma. Doğrulama sözleşmesi araçtan bağımsızdır: `./scripts/check`, `./scripts/doctor`.
