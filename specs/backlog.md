# Backlog — deferred findings

Findings triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7) — a human's, or `auto` by the Approvals rule (a Low/Info finding still reported after
fix-2 lands here with `Deferred by: auto`). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name, or auto>, <YYYY-MM-DD>, <why>
  A decision deferred at bootstrap (its REPORT) uses Source: bootstrap <YYYY-MM-DD>.
-->

- **B-1** — Tahakkuk (hak ediş) esası: hizmet şirketleri için gerçekleşme esası parametresi — Source: bootstrap 2026-12-12 — Severity: — — Recommendation: v1 yalnız nakit (domain B1); gerçekleşme hesabı tek noktada tutulduğu için ileride Scorecard'a eklenir; pilot geri bildirimi isterse spec açılır — Deferred by: human (bootstrap kapısı), 2026-12-12, v1 kapsamı nakit esası
- **B-2** — Ay kapanışı kilidi (geçmiş ayı düzeltmeye kapatma) — Source: bootstrap 2026-12-12 — Severity: — — Recommendation: v1 serbest + EventLog (domain B2); pilot geri bildirimine göre karar — Deferred by: human (bootstrap kapısı), 2026-12-12, pilot verisi bekleniyor
- **B-3** — Ek hedef metrikleri (yeni iş sayısı, marj, tahsilat oranı) — Source: bootstrap 2026-12-12 — Severity: — — Recommendation: v1 yalnız tahsil edilen gelir (domain B4); hedef modeli metrik alanını taşıdığı için şema değişikliği gerekmez — Deferred by: human (bootstrap kapısı), 2026-12-12, v1 kapsam dışı
- **B-4** — Fiyatlama modeli (kurum başı sabit mi, kullanıcı başı mı) — Source: bootstrap 2026-12-12 — Severity: — — Recommendation: satış kararı; v1'de faturalama/abonelik kodu yok, pilot ücretsiz veya elle yönetilir — Deferred by: human (bootstrap kapısı), 2026-12-12, mimariyi etkilemiyor
- **B-5** — KDV dahil (brüt) gösterim tercihi — Source: bootstrap 2026-12-12 — Severity: — — Recommendation: v1 yalnız KDV hariç (domain B7, K12); brüt gösterim KDV oranı alanı gerektirir, ayrı spec — Deferred by: human (bootstrap kapısı), 2026-12-12, v1 kapsam dışı
- **B-6** — Barındırma yeri (Türkiye / yurt dışı) ve KVKK yurt dışı aktarım uyumu — Source: bootstrap 2026-12-12 — Severity: High (H3) — Recommendation: pilot canlıya geçmeden ÖNCE karara bağlanmalı; PostgreSQL ana sürümü de seçilen barındırıcıya sabitlenir — Deferred by: human (bootstrap kapısı), 2026-12-12, barındırıcı henüz seçilmedi
- **B-7** — Brief mockup'ı (s. 4, İŞ-055) ile K7a çelişkisi: mockup geç tahsilatı planlanan aya yazıyor ("Ekim ₺220K ✓", tahsilat 02.11.2026), K7a tahsilat tarihinin ayına — Source: bootstrap 2026-12-12 — Severity: High (karne rakamlarını değiştirir) — Recommendation: A — K7a kalsın (gerçek nakit esası; geçmiş ay gerçekleşmesi sonradan değişmez); gerçekleşme hesabına dokunan ilk spec'ten (İş/tahsilat veya Karne) ÖNCE karara bağlanmalı — Deferred by: human (bootstrap kapısı), 2026-12-12, karar bekletiliyor
- **B-8** — `frontend-api-types` check adımı şemayı çalışma ağacına üretip index'le karşılaştırıyor; API'yi bilerek değiştiren geliştiricinin hızlı döngüsü dosyalar stage edilene kadar kırmızı kalır, `Host.json` diff kapsamı dışında — Source: spec 0001, plan check round 1 (specs/plans/0001-plan.md, check.conf adımları) — Severity: Info — Recommendation: geçici dizine üretip commit edilmiş dosyayla karşılaştır; `Host.json`'u da kapsa — Deferred by: auto, 2026-12-12, plan check önerisi
- **B-9** — Host güvenlik başlıkları (nosniff, HSTS, CSP) yok ve `MapOpenApi` çalışma anında /openapi/v1.json'u her ortamda anonim açıyor (docs/security.md:23, :36) — Source: spec 0001, review round 1 (backend/src/Host/Program.cs:26-33) — Severity: Low — Recommendation: barındırma (B-6) ya da H2 spec'inde nosniff/HSTS/CSP eklensin; MapOpenApi yalnız Development'ta açılsın ya da H2 fallback politikasıyla kapatılsın — Deferred by: auto, 2026-12-12, CSP/HSTS önyüzün sunulduğu yere bağlı (B-6), hiçbir kriteri etkilemiyor
- **B-10** — E-posta doğrulama ve parola sıfırlama (e-posta sağlayıcısı gerektirir); doğrulanmamış hesaplar (spec 0002 R5) ve hesap varlığı sızması bu spec'le kapanır — Source: spec 0002, clarify (specs/active/0002-tenant-and-sign-in.md, Constraints) — Severity: Medium (H2) — Recommendation: e-posta sağlayıcısı seçilince ayrı spec; pilot canlıya geçmeden önce — Deferred by: human (clarify), 2026-12-12, e-posta sağlayıcısı seçilmedi
- **B-11** — Oturum sunucuda sona erince açık sekme sayfa yenilenene kadar giriş ekranına dönmüyor; API istemcisinde ortak 401 → `signedOut` sinyali yok (spec 0002 UX "Oturum süresi doldu: sonraki işlemde giriş ekranı") — Source: spec 0002, review round 1 (frontend/src/app/SessionContext.tsx, frontend/src/api/client.ts) — Severity: Low — Recommendation: API istemcisinde ortak 401 kancası; SessionContext signedOut olur, RequireSession dönüş adresiyle girişe yönlendirir — Deferred by: human (triage), 2026-12-13, bugün korunan veri çeken istek yok; korunan veri çeken ilk spec'te zorunlu
