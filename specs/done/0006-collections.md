# Spec 0006 — Tahsilat

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0006-plan.md`
- Self-critique: done

## Intent

Sahip ve finans, gelir planındaki bekleyen satırı tahsil edildi işaretlemek ister. Başarı: BEKLIYOR satır TAHSIL_EDILDI olur; tahsil tarihi ve isteğe bağlı not durur; kısmi tahsilat yoktur; geciken satır hesaplanarak görünür ve ayrı durum yazılmaz; başka kurumun satırı görünmez; satış ve görüntüleyici yazamaz. Bu iş kasıtlı olarak gider, hedef, karne hesabı, Excel, fatura ve kısmi tahsilatı içermez. Karne ve hedef bir sonraki zincire kalır.

## Requirements

1. Giriş yapmış sahip veya finans, kendi kurumundaki AKTİF veya TAMAMLANDI işin BEKLIYOR gelir satırını tahsil eder. Satır TAHSIL_EDILDI olur. Satır tutarı değişmez. Tahsil formu tutar alanı taşımaz. Kısmi tahsilat yoktur. Tahsil tarihi zorunlu bir takvim günüdür; boş bırakılırsa Europe/Istanbul içindeki bugün kullanılır. Gelecek gün reddedilir. Geçmiş günün alt sınırı yoktur; herhangi geçmiş takvim günü kabul edilir. Geçersiz takvim günü reddedilir. Bugün Europe/Istanbul takvim gününe göredir. Not isteğe bağlıdır: baştaki ve sondaki boşluk atılır; yalnız boşluk not yok sayılır; doluysa 200 karakter kabul edilir, 201 reddedilir. İPTAL işte tahsil reddedilir. Zaten TAHSIL_EDILDI satır yeniden tahsil edilmez. Çift gönderimde ikinci tahsil reddedilir; tek TAHSIL_EDILDI kalır. Reddedilirse formda alert vardır; satır durumu, tarihi ve notu değişmez.
2. Sahip veya finans AKTİF veya TAMAMLANDI işte TAHSIL_EDILDI satırı geri alır. Satır BEKLIYOR olur; tarih ve not silinir. BEKLIYOR satırın geri alınması reddedilir. İPTAL işte geri alma reddedilir. Reddedilirse alert vardır; satır değişmez.
3. Gelir planı satırı dönem, planlanan tutar ve durumu gösterir. Tutar bin ayracıyla görünür. TAHSIL_EDILDI satır tahsil tarihini ve doluysa notu gösterir. BEKLIYOR satırın dönemi Europe/Istanbul içindeki bu aydan önceyse satırda GECİKTİ yazısı görünür. GECİKTİ kayıtlı durum değildir; satır BEKLIYOR kalır. Bu ayın BEKLIYOR satırı ve TAHSIL_EDILDI satır GECİKTİ göstermez. Saat 2026-12-19 Europe/Istanbul iken 2026-11 BEKLIYOR satır GECİKTİ gösterir; 2026-12 BEKLIYOR satır göstermez.
4. Satış ve görüntüleyici gelir planını, tahsil tarihini, notu ve GECİKTİ yazısını okur; tahsil edemez ve geri alamaz. “Tahsil et” ve “Geri al” eylemlerini görmez. Sahip ve finans bu eylemleri görür.
5. Bir kurumun kullanıcısı başka kurumun gelir satırını, tahsil tarihini ve notunu göremez ve değiştiremez.
6. Giriş yapmamış kişi tahsil etmeyi ve geri almayı açamaz.
7. İş listesinin boş cümlesi, “Yeni iş” davranışı, müşteri ekranında “Henüz müşteri yok.” ve teklif hattında “Açık teklif yok.” durur. İş ekranına kenar çubuğundaki “İşler” ile geçilir.

## User experience

- Flow: Giriş yapmış kişi “İşler”e gelir → bir işin gelir planını açar → sahip veya finans BEKLIYOR satırda “Tahsil et” der → tarih ve isteğe bağlı not girer → satır TAHSIL_EDILDI olur ve tarih görünür. Gerekirse “Geri al” ile satır yeniden BEKLIYOR olur. Dönemi geçmiş BEKLIYOR satırda GECİKTİ yazısı durur.
- States:
  - **Gelir planı:** loading, error (yığın yok), success (dönem, tutar, durum; tahsilde tarih ve varsa not; gecikmede GECİKTİ). no permission: satış ve görüntüleyici “Tahsil et” ve “Geri al” görmez.
  - **Tahsil formu:** empty (Tarih ve Not etiketleri), loading (gönderiliyor), error (tarih veya not kuralı; alert), success (plana döner; satır TAHSIL_EDILDI). no permission yok; yazma yetkisi olmayan kişi forma girmez.
- Design reference: none — the flow above is the design.
- Accessibility: alan etiketleri görünür; hata `role="alert"`; yükleniyor `role="status"`; form klavye ile tamamlanır; iş kimliği başlık düzeyindedir.

## Constraints & out of scope

- Sensitive area: Para ve hedef; Çok kiracılı izolasyon; Kimlik ve yetki
- OUT OF SCOPE: kısmi tahsilat, gider, hedef, karne hesabı, gerçekleşme toplamı, fatura, KDV, Excel, PDF, silme, arama, e-posta, planın sonradan değiştirilmesi, GECİKTİ’nin kayıtlı durum yapılması.
- Split: önerildi — karne ayrı spec; bu spec tahsil, geri alma ve geciken görünüm. AC sayısı 8–10’u aşar çünkü tahsil, geri alma, yetki ve gecikme aynı zincirdir. Kabul: oznurrk, 2026-12-19, önerilerin tümü.

## Acceptance criteria

- [x] AC-1 — Sahip, AKTİF işin BEKLIYOR satırını tahsil eder; satır TAHSIL_EDILDI olur, tutar değişmez, tarih ve varsa not planda görünür. Boş tarih Europe/Istanbul bugününü yazar. Geçmiş tarih kabul edilir. TAMAMLANDI işte de tahsil edilir. Form tutar alanı taşımaz.
- [x] AC-2 — Gelecek tarih, geçersiz takvim günü, 201 karakter not, İPTAL iş veya ikinci tahsil reddedilir; satır değişmez; formda alert vardır. 200 karakter not kabul edilir. Yalnız boşluk not yok sayılır.
- [x] AC-3 — Sahip TAHSIL_EDILDI satırı geri alır; satır BEKLIYOR olur, tarih ve not silinir. BEKLIYOR satırın geri alınması ve İPTAL işte geri alma reddedilir. TAMAMLANDI işte geri alma kabul edilir.
- [x] AC-4 — Saat 2026-12-19 iken 2026-11 BEKLIYOR satır GECİKTİ gösterir ve BEKLIYOR kalır. 2026-12 BEKLIYOR satır ve TAHSIL_EDILDI satır GECİKTİ göstermez.
- [x] AC-5 — Finans AKTİF ve TAMAMLANDI işte tahsil eder ve geri alır. Satış ve görüntüleyici yazamaz; planı, tarihi, notu ve GECİKTİ yazısını okur; “Tahsil et” ve “Geri al” görmez.
- [x] AC-6 — Başka kurumun kullanıcısı satırın tutarını, tahsil tarihini ve notunu göremez.
- [x] AC-7 — Giriş yapmamış kişi tahsil etmeyi ve geri almayı açamaz.
- [x] AC-8 — Plan yüklenirken loading, hata varken yığınsız alert vardır.
- [x] AC-9 — Tahsil formu boşken Tarih ve Not etiketleri görünür; gönderilirken loading vardır.
- [x] AC-10 — “Henüz iş yok.”, “Henüz müşteri yok.” ve “Açık teklif yok.” durur; “İşler” iş listesine geçer.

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
| Fix rounds | 2 |
| Review findings: real / noise / deferred | 6 / 1 / 1 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
