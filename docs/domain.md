# Domain

> İş tarafı, insanlar ve ajanlar arasındaki ortak dil. Bir terim burada yoksa, ajan kendi anlamını
> uydurur — önce buraya ekleyin. Kaynak: `sirket-karnesi-domain-brief.pdf` (Alan Tanım Dokümanı v1.0,
> Aralık 2026) ve bootstrap görüşmesi (2026-12-12).

## Ürün ve amaç

**Şirket Karnesi**, 5–100 kişilik KOBİ'ler için çok kiracılı bir SaaS yönetim karnesidir:
teklif → iş → gelir planı → tahsilat → hedef zincirini tek görünümde birleştirir. Bugün Excel
(hedef, gider), e-posta (teklif) ve muhasebe programı (resmi kayıt) arasında kopuk duran bilgiyi
"hedefin neresindeyiz, önümüzdeki aylar nasıl, nerede para kaçıyor" sorusuna tek bakışta cevap
verecek biçimde toplar.

- **Kurucu ilke:** hedef gerçekleşmesi elle girilmez; zincirden akar. Kullanıcıya **çift veri
  girişi** yaptıran her tasarım kararı reddedilir — ürünü Excel kopyasına çevirir.
- **CRM değildir:** müşteri iletişim geçmişi, aktivite/görev takibi, pazarlama kapsam dışı.
- **Muhasebe programı değildir:** fatura, KDV, resmi defter kapsam dışı; tutarlar KDV hariç
  yönetim rakamlarıdır, resmi mutabakat kullanıcının muhasebe programındadır.
- **v1 başarı ölçütü:** bir pilot şirket 4 hafta canlı kullanımda — tekliflerinin ≥%80'i sistemde;
  aylık kapanış ≤30 dk; GM karneyi haftada ≥2 kez açıyor; "hedefin neresindeyiz" Excel'siz
  cevaplanıyor.

**Personalar / roller:** Şirket Sahibi/GM (`sahip`) · Satış Sorumlusu (`satış`) · Finans/Operasyon
(`finans`) · Görüntüleyici (`görüntüleyici`, salt okunur). Yetki matrisi: `docs/security.md`.

**v1 kapsamı:** 5 ekran (Karne, Teklif Hattı, İş ve Gelir Planı, Giderler, Hedefler), zincirin
tamamı, Excel içe aktarım (müşteri, açık teklif, gider — **zorunlu**), 4 rol, haftalık karne
e-postası. **v1 kapsam dışı:** muhasebe entegrasyonu, çoklu para birimi, teklif PDF'i,
aktivite/görev takibi, API, SSO, bildirimler (v2), senaryo/projeksiyon (v3). Mobilde yalnız karne
ekranı responsive; giriş ekranları masaüstü.

## Ubiquitous language

Kodda İngilizce karşılık kullanılır (`docs/conventions.md`, Naming); dokümanda ve arayüzde Türkçe.

| Term | Meaning | Notes / not to be confused with |
|---|---|---|
| Şirket Karnesi / Karne (`Scorecard`) | Hesaplanan yönetim görünümü: hedef vs gerçekleşme, açık hat, gelir−gider, geciken tahsilat, ileri projeksiyon | Varlık değildir, saklanmaz (K10) |
| Kurum (`Organization`) | Kiracı; tek para birimi, mali yıl başlangıcı, saat dilimi, gider kategorileri | Tüm veri bir kuruma aittir (H1) |
| Müşteri (`Customer`) | Hafif kart: unvan, iletişim, etiketler; teklif ve işlerin çapası | CRM derinliği bilinçli olarak yok |
| Teklif (`Quote`) | `TKF-YYYY-NNN` kimlikli, sürümlü satış teklifi | Revizyon ayrı teklif değildir |
| Revizyon (`QuoteRevision`) | Teklifin sürümü (R0, R1, …): tutar, kapsam notu, tarih | Yalnız eklenir; son sürüm geçerlidir |
| Teklif Hattı (`Pipeline`) | Açık (sonuçlanmamış) tekliflerin toplamı ve listesi | |
| Kayıp nedeni (`LossReason`) | fiyat / rakip / zamanlama / diğer | Kazanma oranı raporunu besler |
| Kazanma oranı (`WinRate`) | Kazanılan / sonuçlanan teklifler | VAZGEÇİLDİ dahil edilip edilmeyeceği rapor spec'inde netleşir |
| İş (`Job`) | Sözleşme; `İŞ-NNN` kimlikli; kazanılan tekliften ya da doğrudan açılır | Sözleşme tutarı = son revizyon tutarı |
| Dağıtım şablonu (`AllocationTemplate`) | İş tutarının aylara dağıtım kuralı | K5 |
| Gelir Planı Satırı (`RevenueLine`) | İşin bir döneme düşen planlanan tutarı | Durumu BEKLIYOR / TAHSIL_EDILDI |
| Tahsilat (`Collection`) | Satırın TAHSIL_EDILDI işaretlenmesi (tarih + isteğe bağlı not) | Gerçekleşmenin tek kaynağı (K7) |
| Geciken tahsilat (`Overdue`) | BEKLIYOR + dönemi geçmiş satır | Saklanan bir durum değildir (K6) |
| Gerçekleşme (`Actual`) | Tahsil edilen gelir, tahsilat tarihinin ayına yazılır | Elle girilmez (K7, K7a) |
| Hedef (`Target`) | Dönem (ay) × metrik için hedef tutar | v1 metriği: tahsil edilen gelir |
| Gider (`Expense`) | Tarih, kategori, tutar, açıklama, isteğe bağlı tekrar kuralı | Tekrarlı gider projeksiyon üretir |
| Dönem (`Period`) | Takvim ayı, `YYYY-AA` | |
| Olay kaydı (`EventLog`) | Durum geçişi, revizyon, hedef değişikliği, düzeltme kaydı | Yalnız eklenir; denetim izidir, event sourcing değildir |

## Business rules

- **K1:** Teklif kimliği `TKF-YYYY-NNN` (V6: en az 3 hane, 1000'den itibaren 4 hane). Durumlar:
  TASLAK → GÖNDERİLDİ → (REVİZYONDA GÖNDERİLDİ) → KAZANILDI | KAYBEDİLDİ | VAZGEÇİLDİ.
  KAZANILDI, KAYBEDİLDİ ve VAZGEÇİLDİ sonuç durumlarıdır.
- **K2:** Revizyon aynı teklifin sürüm zinciridir (R0, R1, …); yalnız eklenir, eski sürüm silinmez
  ve düzenlenmez. Geçerli sürüm son sürümdür.
- **K3:** KAYBEDİLDİ'ye geçiş kayıp nedeni gerektirir (fiyat / rakip / zamanlama / diğer).
- **K4:** Kazanılan teklif bir İş'e dönüşür (sihirbaz dağıtım şablonu sorar); sözleşme tutarı son
  revizyonun tutarıdır. Teklifsiz (doğrudan sözleşme) iş de açılabilir. İş kimliği `İŞ-NNN`
  (V6). İş durumları: AKTİF → TAMAMLANDI | İPTAL.
- **K5:** Dağıtım şablonları: tek seferlik / N eşit taksit / aylık tekrarlı (bitişli veya süresiz)
  / elle düzenleme.
- **K6:** Gelir planı satırı durumları BEKLIYOR → TAHSIL_EDILDI. GECİKTİ saklanmaz: BEKLIYOR olup
  dönemi (kurumun saat dilimine göre) geçmiş satır GECİKTİ olarak hesaplanır ve gösterilir.
- **K7:** Gerçekleşme = tahsilat (v1 nakit esası). Hiçbir gerçekleşme rakamı elle girilmez.
- **K7a:** Bir tahsilat, satırın planlandığı dönemin değil **tahsilat tarihinin ayının**
  gerçekleşmesine yazılır. Mart'a planlanıp Nisan'da tahsil edilen tutar Nisan gerçekleşmesidir;
  Mart'ta geciken tahsilat olarak görünür.
  ⚠ Açık karar: brief mockup'ı (s. 4) geç tahsilatı planlanan aya yazıyor — `specs/backlog.md` B-7.
  Gerçekleşme hesabına dokunan spec, B-7 kararlaşmadan onaylanmaz.
- **K8:** Hedef = dönem (ay) × metrik. Çeyrek ve yıl hedefi ay hedeflerinin toplamıdır (roll-up);
  elle çeyrek hedefi girilebilir, toplamla farkı uyarıyla gösterilir. Hedef değişikliği tarihçeli
  tutulur (kim, ne zaman, eski değer). Hedef girilirken geçen yılın gerçekleşmesi yanında gösterilir.
- **K9:** Gider: tarih, kurum tanımlı kategori, tutar, açıklama, isteğe bağlı tekrar kuralı
  (aylık, bitişli/bitişsiz). Tekrarlı gider gelecek aylara projeksiyon üretir; ay içinde tek
  tıkla onaylanacak öneri olarak gelir.
- **K10:** Karne saklanan bir varlık değildir; sorgu/görünümdür. Aylık toplamlar için ayrı tablo
  tutulmaz. Karne hesabı tek yerde yapılır (Scorecard modülü, `docs/architecture.md`).
- **K11:** EventLog yalnız eklenir: durum geçişleri, revizyonlar, hedef değişiklikleri, geçmiş ay
  düzeltmeleri ve satır bölmeleri — aktör ve zamanla.
- **K12:** Tutarlar KDV hariç yönetim rakamlarıdır; her kurumun tek bir para birimi vardır.
- **B1:** v1 yalnız nakit esası; tahakkuk parametresi yoktur (backlog). Gerçekleşme hesabı tek
  noktada toplanır.
- **B2:** Ay kapanışı kilidi yoktur; geçmiş ay düzeltilebilir, her düzeltme EventLog'a düşer.
  Kapanış bir görünümdür, tören değildir.
- **B3:** Kısmi tahsilatta satır bölünür: tahsil edilen kısım TAHSIL_EDILDI, kalan tutar aynı
  dönemde yeni bir BEKLIYOR satırı olur; toplam korunur, bölme EventLog'a yazılır.
- **B4:** v1 hedef metriği yalnız tahsil edilen gelirdir; hedef modeli metrik alanını taşır.
- **B5:** Bitişli işlerin satırları sözleşme sonuna kadar üretilir; süresiz aylık işler ileri 12
  ay üretilir ve kayan pencereyle uzatılır. Karne ileri 3 ay projeksiyon gösterir.
- **B7:** v1 yalnız KDV hariç gösterir.

## Key domain invariants

- Bir işin gelir planı satırlarının toplamı her zaman sözleşme tutarına eşittir (V2, B3).
- Gerçekleşme yalnız tahsilattan doğar; elle yazılamaz ve önyüzde hesaplanamaz (K7, Y2).
- Revizyonlar ve EventLog yalnız eklenir; silinmez, düzenlenmez (K2, K11).
- Bir kurumun verisi başka bir kuruma hiçbir yoldan görünmez (H1).
- Karne rakamları saklanmaz; her zaman kaynak kayıtlardan hesaplanır (K10).

## Sensitive areas

- **H1 — Kiracı izolasyonu** (`org_id` sınırı): kurumlar arası her sızıntı. Kural ve katmanlar:
  `docs/security.md`, Kiracı izolasyonu.
- **H2 — Kimlik doğrulama ve yetkilendirme:** giriş (e-posta + parola, Google/Microsoft), oturum,
  4 rol ve yetki matrisi.
- **H3 — Kişisel veriler (KVKK):** kullanıcı ad/e-postası, müşteri iletişim bilgileri, Excel içe
  aktarımla gelen kişi verisi.

Bilinçli olarak hassas alan **değil**: karne ve para hesapları — ürünün neredeyse tamamı tutarlara
dokunur ve bunlar resmi muhasebe değil yönetim rakamlarıdır. Para doğruluğu V1–V2, kural birim
testleri ve QA'nın para kriterlerindeki zorunlu "bilerek bozma" adımıyla korunur.
