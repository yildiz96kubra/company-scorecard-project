# Conventions

> Yalnız gerçek kurallar: her kural ya araçla zorlanır (tercih edilen) ya da incelemede denetlenir.
> Bootstrap: 2026-12-12.

## Language
- Chat language (interviews, sessions): Türkçe (`tr`)
- Document language (docs/, specs, plans, ADRs, review and verify reports): Türkçe (`tr`)
- Always English (protocol, not prose): ANEW core files, template headings and field labels,
  `Status:` values (Draft / Approved / In progress / Shipped), `Approved by / on:`, `Source:`.
- Code identifiers, branch names, commit messages: İngilizce (sözlükteki EN karşılıklar,
  `docs/domain.md`).
- Agent messages (handoff summaries, refusals, `Next:` lines): chat language; command names, file
  paths and protocol fields verbatim.
- Arayüz metinleri: v1'de yalnız Türkçe, önyüzde tek bir kaynak dosyada toplanır.

## Language & framework versions

| Bileşen | Sürüm | Sabitleme |
|---|---|---|
| .NET SDK / runtime | 10 (LTS), C# 14 | `global.json` (depo kökü; SDK 10.0.100+, `latestFeature`) |
| ASP.NET Core, EF Core | 10 | paket sürümleri merkezi (`Directory.Packages.props`) |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10 | aynı |
| PostgreSQL | 18 | Testcontainers imaj etiketi; barındırıcı seçilince ona sabitlenir |
| Node | 26 (LTS) | `.nvmrc` + `package.json` `engines` |
| npm | Node ile gelen | `package-lock.json` commit edilir |
| React / TypeScript / Vite | 19 / 5.9 strict / 8 | `package.json` + lock (TS 5.9: typescript-eslint ve openapi-typescript henüz 6+/7'yi desteklemiyor) |
| ESLint | 10 | `package.json` + lock (plan 0001, A-4) |
| ASP.NET Core Identity, EFCore.NamingConventions | 10 | `Directory.Packages.props` (spec 0002) |
| react-router | 8 | `package.json` + lock (spec 0002) |
| dotnet-ef | 10 | `dotnet-tools.json` (yerel araç; `dotnet tool restore`) |

## Naming

- Kod: İngilizce, sözlükteki karşılıklar (`Quote`, `QuoteRevision`, `Job`, `RevenueLine`,
  `Collection`, `Target`, `Expense`, `Scorecard`). Türkçe terim kod tanımlayıcısı olmaz;
  görünen kimlikler (`TKF-…`, `İŞ-…`) veridir, tanımlayıcı değildir.
- C#: .NET standart adlandırma, dosya kapsamlı namespace, `nullable` açık, uyarılar hata
  (`TreatWarningsAsErrors`).
- TypeScript: `strict`, ESLint + Prettier; bileşen dosyaları `PascalCase.tsx`.
- Veritabanı: `snake_case` (EFCore.NamingConventions); her modülün şeması kendi adını taşır
  (`quotes`, `jobs`, `targets`, …).
- Testler: kuralı taşıyan ad, ör. `K6_PendingLinePastPeriod_IsOverdue` (`docs/testing.md`).
- Branch ve commit: `docs/git.md`.

## Error handling

- **H-1:** İş kuralı ihlali istisna değil, tipli sonuçtur; HTTP'de RFC 9457 **ProblemDetails**
  olarak makinece okunur bir `code` ile döner (ör. `quote.lost_reason_required`). Doğrulama
  hataları 400 ve alan listesi döner.
- **H-2:** Beklenmeyen hata 500 + genel mesaj döner, korelasyon kimliğiyle loglanır. Kullanıcıya
  stack trace, SQL veya başka bir kiracının verisi asla sızmaz. Kiracılar arası erişim 404'tür.
- **H-3:** Kullanıcıya gösterilen Türkçe mesajı önyüz `code`'dan eşler; backend kullanıcıya dönük
  metin üretmez.

## Data rules

- **V1:** Para kodda `Money` değer nesnesi (`decimal`), veritabanında `numeric(18,2)`.
  `float`/`double` para için yasak.
- **V2:** N eşit taksitte kuruşa yuvarlanır (`MidpointRounding.AwayFromZero`), kalan kuruş
  farkı son taksite eklenir; satırların toplamı her zaman sözleşme tutarına eşittir.
- **V3:** İş tarihleri (tahsilat, gider, geçerlilik) `DateOnly` / `date`. Denetim zaman
  damgaları UTC, `timestamptz`. Dönem kodda `Period` (`YYYY-AA`), veritabanında ayın ilk günü
  (`date`).
- **V4:** "Bugün" ve GECİKTİ hesabı kurumun saat diliminde yapılır (`Organization.time_zone`,
  varsayılan `Europe/Istanbul`). Saat yalnız `TimeProvider` ile okunur; `DateTime.Now` /
  `DateTime.UtcNow` doğrudan kullanılmaz.
- **V5:** İç birincil anahtarlar UUID v7. Görünen numaralar (`TKF-YYYY-NNN`, `İŞ-NNN`) kurum
  başına sıra ile üretilir.
- **V6:** Görünen numaraların sayı kısmı en az 3 hane; 1000'den itibaren 4 hane
  (`TKF-2026-1000`) — brief'teki `NNN` ile ≤2.000 teklif/yıl hedefi arasındaki çelişkinin çözümü.
- Tutar girişi ve gösterimi `tr-TR`: binlik ayraç, kuruşsuz varsayılan gösterim; saklama 2 ondalık.
- Her kiracı tablosunda `org_id` zorunludur (`docs/security.md`, Kiracı izolasyonu).

## Arayüz görsel dili ve mockup'lar

Kaynak: brief s. 3–4'teki üç mockup (Karne, Teklif Hattı, İş ve Gelir Planı) — bilgi mimarisi
korunur. Kural ve gerekçe: [ADR 0002](decisions/0002-mockup-spec-bagi.md).

- **Mockup kuralı:** kullanıcı arayüzü olan her spec, ANALYZE'da üretilen bir Claude artifact
  mockup'ına bağlanır: spec'in `User experience` bölümünde
  `Design reference: <artifact bağlantısı> — version <sürüm kimliği>`. Mockup spec'teki her durumu
  (boş, yükleniyor, hata, başarılı, yetkisiz) gösterir; spec onayı o sürümü tasarım hedefi yapar;
  mockup değişirse spec revizyonu gerekir. Mockup depoya kopyalanmaz (ANEW-0006).
- **Yerleşim:** solda sabit lacivert kenar çubuğu (logo "ŞİRKET **KARNESİ**", menü: Karne,
  Teklif Hattı, İşler ve Gelir, Giderler, Hedefler, Ayarlar; altta sürüm ve kurum adı); üstte
  beyaz başlık çubuğu (solda sayfa başlığı, sağda "Ad Soyad (Rol)" + baş harfli yuvarlak avatar);
  içerikte sayfa başlığı + gri alt satır, altında kart ızgarası (geniş ana kart + dar yan kartlar).
- **Renkler** (Tailwind slate/blue paletine denk):

  | Rol | Renk |
  |---|---|
  | Kenar çubuğu, koyu kahraman kart | `#0f172a` (aktif menü `#2563eb`, logo vurgusu `#60a5fa`) |
  | Sayfa zemini · kart · kart kenarlığı | `#f1f5f9` · `#ffffff` · `#e2e8f0` |
  | Birincil eylem, gerçekleşme çubuğu, avatar | `#2563eb` |
  | Hedef çubuğu (grafik) | `#cbd5e1` |
  | Olumsuz tutar (geciken tahsilat) | `#991b1b` |
  | Seçili satır · bilgi kutusu (olumlu) | `#eff6ff` · `#f0fdf4` |

- **Durum rozetleri** (büyük harf, yuvarlak hap): TAHSİL EDİLDİ / KAZANILDI → yeşil
  (`#d1fae5` zemin); GECİKTİ / KAYBEDİLDİ → kırmızı (`#fee2e2`); REVİZYONDA → amber (`#fef3c7`);
  GÖNDERİLDİ / BEKLİYOR → mavi (açık mavi zemin); TASLAK → gri (`#e2e8f0`). GECİKTİ rozeti gün
  sayısını taşır ("GECİKTİ · 24 g").
- **Tipografi ve tutarlar:** sans-serif; kart başlıkları küçük, büyük harf, aralıklı, gri;
  kahraman sayılar iri ve kalın. Tutarlar `₺` ile, özetlerde K/M kısaltmalı (`₺4,50M`,
  `₺612K`), tablolarda kısaltmalı, ayrıntıda tam; "KDV hariç" ibaresi sayfa alt satırında.
- **Mockup verisi** kurgusaldır (brief'teki gibi: "Boreas Mühendislik A.Ş."); gerçek şirket veya
  kişi adı kullanılmaz.

## Known traps

- **T1:** EF Core global kiracı filtresi ham SQL'de (`FromSql`, Dapper) ve `IgnoreQueryFilters`
  ile devreye girmez — ham SQL'de `org_id` koşulu zorunlu; PostgreSQL RLS ikinci ağdır — from bootstrap.
- **T2:** Npgsql, `timestamptz` kolonuna `Kind=Local/Unspecified` `DateTime` yazınca çalışma anında
  hata fırlatır — `DateTimeOffset` veya UTC `DateTime` kullan; iş tarihleri `DateOnly` — from bootstrap.
- **T3:** Hassasiyeti belirtilmemiş `decimal` alan EF Core uyarısı ve sağlayıcı varsayılanı
  demektir — para kolonları `Money` dönüştürücüsüyle merkezi `numeric(18,2)` — from bootstrap.
- **T4:** Önyüzde tutar toplamak (JS `number`) kuruş kaydırır ve karneyle tutarsızlaşır —
  önyüz yalnız biçimlendirir, toplam backend'den gelir (Y2) — from bootstrap.
- **T5:** .NET değişmez büyük harf (`ToUpperInvariant`) Türkçe "İ"yi "I"ya çevirmez; e-posta ve
  arama anahtarı normalizasyonunda açıkça eşle (`EmailLookupNormalizer`) — from spec 0002 review.

## Enforced by tooling

Her madde bir `scripts/check.conf` adımına bağlıdır (walking skeleton, spec 0001).

- C# derleyicisi (`backend-build`): `nullable`, `TreatWarningsAsErrors`, .NET analizörleri
  (`latest-recommended`), `EnforceCodeStyleInBuild`; modül sınırları `internal` ile (Y1'in
  derleyici kısmı).
- `dotnet format --verify-no-changes` (`backend-format`): biçim, `.editorconfig`.
- ArchUnitNET testleri (`backend-unit`, `backend/tests/Architecture.Tests/`): bugün Y4; Y1–Y3 ve
  Y5 ilgili modüller açıldıkça aynı projeye eklenir.
- ESLint 10 + Prettier (`frontend-lint`) ve `tsc -b` (`frontend-typecheck`): önyüz.
  `no-restricted-syntax`: `dangerouslySetInnerHTML` yasağı (her yerde); `no-restricted-globals` +
  `no-restricted-syntax`: doğrudan `fetch` / `window.fetch` yalnız `src/api/` içinde (Y6).
- `frontend-api-types`: `src/api/schema.d.ts` backend'in derleme anındaki OpenAPI belgesinden
  üretilir; belge ya da tipler commit'tekinden farklıysa kırmızı (Y6).
- `dependency-audit-backend` / `dependency-audit-frontend` (tam profil): high/critical açık kırmızı.
