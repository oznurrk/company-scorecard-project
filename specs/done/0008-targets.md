# Spec 0008 — Hedef

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0008-plan.md`
- Self-critique: done

## Intent

Sahip, kurumun aylık tahsilat hedefini koymak ve değiştirmek ister. Başarı: her ay için bir hedef durur; tutar değişince tarihçede kim, ne zaman ve eski tutar görünür; gerçekleşme elle girilmez. Finans, satış ve görüntüleyici hedefi okur, yazamaz. Bu iş kasıtlı olarak karne karşılaştırması, çeyrek ve yıl roll-up, elle çeyrek hedefi, geçen yıl gerçekleşmesi, Excel, e-posta ve silmeyi içermez. Karşılaştırma ve roll-up karne spec’ine kalır.

## Requirements

1. Giriş yapmış sahip, kendi kurumunda aylık hedef oluşturur. Dönem zorunludur ve `YYYY-MM` biçimindedir; geçmiş ve gelecek ay kabul edilir. Boş dönem, `2026-13`, `2026-00`, `2026-1` ve `2026/12` reddedilir. Tutar zorunludur: KDV hariç, kuruşsuz tam sayı, 1 ile 999999999 arasındadır; 1 ve 999999999 kabul edilir. Girişte bin ayracı kabul edilir; kuruş reddedilir. Bir ayda tek hedef vardır; aynı aya ikinci kayıt reddedilir. İlk kayıt tarihçe satırı yazmaz. Kural bozulursa hedef oluşmaz ve formda alert vardır. Gerçekleşme bu ekranda girilmez ve gösterilmez.
2. Sahip kendi kurumundaki hedefin tutarını değiştirebilir. Dönem değişmez. Düzeltmede aynı tutar kuralı geçerlidir. Tutar değişince tarihçeye kişinin görünen adı, Europe/Istanbul takvim günü ve saati ile eski tutar eklenir; e-posta yazılmaz; tarihçe satırı silinmez. Eski tutar bin ayracıyla görünür. Aynı tutarla kayıt tarihçe yazmaz. Aynı anda iki değişiklik olursa sonra yazılan tarihçe satırı üsttedir. Geçersiz düzeltmede formda alert vardır; listedeki eski tutar durur. Hedef silinmez.
3. Hedef listesi kurumun hedeflerini döneme göre yeniden eskiye gösterir. Her satır dönem ve tutarı gösterir. Tutar bin ayracıyla görünür. Hedef yokken liste “Henüz hedef yok.” der. Sahip “Yeni hedef” eylemini görür. Finans, satış ve görüntüleyici bu eylemi görmez. Bir ay açılınca o ayın tarihçesi yeniden eskiye görünür; tarihçe yokken tarihçe boş kalır.
4. Finans, satış ve görüntüleyici hedef listesini ve tarihçeyi okur; hedef oluşturamaz ve değiştiremez.
5. Bir kurumun kullanıcısı başka kurumun hedefinin dönemini, tutarını ve tarihçesini göremez ve değiştiremez.
6. Giriş yapmamış kişi hedef listesini ve hedef oluşturmayı açamaz.
7. Müşteri ekranında “Henüz müşteri yok.”, teklif hattında “Açık teklif yok.”, iş listesinde “Henüz iş yok.” ve gider listesinde “Henüz gider yok.” durur. Girişten sonra müşteri listesinde “Hedefler” görünür; karne kahraman sayıları görünmez. Hedef ekranına kenar çubuğundaki “Hedefler” ile geçilir.

## User experience

- Flow: Giriş yapmış kişi “Hedefler”e gelir → hedef yoksa boş cümleyi görür → sahip “Yeni hedef” der → dönem ve tutar girer → kayıt listede görünür. Varsa satıra basıp tutarı düzeltir → liste yeni tutarı gösterir → ay açılınca tarihçe görünür.
- States:
  - **Liste:** empty (“Henüz hedef yok.”), loading, error (yığın yok), success (dönem, tutar). no permission: finans, satış ve görüntüleyici “Yeni hedef” görmez.
  - **Hedef formu:** empty (Dönem ve Tutar etiketleri), loading (gönderiliyor), error (dönem veya tutar kuralı; alert), success (listeye döner). no permission yok; yazma yetkisi olmayan kişi forma girmez.
  - **Tarihçe:** empty (satır yok), success (kim, ne zaman, eski tutar). loading ve error liste ile aynıdır.
- Design reference: none — the flow above is the design.
- Accessibility: alan etiketleri görünür; hata `role="alert"`; yükleniyor `role="status"`; form klavye ile tamamlanır; hedef dönemi başlık düzeyindedir.

## Constraints & out of scope

- Sensitive area: Para ve hedef; Çok kiracılı izolasyon; Kimlik ve yetki
- OUT OF SCOPE: gerçekleşme girişi, hedef→gerçekleşme karşılaştırması, çeyrek ve yıl roll-up, elle çeyrek hedefi, geçen yıl gerçekleşmesi, karne hesabı, gelir−gider toplamı, tekrar kuralı, Excel, PDF, silme, arama, e-posta, tam EventLog (B-12).
- Split: önerildi — karne karşılaştırması ve roll-up ayrı spec; bu spec aylık hedef kaydı, liste ve tarihçe. Kabul: oznurrk, 2026-12-20, önerilerin tümü.

## Acceptance criteria

- [x] AC-1 — Sahip hedef oluşturur; liste dönem ve bin ayraçlı tutarı gösterir; “Henüz hedef yok.” kalkar. Geçmiş ve gelecek ay kabul edilir. 1 ve 999999999 kabul edilir. İlk kayıt tarihçe satırı yazmaz.
- [x] AC-2 — 0, kuruş, 1000000000, boş dönem, `2026-13`, `2026-00`, `2026-1`, `2026/12` veya aynı aya ikinci kayıt reddedilir; satır eklenmez; formda alert vardır. Bin ayraçlı tutar kabul edilir.
- [x] AC-3 — Sahip tutarı değiştirir; liste yeni tutarı gösterir; tarihçede görünen ad, Europe/Istanbul günü ve saati ile bin ayraçlı eski tutar durur; e-posta durmaz. Aynı tutarla kayıt tarihçe yazmaz. Sonra yazılan tarihçe satırı üsttedir. Geçersiz düzeltmede alert vardır; listedeki eski tutar durur. Silme eylemi yoktur. Dönem değişmez.
- [x] AC-4 — Finans, satış ve görüntüleyici yazamaz; listeyi ve tarihçeyi okur; “Yeni hedef” görmez.
- [x] AC-5 — Başka kurumun kullanıcısı hedefin dönemini, tutarını ve tarihçesini göremez.
- [x] AC-6 — Giriş yapmamış kişi listeyi ve oluşturmayı açamaz.
- [x] AC-7 — Hedef yokken “Henüz hedef yok.” durur; sahip “Yeni hedef” görür.
- [x] AC-8 — Liste yüklenirken loading, hata varken yığınsız alert vardır.
- [x] AC-9 — Form boşken Dönem ve Tutar etiketleri görünür; gönderilirken loading vardır.
- [x] AC-10 — “Henüz müşteri yok.”, “Açık teklif yok.”, “Henüz iş yok.” ve “Henüz gider yok.” durur; girişten sonra “Hedefler” görünür; karne kahraman sayıları görünmez; “Hedefler” hedef listesine geçer.

## Definition of Done

- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 1 |
| Fix rounds | 0 |
| Review findings: real / noise / deferred | 0 / 0 / 0 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
