# ADR 0001 — Modüler monolit: tek uygulama, tek veritabanı, modül başına şema

- Status: Accepted
- Date: 2026-12-12

## Context
Şirket Karnesi, KOBİ'ler için çok kiracılı bir SaaS (`docs/domain.md`). Hedef ölçek küçük: kurum
başına ≤10 kullanıcı, ≤2.000 teklif/yıl, karne < 2 sn. Ekip küçük. Alanın kalbi sıkı bağlı bir
zincirdir: teklif kazanıldığında iş açılır, gelir planı satırları oluşur ve EventLog yazılır —
bunların hepsi birlikte olmalı ya da hiç olmamalı. Brief yığını sabitledi: .NET, React, PostgreSQL.
Aynı zamanda modüller arası sınırların (teklif, iş, hedef, karne) erken korunması gerekiyor; aksi
halde karne hesabı her yere dağılır ve "tek hesap noktası" (K10, B1) kaybolur.

## Decision
Tek bir ASP.NET Core (.NET 10) uygulaması ve tek bir PostgreSQL veritabanı kuruyoruz; her modül ayrı
bir `.csproj` ve kendi şemasıdır, dışarıya yalnız `Contracts` arayüzünü açar. Modüller süreç içinde,
doğrudan ve aynı transaction'da konuşur; sınırlar `internal` erişimi ve ArchUnitNET testleriyle
(Y1–Y5, `docs/architecture.md`) korunur.

## Consequences
- **Kazanç:** zincir tek transaction'da tutarlı; tek dağıtım birimi, tek veritabanı, düşük işletme
  maliyeti; sınırlar derleyici ve testlerle zorlandığı için ileride bir modülü ayırmak mümkün kalır.
- **Kazanç:** karne hesabı tek modülde (Scorecard) toplanır; tahakkuk esası gibi değişiklikler tek
  noktaya dokunur.
- **Bedel:** modüller bağımsız ölçeklenemez veya bağımsız dağıtılamaz.
- **Bedel:** proje başına bir `.csproj` ve `Contracts` katmanı tören getirir; küçük değişiklikler
  bile arayüz üzerinden geçmek zorundadır.
- **Bedel:** Scorecard'ın birçok modülden okuması `Contracts` sorgularıyla yavaşlarsa, okuma için
  bir SQL görünümü istisnası (ayrı ADR) gerekebilir.

## Alternatives considered
- **Katmanlı tek proje (modül sınırı yok):** başlangıçta en hızlısı, ama sınırlar yalnız
  disiplinle korunur; karne hesabı ve kiracı filtresi istisnaları kod tabanına yayılır. Kaybetti:
  Y1–Y5 test edilemez hale gelir.
- **Mikroservisler:** bağımsız dağıtım ve ölçekleme sağlar, ama zincir dağıtık transaction ya da
  saga gerektirir; bu ölçek ve ekip için yalnız maliyet. Kaybetti.
- **Modül başına ayrı veritabanı:** izolasyon güçlü, ama tek transaction ve karne sorguları
  imkânsızlaşır. Kaybetti.

## Revisit triggers
- Bir modül (ör. Digest, Import) diğerlerinden çok farklı ölçek veya dağıtım ritmi ister.
- Karne < 2 sn hedefi `Contracts` sorgularıyla tutturulamaz.
- Ekip, modülleri ayrı ekiplerin sahiplenmesini gerektirecek kadar büyür.
- Brief'in v2 entegrasyonları (Paraşüt/Logo, public API) dış sistemlerle asenkron iletişim
  gerektirir.
