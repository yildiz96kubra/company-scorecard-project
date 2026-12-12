# Security

> Her plan ve incelemenin uyması gereken temel kurallar. Bootstrap: 2026-12-12.
> Hassas alanlar H1–H3 `docs/domain.md`'de tanımlıdır; bu dosya kurallarını verir.

## Secrets
- Secrets never enter the repo, specs, prompts, or chat. `.env` is gitignored; provide `.env.example`.
- Agents never print secret values, even when debugging.
- Geliştirme: backend için `dotnet user-secrets`, önyüz için `.env` (gitignored) + `.env.example`.
  Üretim: barındırma platformunun sır deposu. Bağlantı dizesi, OAuth istemci sırları ve e-posta
  sağlayıcı anahtarları yalnız bu yollarla gelir.

## Input & output
- Doğrulama API sınırında (.NET 10 yerleşik doğrulama); değişmez kurallar domain katmanında
  ayrıca korunur. İstemciden gelen hiçbir veri doğrulanmadan kalıcılaşmaz.
- React varsayılan kaçışı kullanılır; `dangerouslySetInnerHTML` yasak (ESLint kuralı). Haftalık
  e-postada her veri HTML-encode edilir.
- **Excel içe aktarım:** yalnız `.xlsx`, en fazla 5 MB; makro ve formül çalıştırılmaz, hücre
  değerleri veri olarak okunur; satır başına doğrulama raporu üretilir; içe aktarım hedef modülün
  public komutlarından geçer (Y3).
- Hata yanıtları ProblemDetails'tır; stack trace, SQL, iç kimlik veya başka kiracı verisi içermez
  (`docs/conventions.md`, H-2).
- Güvenlik başlıkları: CSP, HSTS, `X-Content-Type-Options: nosniff`.
- Loglara sır ve kişisel veri yazılmaz; e-posta adresleri maskelenir.

## AuthN / AuthZ

**Kimlik doğrulama (H2)**
- E-posta + parola: ASP.NET Core Identity (parola özeti, e-posta doğrulama, parola sıfırlama,
  hesap kilitleme). Google ve Microsoft: OIDC dış giriş. SSO kurumsal pakette (v2).
- Oturum: **HttpOnly, Secure, SameSite=Lax çerez** + antiforgery (CSRF). Token'ı `localStorage`
  veya `sessionStorage`'da tutmak yasak.
- Giriş, kayıt ve parola sıfırlama uç noktalarında yerleşik rate limiter.

**Yetkilendirme (H2)** — **varsayılan ret**
- Fallback politikası kimlik doğrulama ister; anonim erişim yalnız açıkça işaretlenmiş uç
  noktalarda (giriş, kayıt, parola sıfırlama, sağlık kontrolü).
- Yetki her uç noktada sunucuda denetlenir; önyüzün düğme gizlemesi yetki sayılmaz.

| İşlem | sahip | satış | finans | görüntüleyici |
|---|---|---|---|---|
| Karne ve tüm listeleri görme | ✔ | ✔ | ✔ | ✔ |
| Müşteri ve teklif yazma, revizyon, sonuçlandırma (kazanılınca iş sihirbazı dahil) | ✔ | ✔ | — | — |
| İş, gelir planı, tahsilat, gider | ✔ | — | ✔ | — |
| Hedef koyma ve değiştirme | ✔ | — | — | — |
| Kullanıcı ve rol yönetimi, kurum ayarları | ✔ | — | — | — |
| Excel içe aktarım | ✔ | — | ✔ | — |

Bu matris bir izin listesidir: yeni bir hücreye izin eklemek kendi mini-spec'ini gerektirir
(`docs/testing.md`, Lists that grow).

**Kiracı izolasyonu (H1)**
- `TenantContext` yalnız oturumdaki kullanıcının kurumundan okunur; URL'den, sorgu dizesinden veya
  istek gövdesinden asla alınmaz.
- Her kiracı tablosunda `org_id NOT NULL`. Katman 1: EF Core global sorgu filtresi. Katman 2:
  PostgreSQL **Row Level Security** — her bağlantı açılışında `app.current_org` isteğin kiracısına
  (yoksa boşa) ayarlanır; boş ayarda hiçbir satır görünmez (plan 0002, Risk 1). Uygulama veritabanı
  kullanıcısı RLS'yi aşamaz: `scorecard_app` grubunun üyesidir, tablo sahibi değildir, `BYPASSRLS`
  yoktur. Şemayı ayrı bir sahip bağlantısı kurar (`migrate` komutu, README).
- Filtreyi aşan erişim yalnız Y5'te adlandırılan sistem bileşeninde (`docs/architecture.md`). Kiracısız
  e-posta dizini (`organizations.account_directory`) veritabanında da kapalıdır: uygulama rolü tabloyu
  okuyamaz, yalnız tek e-postanın kaydını döndüren `organizations.find_account` fonksiyonunu çağırır
  (SECURITY DEFINER), bütün kurumların e-posta listesi dökülemez (spec 0002 AC-13).
- Kiracılar arası erişim **404** döner.

## Personal data (KVKK, H3)

| Veri | Nerede | Not |
|---|---|---|
| Kullanıcı adı, e-posta, parola özeti, dış giriş kimliği | Organizations | Parola özeti dışında hiçbiri loglanmaz; parola özeti hiç loglanmaz |
| Müşteri iletişim bilgileri (kişi adı, e-posta, telefon) | Customers | Excel içe aktarımla da gelebilir |

- Kurum ayrıldığında tüm verisi silinir (yöntem, ilgili spec'te).
- Barındırma yeri (Türkiye / yurt dışı) KVKK yurt dışı aktarım kuralları nedeniyle açık karar:
  `specs/backlog.md` — pilot canlıya geçmeden önce karara bağlanmalı.

## Dependencies
- Yeni paket yalnız bir plan içinde, gerekçesiyle eklenir; plan onayı paketin onayıdır.
- İzinli lisanslar: MIT, Apache-2.0, BSD-2/3-Clause, ISC. GPL/AGPL ve ticari lisanslı paketler
  eklenmez (ör. FluentAssertions v8+, ticari lisansa geçen MediatR/AutoMapper sürümleri).
- Güvenlik açığı taraması tam profilde (`scripts/check.conf`): NuGet ve npm; high/critical bulgu
  check'i kırmızıya çevirir.

## Review lens
Security is a mandatory dimension of every independent review (see `prompts/review.md`), not a
separate afterthought phase.
