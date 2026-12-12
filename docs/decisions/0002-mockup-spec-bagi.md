# ADR 0002 — Arayüzlü her spec, brief'in görsel diline uygun bir Claude artifact mockup'ına bağlanır

- Status: Accepted
- Date: 2026-12-12

## Context
Brief (`sirket-karnesi-domain-brief.pdf`, s. 3–4) üç ekranın mockup'ını veriyor ve "bilgi mimarisi
korunmalıdır" diyor; Giderler ve Hedefler ekranlarının mockup'ı yok. ANEW-0008 kullanıcı
deneyimini spec'e koyuyor ve bir `Design reference` bağlantısı istiyor, ama tasarımı kimin ve
nerede ürettiğini söylemiyor. Ürün sahibi, her özelliğin brief'teki görsel örneğe uygun bir
mockup'la gelmesini ve bu mockup'ın Claude artifact olarak gösterilmesini istedi (bootstrap,
2026-12-12).

## Decision
Kullanıcı arayüzü olan her spec için Analist, ANALYZE'da brief'in görsel diline
(`docs/conventions.md`, "Arayüz görsel dili") uygun bir mockup'ı Claude artifact olarak üretir ve
spec'in `Design reference` satırına bağlantısını ve sürüm kimliğini yazar. Spec onayı o mockup
sürümünü tasarım hedefi yapar; VERIFY ekran görüntülerini bu sürümle karşılaştırır.

## Consequences
- **Kazanç:** her UI spec'inin somut, onaylı bir görsel hedefi olur; VERIFY ve SHIP'teki ekran
  görüntüsü karşılaştırması bir hedefe dayanır; brief'te olmayan ekranlar da aynı dili konuşur.
- **Kazanç:** yeni kapı veya segment yok — spec onayı mockup onayıdır (ANEW-0008 ile uyumlu).
- **Bedel:** ANALYZE uzar; her UI spec'i bir mockup üretimi ister.
- **Bedel:** tasarım hedefi depo dışında (artifact) yaşar; erişim ve kalıcılık Claude artifact
  hizmetine bağlıdır. Sürüm kimliği onaylanan hali sabitler, ama artifact silinirse hedef kaybolur.
- **Bedel:** mockup değişikliği spec revizyonu gerektirir; tasarım üzerinde serbest yineleme
  spec onayından önce yapılmalıdır.

## Alternatives considered
- **Mockup'ı depoya koymak (HTML/PNG):** kalıcı ve sürümlü olurdu, ama ANEW-0006 ("evidence is
  referenced, not stored") ve ANEW-0008 ("designs are linked, never copied") ile çelişir. Kaybetti.
- **Ayrı bir tasarım segmenti / kapısı:** ANEW-0008'in reddettiği seçenek; doğrulanamayan bir
  aşama ekler. Kaybetti.
- **Yalnız brief mockup'larına atıf:** beş ekranın ikisinde mockup yok ve durumlar (boş, hata,
  yetkisiz) hiç çizilmemiş; VERIFY'ın karşılaştıracağı hedef eksik kalır. Kaybetti.

## Revisit triggers
- Bir tasarımcı veya ayrı bir tasarım aracı (Figma vb.) projeye katılır.
- Artifact bağlantıları erişilemez hale gelir veya ekip dışı paydaşlarla paylaşım sorun olur.
- Mockup üretimi ANALYZE'ı belirgin biçimde yavaşlatır.
