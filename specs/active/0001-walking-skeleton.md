# Spec 0001 — Walking skeleton: .NET 10 + PostgreSQL 18 + React iskeleti

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0001-plan.md`
- Self-critique: done

## Intent
Ekip, ilk iş özelliğine başlamadan önce Şirket Karnesi'nin bütün katmanlarının birbirine bağlı
çalıştığını görmek istiyor: tarayıcıdaki uygulama → API → veritabanı ve geri. Bu iskelet, sonraki
her spec'in üzerine kurulacağı araç zincirini (derleme, test, lint, CI) kurar ve `scripts/check`'in
bugün yorum halindeki adımlarını gerçek ve yeşil hale getirir. Başarı: herkes uygulamayı açıp
"Sistem durumu" sayfasında zincirin bağlı olduğunu görür; `./scripts/check` hızlı ve tam
profilde gerçek testler çalıştırıp yeşil döner, hiçbir süreç bırakmaz; CI aynı sözleşmeyi çalıştırır.
Bilinçli olarak YAPILMAYAN: iş verisi (müşteri, teklif, iş, hedef), oturum açma, kiracı yapısı,
ekranların kendisi ve barındırma.

## Requirements
- R1: Uygulama açıldığında brief'in görsel dilinde (`docs/conventions.md`, "Arayüz görsel dili")
  bir uygulama kabuğu görünür: logo, ana menü (Karne, Teklif Hattı, İşler ve Gelir, Giderler,
  Hedefler, Ayarlar), başlık çubuğu, menü altında sürüm bilgisi.
- R2: Henüz yapılmamış menü öğeleri görünür ama etkisizdir ve "Yakında" etiketi taşır; tıklanınca
  ya da klavyeyle seçilince hiçbir yere gitmez.
- R3: Açılış sayfası "Sistem durumu"dur: uygulamanın, API'nin ve veritabanının durumunu üç kartta
  gösterir; API'nin ve veritabanının durumu her sayfa açılışında ve "Tekrar dene" ile yeniden
  denetlenir.
- R4: Bağlantı başarılıysa API kartı "BAĞLI" ve uygulama sürümünü, veritabanı kartı "BAĞLI" ve
  veritabanı ana sürümünü (PostgreSQL 18) gösterir; sayfada son kontrol saati görünür.
- R5: API'ye ulaşılamazsa sayfa bunu kullanıcıya anlaşılır bir hata mesajıyla bildirir ve
  "Tekrar dene" sunar; veritabanı durumu "BİLİNMİYOR" görünür.
- R6: API çalışıyor ama veritabanına ulaşılamıyorsa API "BAĞLI", veritabanı "ULAŞILAMIYOR"
  görünür; sayfa ayrı bir hata mesajı ve "Tekrar dene" sunar.
- R7: Hiçbir durum bilgisi iç ayrıntı sızdırmaz: bağlantı dizesi, sunucu adı/portu, stack trace,
  hata ayrıntısı yanıtta ve ekranda yer almaz (`docs/conventions.md` H-2).
- R8: Proje araç zinciri kurulur ve `scripts/check.conf`'taki planlanmış adımlar etkinleşir:
  backend derleme ve biçim, birim + mimari testler, önyüz kurulum, lint, tip denetimi, bileşen
  testleri (hızlı profil); bunlara ek olarak gerçek PostgreSQL 18 ile entegrasyon testleri ve
  bağımlılık açık taraması (tam profil).
- R9: CI (`.github/workflows/check.yml`) .NET 10 ve Node 26 ortamını kurar ve tam sözleşmeyi
  çalıştırır.
- R10: Kontrol bir üst sınırla biter: API 5 saniye içinde yanıt vermezse "Sunucuya
  ulaşılamıyor", API veritabanından 2 saniye içinde yanıt alamazsa "Veritabanına ulaşılamıyor"
  durumu gösterilir; sayfa hiçbir durumda sonsuza kadar "KONTROL EDİLİYOR"da kalmaz.
- R11: Son kontrol saati `Europe/Istanbul` saat diliminde, `tr-TR` biçiminde ("bugün 08:40")
  gösterilir (henüz kurum yok; V4'ün varsayılanı).
- R12: Uygulamanın tek bir sürüm numarası vardır (ilk sürüm 0.1.0); menü altı ve API kartı aynı
  numarayı gösterir.
- R13: Durum kendiliğinden periyodik yenilenmez; yalnız sayfa açılışında ve "Tekrar dene" ile
  denetlenir.
- R14: Mimari kurallardan en az biri (Y4: SharedKernel hiçbir modüle bağımlı değildir) bir mimari
  testle zorlanır; böylece sonraki spec'ler Y1–Y6 testlerini aynı düzeneğe ekler.

## User experience
- Flow: Kullanıcı uygulamanın adresini açar → kabuk ve "Sistem durumu" sayfası yüklenir → kartlar
  "KONTROL EDİLİYOR" durumundan sonuca geçer → hata varsa kullanıcı "Tekrar dene"ye basar →
  kontrol yeniden çalışır.
- States:
  - Yükleniyor: API ve veritabanı kartlarında gri "KONTROL EDİLİYOR" rozeti, değer yerine "…",
    alt satırda "kontrol ediliyor…"; ekran okuyucuya meşgul bildirilir.
  - Başarılı (bağlı): üç kartta yeşil rozet (ÇALIŞIYOR / BAĞLI / BAĞLI), sürümler, son kontrol saati.
  - Hata — sunucuya ulaşılamıyor: kırmızı uyarı kutusu "Sunucuya ulaşılamıyor" + "Tekrar dene";
    API kartı kırmızı "ULAŞILAMIYOR", veritabanı kartı gri "BİLİNMİYOR".
  - Hata — veritabanına ulaşılamıyor: kırmızı uyarı kutusu "Veritabanına ulaşılamıyor" +
    "Tekrar dene"; API "BAĞLI", veritabanı kırmızı "ULAŞILAMIYOR".
  - Boş: yok — sayfa veri listelemez.
  - Yetkisiz: yok — oturum açma bu spec'in kapsamı dışında; başlık çubuğu sağında kullanıcı alanı
    yerine "Oturum açma bir sonraki spec'te" yazar.
- Design reference: https://claude.ai/artifact/YX4o99WEk7cSRAePdY1h3B — version 1797066379-2943
  (ADR 0002; "MOCKUP DURUMU" seçicisi yalnız mockup'a aittir, uygulamada yoktur).
- Accessibility: menü `nav` olarak işaretli; "Yakında" öğeleri `aria-disabled` ve odakta bir şey
  yapmaz; "Tekrar dene" gerçek bir düğmedir, Tab ile ulaşılır, Enter/Space ile çalışır, en az
  44 px yüksekliğindedir; hata kutuları `role="alert"`; kart alanı `aria-live="polite"` ve
  yüklenirken `aria-busy`; metin kontrastı ≥ 4.5:1 (renkler `docs/conventions.md`'den).

## Constraints & out of scope
- Yığın ve sürümler `docs/conventions.md`'deki gibi; modül yapısı `docs/architecture.md` (Host +
  SharedKernel; iş modülleri ilgili spec'lerinde açılır).
- `scripts/check` kaynak hijyeni: iki profilde `Residue: clean`; test adımları, hız ayrımı
  bayrakları eklenmeden önceki kadar test çalıştırır (`docs/testing.md`, Resource hygiene, Two speeds).
- Hız ayrımı seçiciyledir (trait `Category=Integration`), liste değil.
- Önyüz–API sözleşmesi Y6'ya uyar (API tipleri üretilir, elle yazılmaz).
- OUT OF SCOPE: oturum açma ve roller (H2), kiracı yapısı ve RLS (H1), kişisel veri (H3) — sonraki
  spec; menü ekranlarının kendisi; dar ekran (telefon) düzeni — Karne spec'inde; barındırma ve
  dağıtım (B-6); EventLog; iş veri modeli ve migration'ları; ekran görüntüsü otomasyonu (VERIFY'da
  depo dışında yapılır).
- Sensitive area: none — bu spec H1–H3'e dokunmaz.

## Acceptance criteria
- [ ] AC-1 — Açılış sayfasında kabuk görünür: logo, altı menü öğesi (Karne, Teklif Hattı, İşler ve
  Gelir, Giderler, Hedefler, Ayarlar) bu sırayla, her biri "Yakında" etiketli ve etkisiz (tıklama
  ve klavye ile seçim sayfayı değiştirmez), menü altında uygulama sürümü.
- [ ] AC-2 — Durum kontrolü sürerken API ve veritabanı kartları "KONTROL EDİLİYOR" gösterir ve
  kart alanı meşgul olarak işaretlenir.
- [ ] AC-3 — API ve veritabanı erişilebilirken üç kart da "BAĞLI/ÇALIŞIYOR" gösterir; API kartı
  uygulama sürümünü, veritabanı kartı "PostgreSQL 18"i, sayfa son kontrol saatini gösterir.
- [ ] AC-4 — API'ye ulaşılamadığında "Sunucuya ulaşılamıyor" uyarısı ve "Tekrar dene" görünür;
  API "ULAŞILAMIYOR", veritabanı "BİLİNMİYOR"; "Tekrar dene" kontrolü yeniden başlatır (AC-2
  durumuna geçer).
- [ ] AC-5 — API çalışıp veritabanına ulaşılamadığında "Veritabanına ulaşılamıyor" uyarısı ve
  "Tekrar dene" görünür; API "BAĞLI", veritabanı "ULAŞILAMIYOR"; API'nin durum yanıtı
  bozukluğu bildirir (sağlıklı yanıttan ayırt edilebilir).
- [ ] AC-6 — Hiçbir durum yanıtı ve ekran bağlantı dizesi, sunucu adı/portu, stack trace veya
  hata ayrıntısı içermez — veritabanı erişilemezken de.
- [ ] AC-7 — API'nin veritabanı kontrolü gerçek bir PostgreSQL 18 ile entegrasyon testinde
  "bağlı" ve veritabanı durdurulmuşken "ulaşılamıyor" sonucunu verir.
- [ ] AC-8 — `./scripts/check --fast` ve `./scripts/check` gerçek adımlarla yeşil; hızlı profil
  en az bir backend birim, bir mimari (Y4) ve bir önyüz bileşen testi, tam profil bunlara ek
  olarak AC-7'nin entegrasyon testini ve bağımlılık taramasını çalıştırır; `Residue: clean
  (fast + full)`; her test adımı hız bayraklarıyla da aynı sayıda test çalıştırır.
- [ ] AC-9 — PR'da CI tam sözleşmeyi .NET 10 ve Node 26 ile çalıştırır ve yeşil döner.

## Definition of Done
- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated if behavior or architecture changed
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 (onaydan sonra yalnız protokol değeri yok→none, anlam aynı) |
| Fix rounds | 2 (fix-1 belge, fix-2 test) |
| Review findings: real / noise / deferred | 2 / 2 / 1 (review r1 + VERIFY r1; plan check ayrı) |
| Regressions introduced | 0 |
| Bugs escaped to production | — (henüz dağıtım yok, B-6) |
