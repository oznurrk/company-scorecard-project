# Spec 0003 — Müşteri kartı

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0003-plan.md`
- Self-critique: done

## Intent

Satış ve sahip, tekliflerin bağlanacağı hafif müşteri kartını kendi kurumunda tutmak ister. Başarı: kurumun müşterileri unvanla listelenir, kart açılır ve düzeltilir; başka kurumun kartı görünmez; finans ve görüntüleyici kart yazamaz. Bu iş kasıtlı olarak teklif, iş, gelir, gider, hedef, karne hesabı, Excel, arama, birleştirme ve silmeyi içermez.

## Requirements

1. Giriş yapmış sahip veya satış, unvan ile müşteri kartı oluşturur. Unvan zorunludur: baştaki ve sondaki boşluk atılır, kalan 1–200 karakterdir. Dışı reddedilir ve kart oluşmaz.
2. İletişim isteğe bağlıdır. Boş kalabilir. Doluysa baştaki ve sondaki boşluk atılır ve en çok 200 karakterdir. Etiketler isteğe bağlıdır: en çok 8 etiket, her biri boşlukları atıldıktan sonra 1–40 karakter. Boş etiket parçası düşer. Aynı kartta yinelenen etiket bir kez durur. 8’den fazla veya 40 karakteri aşan etiket kaydı reddeder ve kart oluşmaz.
3. Aynı unvandan ikinci kart açılabilir. Kart silinmez ve başka kartla birleştirilmez.
4. Sahip ve satış, kendi kurumundaki kartın unvanını, iletişimini ve etiketlerini değiştirebilir. Finans ve görüntüleyici kart oluşturamaz ve değiştiremez; listedeki kartları okuyabilir.
5. Bir kurumun kullanıcısı, başka kurumun kartının unvanını, iletişimini ve etiketlerini göremez ve değiştiremez.
6. Giriş yapmamış kişi müşteri listesini açamaz ve kart oluşturamaz.
7. Müşteri yokken liste “Henüz müşteri yok.” der. Sahip ve satış “Yeni müşteri” eylemini görür. Finans ve görüntüleyici bu eylemi görmez. Karne rakamı, teklif sayısı ve “teklif hattı” yoktur.
8. Kartlar unvana göre A’dan Z’ye sıralanır.

## User experience

- Flow: Giriş yapmış kişi müşteri listesine gelir → müşteri yoksa boş cümleyi görür → sahip veya satış “Yeni müşteri” der → unvan, iletişim ve etiketleri girer → kayıt listede görünür. Varsa unvana basıp kartı düzeltir → liste yeni unvanı gösterir.
- States:
  - **Liste:** empty (“Henüz müşteri yok.”), loading, error (yığın yok), success (unvanlar). no permission: finans ve görüntüleyici “Yeni müşteri” görmez.
  - **Kart formu:** empty (alan etiketleri), loading (gönderiliyor), error (unvan veya etiket kuralı; alert), success (listeye döner). no permission yok; yazma yetkisi olmayan kişi forma girmez.
- Design reference: none — the flow above is the design. Mevcut boş müşteri listesinin düzeni durur; bu spec ona “Yeni müşteri” ve unvan listesini ekler.
- Accessibility: alan etiketleri görünür; hata `role="alert"`; yükleniyor `role="status"`; form klavye ile tamamlanır; unvan başlık düzeyindedir.

## Constraints & out of scope

- Sensitive area: Çok kiracılı izolasyon; Kimlik ve yetki
- OUT OF SCOPE: Teklif, revizyon, iş, gelir planı, tahsilat, gider, hedef, karne hesabı, Excel, arama, silme, birleştirme, etkinlik geçmişi, davet.
- Split: önerilmedi — tek yetenek (müşteri kartı).

## Acceptance criteria

- [x] AC-1 — Sahip unvan ile kart oluşturur; liste bu unvanı gösterir ve “Henüz müşteri yok.” kalkar.
- [x] AC-2 — Boş veya 200 karakterden uzun unvan reddedilir; satır eklenmez; formda alert vardır.
- [x] AC-3 — Satış kart oluşturabilir. Finans ve görüntüleyici oluşturamaz, değiştiremez ve “Yeni müşteri” görmez.
- [x] AC-4 — Başka kurumun kullanıcısı kartın unvanını, iletişimini ve etiketlerini göremez.
- [x] AC-5 — Giriş yapmamış kişi listeyi ve oluşturmayı açamaz.
- [x] AC-6 — Sahip unvanı değiştirir; liste yeni unvanı gösterir.
- [x] AC-7 — Müşteri yokken metin “Henüz müşteri yok.” durur; sahip “Yeni müşteri” görür; karne rakamı ve teklif hattı yoktur.
- [x] AC-8 — İletişim boş kalabilir. Etiketler kaydolur ve kartta görünür. Sekizden fazla veya 40 karakterden uzun etiket reddedilir.
- [x] AC-9 — Liste yüklenirken loading, hata varken yığınsız alert vardır.
- [x] AC-10 — Form boşken Unvan, İletişim ve Etiketler etiketleri görünür; gönderilirken loading vardır.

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
