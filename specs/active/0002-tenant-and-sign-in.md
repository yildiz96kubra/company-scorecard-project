# Spec 0002 — Kurum (kiracı) yapısı ve oturum açma

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0002-plan.md`
- Self-critique: done

## Intent
Şirket Karnesi'nin her ekranı bir kuruma ait veriyle çalışacak; bu yüzden önce bir şirketin kendi
alanını açabilmesi ve sahibinin güvenle giriş yapabilmesi gerekiyor. Bu spec'ten sonra bir şirket
kendini kaydeder (kaydı yapan kişi `sahip` olur), e-posta ve parolayla giriş yapar, oturumu güvenle
sürer ve yalnız kendi kurumunun verisini görür; başka bir kurumun verisi ne ekranda ne API'de
hiçbir yoldan görünmez. Başarı: pilot şirket kaydolur ve giriş yapar; iki kurum arasında sızıntı
olmadığı uygulama ve veritabanı düzeyindeki testlerle kanıtlanır. Bilinçli olarak YAPILMAYAN:
kullanıcı daveti ve rol yönetimi, Google/Microsoft ile giriş, e-posta doğrulama ve parola
sıfırlama (ayrı spec'ler), iş ekranları, kurum ayarlarının değiştirilmesi.

## Requirements
- R1: Kayıt — bir kişi kurum adı, ad soyad, e-posta, parola ve para birimiyle (TRY varsayılan;
  TRY, USD, EUR) yeni bir kurum oluşturur. Başarılı kayıt kurumu ve kullanıcıyı oluşturur,
  kullanıcıyı o kurumun `sahip`'i yapar, oturumu açar ve uygulamanın açılış sayfasına götürür.
- R2: Yeni kurumun mali yıl başlangıcı Ocak, saat dilimi `Europe/Istanbul` olur; para birimi
  kayıttan sonra değiştirilemez (K12).
- R3: Kayıt alanları doğrulanır: kurum adı ve ad soyad zorunlu (baştaki/sondaki boşluk kırpıldıktan
  sonra 1–100 karakter); e-posta geçerli biçimde; parola en az 12, en fazla 128 karakter, zorunlu
  karakter türü yok. Her hata ilgili alanın altında Türkçe gösterilir; hiçbir alan kaybolmaz
  (parola hariç, kullanıcının girdiği değerler korunur).
- R4: E-posta büyük/küçük harf duyarsızdır ve baştaki/sondaki boşluk kırpılır. Bir e-posta yalnız
  bir kullanıcıya ve dolayısıyla tek bir kuruma ait olabilir; kayıtlı bir e-postayla kayıt
  reddedilir ve "Bu e-posta ile bir hesap var" uyarısı gösterilir.
- R5: Yeni hesabın e-postası "doğrulanmamış" olarak kaydedilir; bu spec'te bu işaret davranışı
  değiştirmez (doğrulama ayrı spec'te; backlog).
- R6: Giriş — kullanıcı e-posta ve parolayla giriş yapar. Bilgiler hatalıysa hangi alanın yanlış
  olduğu söylenmeden "E-posta veya parola hatalı" gösterilir; kayıtlı olmayan e-posta da aynı
  mesajı alır.
- R7: Kilitleme — aynı hesaba art arda 5 hatalı parola denemesinden sonra hesap 15 dakika
  kilitlenir; kilitliyken doğru parola da reddedilir ve "Hesap geçici olarak kilitlendi" gösterilir.
  Başarılı giriş hatalı deneme sayacını sıfırlar.
- R8: Deneme sınırı — aynı istemciden kısa sürede çok fazla giriş veya kayıt denemesi geldiğinde
  istek reddedilir ve "Çok fazla deneme" gösterilir. Sınır istemci (IP) başınadır: giriş için
  dakikada 10 deneme, kayıt için saatte 5 deneme.
- R9: Oturum — oturum 12 saat hareketsizlikten sonra sona erer (her kullanımda süre yenilenir).
  "Beni hatırla" seçilirse oturum tarayıcı kapansa da 14 gün sürer. "Çıkış yap" oturumu bu
  cihazda hemen bitirir ve giriş ekranına götürür; kullanıcının başka cihazlardaki oturumları
  sürer ("tüm cihazlardan çık" parola değiştirme spec'inde).
- R10: Varsayılan ret — giriş yapmamış biri uygulama ekranlarını ve verisini göremez; uygulamanın
  bir adresini açarsa giriş ekranına yönlendirilir ve girişten sonra açmak istediği sayfaya döner.
  Oturumsuz erişilebilen yalnız giriş, kayıt ve sağlık kontrolüdür. Oturumu açıkken giriş veya
  kayıt ekranını açan kullanıcı uygulamaya yönlendirilir.
- R11: Giriş sonrası kabukta başlık çubuğu kullanıcının adını, kurumunun adını ve rolünü gösterir
  ve "Çıkış yap" sunar. Spec 0001'in "Sistem durumu" sayfası aynen kalır, ama artık yalnız giriş
  yapmış kullanıcılara görünür; ilk girişte kurumun oluşturulduğunu bildiren bir hoş geldiniz
  notu görünür.
- R12: Kiracı izolasyonu (H1) — her kullanıcı yalnız kendi kurumunun verisini görür. Hangi kuruma
  ait olunduğu yalnız oturumdan belirlenir; adres, sorgu dizesi veya istek gövdesindeki bir kurum
  bilgisi bunu değiştiremez. Başka bir kurumun kaydı istendiğinde "bulunamadı" (404) döner;
  kaydın var olduğu da sızmaz. Koruma iki katmandır: uygulama ve veritabanı; uygulama katmanı
  atlansa bile veritabanı başka kurumun satırını döndürmez.
- R13: Dört rol (`sahip`, `satış`, `finans`, `görüntüleyici`) tanımlıdır ve her kullanıcının tam
  olarak bir rolü vardır; bu spec'te kullanıcı yalnız kayıtla ve `sahip` olarak oluşur. Yetki
  matrisinin işlemleri ilgili iş spec'lerinde uygulanır.
- R14: Kişisel veri (H3) — parola yalnız geri döndürülemez özet olarak saklanır; parola ve parola
  özeti hiçbir yere yazılmaz, e-posta adresleri loglarda maskelenir. Hata yanıtları iç ayrıntı
  içermez (`docs/conventions.md`, H-2).
- R15: Uygulamanın sürümü 0.2.0 olur.

## User experience
- Flow (kayıt): kullanıcı uygulamayı açar → oturumu yoksa giriş ekranına gelir → "Kurum
  oluşturun" bağlantısıyla kayıt ekranına geçer → formu doldurur → "Kurumu oluştur" → hoş
  geldiniz notuyla Sistem durumu sayfasına girer.
- Flow (giriş): giriş ekranı → e-posta, parola, isteğe bağlı "Beni hatırla" → "Giriş yap" →
  açmak istediği sayfa (yoksa Sistem durumu). "Çıkış yap" → giriş ekranı.
- States:
  - Giriş — boş: e-posta ve parola alanları, "Beni hatırla (14 gün)", "Giriş yap", kayıt bağlantısı.
  - Giriş — gönderiliyor: alanlar ve düğme etkisiz, düğme "Giriş yapılıyor…", meşgul bildirilir.
  - Giriş — hatalı: kırmızı uyarı "E-posta veya parola hatalı", e-posta değeri korunur, parola boşalır.
  - Giriş — kilitli: kırmızı uyarı "Hesap geçici olarak kilitlendi" + 15 dakika bilgisi.
  - Giriş — çok deneme: kırmızı uyarı "Çok fazla deneme" + beklemesi gerektiği bilgisi.
  - Kayıt — boş: kurum adı, ad soyad, e-posta, parola (12 karakter ipucu), para birimi (TRY
    seçili, sonradan değişmeyeceği notu), "Kurumu oluştur", giriş bağlantısı.
  - Kayıt — gönderiliyor: alanlar ve düğme etkisiz, meşgul bildirilir.
  - Kayıt — alan hataları: hatalı her alan kırmızı çerçeveli, altında hata metni.
  - Kayıt — e-posta kayıtlı: kırmızı uyarı "Bu e-posta ile bir hesap var" + giriş önerisi.
  - Kayıt — çok deneme: giriştekiyle aynı uyarı.
  - Giriş sonrası: kabuk; başlıkta ad, kurum adı, rol rozeti, "Çıkış yap"; ilk girişte hoş geldiniz notu.
  - Oturum süresi doldu: sonraki işlemde giriş ekranı; girişten sonra aynı sayfaya dönüş.
  - Boş: yok — veri listelenmez. Yetkisiz: oturumsuz her adres giriş ekranına gider (R10).
- Design reference: https://claude.ai/artifact/VHZS19H7cQRtFswv72H6SF — version 1797072112-8fac
  (ADR 0002; "MOCKUP DURUMU" seçicisi yalnız mockup'a aittir. Giriş ekranları masaüstü içindir,
  `docs/domain.md` v1 kapsamı. Mockup'ta "Kayıt — gönderiliyor" ve "Kayıt — çok deneme" ayrıca
  çizilmedi; girişteki karşılıklarıyla aynı görünür.)
- Accessibility: her alanın görünür `label`'ı var; hatalı alan `aria-invalid` taşır ve hata metni
  alana bağlıdır; uyarı kutuları `role="alert"`; gönderim sırasında düğme `aria-busy`; Tab sırası
  görsel sıradır, Enter formu gönderir; düğmeler ve onay kutusu en az 44 px; parola alanı
  tarayıcının parola yöneticisiyle çalışır (`autocomplete`); metin kontrastı ≥ 4.5:1.

## Constraints & out of scope
- Kurallar: `docs/security.md` (AuthN/AuthZ, Kiracı izolasyonu, Personal data); mimari Y5'teki
  sistem bileşeni bu spec'te adlandırılır (`docs/architecture.md`).
- Performans: kurum başına ≤ 10 kullanıcı (brief); giriş ve kayıt yanıtı olağan koşulda < 2 sn.
- Spec 0001'in sağlık kontrolü (`/api/health`) oturumsuz kalır; Sistem durumu sayfası artık oturum
  ister (bilinçli davranış değişikliği).
- OUT OF SCOPE: kullanıcı daveti, kullanıcı ve rol yönetimi; Google/Microsoft ile giriş; e-posta
  doğrulama ve parola sıfırlama (e-posta sağlayıcısı seçilmedi); parola değiştirme; kurum
  ayarlarını değiştirme; bir kullanıcının birden fazla kurumda olması; SSO (v2); kurum silme ve
  veri silme yöntemi; güvenlik başlıkları (B-9); iş ekranları ve iş verisi.
- Sensitive area: H1, H2, H3 — kiracı izolasyonu, kimlik doğrulama ve yetkilendirme, kullanıcı kişisel verisi.
- Split: clarify'da bölündü (davet ve rol yönetimi, Google/Microsoft girişi, e-posta doğrulama ve
  parola sıfırlama ayrı spec'ler). Kalan kapsam 18 kriterle bir arada tutuldu — insan, 2026-12-12:
  kayıt, giriş ve izolasyon ayrı sevk edilemez; kilitleme ve deneme sınırı girişin güvenlik ön koşulu.
- Hesap varlığının sızması (bilinçli kabul, insan, 2026-12-12): kayıt "bu e-posta ile hesap var"
  der ve kilit mesajı yalnız var olan hesapta görünür; e-posta doğrulaması olmadan önlenemez,
  deneme sınırı riski azaltır. Giriş hatası ise kayıtlı olmayan e-postada da aynıdır (R6).

## Acceptance criteria
- [ ] AC-1 — Geçerli bilgilerle kayıt kurumu oluşturur, kullanıcıyı `sahip` yapar, oturumu açar ve
  hoş geldiniz notuyla Sistem durumu sayfasını gösterir; kurumun para birimi seçilen, mali yıl
  başı Ocak, saat dilimi `Europe/Istanbul`'dur.
- [ ] AC-2 — Kayıt sınırları: boş (yalnız boşluk) kurum adı ve ad soyad reddedilir; 100 karakter
  kabul, 101 reddedilir; geçersiz e-posta reddedilir; 11 karakterlik parola reddedilir, 12 ve 128
  kabul, 129 reddedilir; her hata kendi alanının altında görünür ve parola dışındaki değerler
  korunur.
- [ ] AC-3 — Kayıtlı bir e-postayla (büyük/küçük harf ve boşluk farkıyla da) kayıt reddedilir,
  "Bu e-posta ile bir hesap var" görünür ve ikinci kurum oluşmaz.
- [ ] AC-4 — Doğru e-posta (büyük/küçük harf farkıyla da) ve parolayla giriş oturumu açar ve
  kullanıcıyı Sistem durumu sayfasına götürür; başlıkta ad, kurum adı, `SAHİP` rozeti ve "Çıkış
  yap" görünür.
- [ ] AC-5 — Yanlış parola ve kayıtlı olmayan e-posta aynı "E-posta veya parola hatalı" mesajını
  alır; e-posta korunur, parola boşalır.
- [ ] AC-6 — Art arda 5 hatalı parola denemesinden sonra 6. denemede doğru parola da reddedilir ve
  "Hesap geçici olarak kilitlendi" görünür; 15 dakika sonra doğru parola kabul edilir; 4 hatalı
  denemeden sonra başarılı giriş sayacı sıfırlar.
- [ ] AC-7 — Aynı istemciden dakikada 10'u aşan giriş ve saatte 5'i aşan kayıt denemesi reddedilir ve "Çok fazla deneme"
  görünür; sınır penceresi geçince yeniden kabul edilir.
- [ ] AC-8 — Gönderim sürerken giriş ve kayıt formlarının alanları ve düğmesi etkisizdir, düğme
  meşgul olarak işaretlenir; çift tıklama ikinci istek göndermez.
- [ ] AC-9 — Oturum 12 saat hareketsizlikten sonra sona erer, kullanımla yenilenir; "Beni hatırla"
  ile tarayıcı kapanıp açıldığında oturum sürer (14 güne kadar), onsuz sürmez.
- [ ] AC-10 — "Çıkış yap" oturumu bitirir ve giriş ekranına götürür; aynı tarayıcıda geri tuşu veya
  eski adres korunan içeriği göstermez.
- [ ] AC-11 — Oturumsuz biri uygulamanın bir adresini açtığında giriş ekranına gider ve girişten
  sonra o adrese döner; oturumsuz API isteği 401 alır ve veri dönmez; giriş, kayıt ve sağlık
  kontrolü oturumsuz çalışır; oturumu açıkken giriş/kayıt ekranını açan uygulamaya yönlendirilir.
- [ ] AC-12 — İki kurumda (A ve B) A'nın kullanıcısı B'nin kurum ve kullanıcı kayıtlarını hiçbir
  uç noktadan okuyamaz: B'nin kaydı istendiğinde 404 döner ve gövde varlığını sızdırmaz; adres,
  sorgu dizesi veya gövdeye B'nin kurum kimliği konması sonucu değiştirmez.
- [ ] AC-13 — Veritabanı katmanı: uygulamanın veritabanı kullanıcısıyla, kurum bağlamı A'ya
  ayarlıyken doğrudan SQL B'nin hiçbir satırını döndürmez ve B'ye yazamaz; bağlam ayarlanmamışsa
  hiçbir kiracı satırı dönmez; uygulama kullanıcısı satır güvenliğini kapatamaz.
- [ ] AC-14 — Her kullanıcının tam bir rolü vardır; kayıtla oluşan kullanıcının rolü `sahip`'tir;
  tanımlı roller tam olarak dördüdür.
- [ ] AC-15 — Parola düz metin olarak hiçbir yerde saklanmaz; kayıt, giriş ve hata akışlarında
  loglarda parola, parola özeti veya maskesiz e-posta görünmez; hiçbir hata yanıtı iç ayrıntı
  (stack trace, SQL, bağlantı bilgisi) içermez.
- [ ] AC-16 — Erişilebilirlik: giriş ve kayıt formlarında her alanın etiketi var, hatalı alan
  `aria-invalid` ve bağlı hata metni taşır, uyarılar `role="alert"`, Tab sırası görsel sıra,
  Enter gönderir.
- [ ] AC-17 — Ekranlar mockup sürümü 1797072112-8fac'teki durumlarla örtüşür (giriş: boş,
  gönderiliyor, hatalı, kilitli, çok deneme; kayıt: boş, alan hataları, e-posta kayıtlı; giriş
  sonrası kabuk).
- [ ] AC-18 — Uygulama sürümü 0.2.0'dır; menü altı ve sağlık yanıtı aynı numarayı gösterir.

## Definition of Done
- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated if behavior or architecture changed
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
