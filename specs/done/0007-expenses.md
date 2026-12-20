# Spec 0007 — Gider

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0007-plan.md`
- Self-critique: done

## Intent

Sahip ve finans, kurumun tek seferlik giderini tarih, kategori ve tutarla kaydetmek ister. Başarı: gider listelenir ve düzeltilebilir; başka kurumun gideri görünmez; satış ve görüntüleyici yazamaz. Bu iş kasıtlı olarak tekrar kuralı, aylık projeksiyon, hedef, karne hesabı, Excel, fatura, KDV ve silmeyi içermez. Tekrar ve karne bir sonraki zincire kalır.

## Requirements

1. Giriş yapmış sahip veya finans, kendi kurumunda gider oluşturur. Tarih zorunlu bir takvim günüdür; boş bırakılırsa Europe/Istanbul içindeki bugün kullanılır. Geçmiş ve gelecek gün kabul edilir; gelecek günün üst sınırı yoktur. Geçersiz takvim günü reddedilir. Bugün Europe/Istanbul takvim gününe göredir. Saat 2026-12-19T22:00:00Z iken boş tarih 2026-12-20 yazar. Kategori zorunludur ve yalnız şu değerlerden biridir: Kira, Maaş, Yazılım, Pazarlama, Diğer. Tutar zorunludur: KDV hariç, kuruşsuz tam sayı, 1 ile 999999999 arasındadır; 1 ve 999999999 kabul edilir. Girişte bin ayracı kabul edilir; kuruş reddedilir. Not alanı yoktur. Aynı takvim gününde birden fazla gider açılabilir. Kural bozulursa gider oluşmaz ve formda alert vardır.
2. Sahip veya finans kendi kurumundaki giderin tarihini, kategorisini ve tutarını değiştirebilir. Düzeltmede aynı tarih, kategori ve tutar kuralları geçerlidir. Geçersiz düzeltmede formda alert vardır; listedeki eski tarih, kategori ve tutar durur. Gider silinmez.
3. Gider listesi kurumun giderlerini tarihe göre yeniden eskiye gösterir. Aynı tarihte en son oluşturulan üsttedir. Her satır tarih, kategori ve tutarı gösterir. Tutar bin ayracıyla görünür. Gider yokken liste “Henüz gider yok.” der. Sahip ve finans “Yeni gider” eylemini görür. Satış ve görüntüleyici bu eylemi görmez.
4. Satış ve görüntüleyici gider listesini okur; gider oluşturamaz ve değiştiremez.
5. Bir kurumun kullanıcısı başka kurumun giderinin tarihini, kategorisini ve tutarını göremez ve değiştiremez.
6. Giriş yapmamış kişi gider listesini ve gider oluşturmayı açamaz.
7. Müşteri ekranında “Henüz müşteri yok.”, teklif hattında “Açık teklif yok.” ve iş listesinde “Henüz iş yok.” durur. Gider ekranına kenar çubuğundaki “Giderler” ile geçilir.

## User experience

- Flow: Giriş yapmış kişi “Giderler”e gelir → gider yoksa boş cümleyi görür → sahip veya finans “Yeni gider” der → tarih, kategori ve tutar girer → kayıt listede görünür. Varsa satıra basıp gideri düzeltir → liste yeni değerleri gösterir.
- States:
  - **Liste:** empty (“Henüz gider yok.”), loading, error (yığın yok), success (tarih, kategori, tutar). no permission: satış ve görüntüleyici “Yeni gider” görmez.
  - **Gider formu:** empty (Tarih, Kategori ve Tutar etiketleri), loading (gönderiliyor), error (tarih, kategori veya tutar kuralı; alert), success (listeye döner). no permission yok; yazma yetkisi olmayan kişi forma girmez.
- Design reference: none — the flow above is the design.
- Accessibility: alan etiketleri görünür; hata `role="alert"`; yükleniyor `role="status"`; form klavye ile tamamlanır; gider tarihi başlık düzeyindedir.

## Constraints & out of scope

- Sensitive area: Para ve hedef; Çok kiracılı izolasyon; Kimlik ve yetki
- OUT OF SCOPE: tekrar kuralı, aylık gider projeksiyonu, kurumun kategori yönetmesi, hedef, karne hesabı, gelir−gider toplamı, fatura, KDV, Excel, PDF, silme, arama, e-posta.
- Split: önerildi — tekrar kuralı ve karne ayrı spec; bu spec tek seferlik gider kaydı, liste ve düzeltme. Kabul: oznurrk, 2026-12-20, önerilerin tümü.

## Acceptance criteria

- [x] AC-1 — Sahip gider oluşturur; liste tarih, kategori ve bin ayraçlı tutarı gösterir; “Henüz gider yok.” kalkar. Boş tarih Europe/Istanbul bugününü yazar. `2026-12-19T22:00:00Z` iken boş tarih 2026-12-20 yazar. Geçmiş ve gelecek tarih kabul edilir. Aynı günde ikinci gider açılır. 1 ve 999999999 kabul edilir. Form not alanı taşımaz.
- [x] AC-2 — 0, kuruş, 1000000000, geçersiz takvim günü veya listede olmayan kategori reddedilir; satır eklenmez; formda alert vardır. Bin ayraçlı tutar kabul edilir.
- [x] AC-3 — Sahip tarihin, kategorinin veya tutarın birini değiştirir; liste yeni değeri gösterir. Geçersiz düzeltmede alert vardır; listedeki eski değer durur. Silme eylemi yoktur. Aynı tarihte en son oluşturulan üsttedir.
- [x] AC-4 — Finans gider oluşturur ve düzeltir. Satış ve görüntüleyici yazamaz; listeyi okur; “Yeni gider” görmez.
- [x] AC-5 — Başka kurumun kullanıcısı giderin tarihini, kategorisini ve tutarını göremez.
- [x] AC-6 — Giriş yapmamış kişi listeyi ve oluşturmayı açamaz.
- [x] AC-7 — Gider yokken “Henüz gider yok.” durur; sahip “Yeni gider” görür.
- [x] AC-8 — Liste yüklenirken loading, hata varken yığınsız alert vardır.
- [x] AC-9 — Form boşken Tarih, Kategori ve Tutar etiketleri görünür; gönderilirken loading vardır.
- [x] AC-10 — “Henüz müşteri yok.”, “Açık teklif yok.” ve “Henüz iş yok.” durur; “Giderler” gider listesine geçer.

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
| Review findings: real / noise / deferred | 0 / 2 / 0 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
