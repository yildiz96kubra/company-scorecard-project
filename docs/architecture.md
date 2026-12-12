# Architecture

> Kararlaştırılan mimari (bootstrap, 2026-12-12). Ajanlar plan yapmadan önce bu dosyayı okur.

## System overview

Şirket Karnesi bir **modüler monolittir**: tek bir ASP.NET Core (.NET 10) uygulaması, tek bir
PostgreSQL 18 veritabanı (modül başına bir şema) ve ayrı bir React 19 + TypeScript SPA. Gerekçe:
küçük ekip, kurum başına ≤10 kullanıcı ve sıkı bağlı bir zincir (teklif kazanıldı → iş → satırlar)
tek transaction ister; dağıtık mimari bu ölçekte yalnız maliyettir —
[ADR 0001](decisions/0001-moduler-monolit.md). Performans hedefi v1: kurum başına ≤10 kullanıcı,
≤2.000 teklif/yıl, karne < 2 sn.

Depo düzeni (walking skeleton'da oluşturulur):

```
backend/   ScoreCard.slnx · src/<Modül>/ (her modül ayrı .csproj) · src/Host/ · tests/
frontend/  Vite + React SPA · src/features/<ekran>/ · src/api/ (OpenAPI'den üretilen tipler)
```

## Modules / components and ownership

Her modül ayrı bir `.csproj`'dur; dışarıya yalnız `Contracts` (public arayüz ve DTO'lar) açılır,
geri kalan her şey `internal`'dır — sınırı derleyici korur.

| Module | Single responsibility | Owns |
|---|---|---|
| Organizations | Kurum, kullanıcı, rol, kimlik doğrulama (H2) | Organization, User |
| Customers | Hafif müşteri kartı | Customer |
| Quotes | Teklif yaşam döngüsü, revizyonlar, kayıp nedeni (K1–K3) | Quote, QuoteRevision |
| Jobs | İş, dağıtım şablonları, gelir planı satırları, tahsilat (K4–K7a, B3, B5) | Job, RevenueLine |
| Expenses | Gider ve tekrar kuralları (K9) | Expense |
| Targets | Ay hedefleri, roll-up, hedef tarihçesi (K8) | Target, hedef tarihçesi |
| Scorecard | Karne hesabının **tek** yeri (K10, B1); yalnız okur | Hiçbir şey |
| Import | Excel içe aktarımı (müşteri, açık teklif, gider) | Aktarım oturumu ve raporu |
| Audit | EventLog (K11), yalnız ekleme | EventLog |
| Digest | Haftalık karne e-postası | Gönderim kaydı |
| SharedKernel | `Money`, `Period`, `TenantContext`, kimlik tipleri | Hiçbir şey |
| Host | Uygulama girişi: DI, kimlik doğrulama hattı, uç nokta kaydı, migration'lar | Hiçbir şey |
| frontend | Ekranlar ve sunum; tutar yalnız biçimlendirilir | Hiçbir şey (sunucu durumu) |

## Communication rules

- Modüller birbirini yalnız `Contracts` arayüzü üzerinden, süreç içinde ve doğrudan çağırır.
- Bir isteğin bütün yazmaları **tek transaction** içindedir (ör. "teklif kazanıldı" Jobs'un iş
  açma komutunu çağırır; ikisi birlikte commit edilir ya da birlikte geri alınır).
- Mesaj kuyruğu / olay veri yolu yoktur. EventLog'a yazma Audit'in `Contracts`'ı üzerinden, aynı
  transaction içinde yapılır.
- Scorecard, sahibi olan modüllerin `Contracts` sorgu arayüzlerinden okur. Performans gereği
  doğrudan SQL görünümü gerekirse bu bir ADR ile ve yalnız okuma için açılır.
- Önyüz yalnız backend HTTP API'sini çağırır.

## Forbidden dependencies (make them testable)

Her biri ArchUnitNET (backend) veya ESLint kuralı (önyüz) ile test edilir.

- **Y1:** Bir modül başka bir modülün `internal` tiplerine, `DbContext`'ine veya tablolarına
  erişmez; yalnız `Contracts` üzerinden konuşur.
- **Y2:** Scorecard hiçbir şey yazmaz (komut, `SaveChanges`, INSERT/UPDATE yok). Karne rakamları
  başka hiçbir yerde — önyüz dahil — hesaplanmaz; önyüz yalnız gösterir.
- **Y3:** Import hiçbir tabloya doğrudan yazmaz; hedef modülün public komutlarını kullanır.
- **Y4:** Modüllerin domain çekirdeği EF Core'a ve ASP.NET Core'a bağımlı değildir. SharedKernel
  hiçbir modüle bağımlı değildir.
- **Y5 (H1):** `IgnoreQueryFilters` ve kiracı filtresini aşan erişim yalnız tek, adı açıkça
  konmuş bir sistem bileşeninde bulunabilir. Bileşen: **`AccountDirectory`**
  (`backend/src/Organizations/Accounts/AccountDirectory.cs`, spec 0002) — kiracısız e-posta dizinini
  (`organizations.account_directory`) okuyup yazan ve girişte isteğin kiracısını kuran tek tip. Dizini
  yalnız `organizations.find_account` fonksiyonuyla, tek e-posta için okur (tablo uygulama rolüne kapalı).
  Kurum silme / haftalık özet zamanlayıcısı gibi yeni bir ihtiyaç bu bileşeni genişletir ya da
  kendi spec'inde Y5'i değiştirir. Mimari test: `Y5_only_account_directory_bypasses_tenant_filter`.
- **Y6:** Önyüz yalnız backend HTTP API'sini çağırır; API tipleri OpenAPI'den üretilir, elle
  yazılmaz.

## Deliberately out of scope

Mikroservisler · mesaj aracısı · event sourcing / CQRS ayrı okuma modeli (EventLog yalnız denetim
izidir) · birden çok veritabanı · on-prem kurulum · public API (v2) · muhasebe entegrasyonu (v2).
