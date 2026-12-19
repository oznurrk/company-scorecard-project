# Spec 0004 — Teklif hattı

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0004-plan.md`
- Self-critique: done

## Intent

Satış ve sahip, müşteriye verdikleri teklifi kurum içinde durumlu bir hat olarak tutmak ister. Başarı: teklif taslak açılır, gönderilir, gerekirse yeni sürüm alır, kaybedilir veya vazgeçilir; açık teklifler yaşlarıyla listelenir; başka kurumun teklifi görünmez; finans ve görüntüleyici yazamaz. Bu iş kasıtlı olarak kazanma, iş açma, gelir planı, tahsilat, gider, hedef, karne, Excel ve PDF’i içermez. Kazanma, iş ve gelir planı bir sonraki spec’e kalır; iş henüz yoktur ve kazanılan teklif işsiz kalamaz.

## Requirements

1. Giriş yapmış sahip veya satış, kendi kurumundaki bir müşteriye teklif açar. Teklif taslak olarak doğar ve kurum içinde o yıl `TKF-YYYY-NNN` kimliğini alır; sıra 001’den başlar. Başlık zorunludur: baştaki ve sondaki boşluk atılır, kalan 1–200 karakterdir. Tutar zorunludur: KDV hariç, kuruşsuz tam sayı, 1 ile 999999999 arasındadır. Girişte bin ayracı kabul edilir; kuruş reddedilir. Tutar hatta bin ayracıyla görünür. Geçerlilik zorunlu bir takvim tarihidir; oluştururken bugünden önce olamaz. Bugün ve yaş, Europe/Istanbul takvim gününe göredir. Kapsam notu isteğe bağlıdır: boşlukları atılır, doluysa en çok 500 karakterdir. Müşteri yoksa, başka kurumun müşterisiyse veya bu kurallar bozulursa teklif oluşmaz.
2. Taslak iken sahip veya satış başlığı, tutarı, geçerliliği, kapsam notunu ve müşteriyi değiştirebilir. Düzenlemede de geçmiş geçerlilik reddedilir ve kayıt değişmez. Gönderilmiş teklifin bu alanları yerinde değişmez.
3. Sahip veya satış taslağı gönderir; durum GÖNDERİLDİ olur. Geçerlilik bugünden önceyse gönderim reddedilir ve durum değişmez.
4. GÖNDERİLDİ teklife sahip veya satış yeni sürüm ekler. Yeni sürüm tutar ve isteğe bağlı kapsam notu taşır; tutar kuralı ilk sürümle aynıdır. Durum REVİZYONDA olur. Eski sürüm silinmez ve değişmez. Son sürüm geçerlidir. REVİZYONDA teklif yeniden gönderilince durum yine GÖNDERİLDİ olur. Taslak veya kapalı teklife sürüm eklenmez.
5. GÖNDERİLDİ veya REVİZYONDA teklif kaybedilebilir. Kayıp nedeni zorunludur: fiyat, rakip, zamanlama veya diğer. Nedensiz kayıp reddedilir ve durum değişmez. Taslak kaybedilemez.
6. TASLAK, GÖNDERİLDİ veya REVİZYONDA tekliften vazgeçilebilir; neden istenmez. Durum VAZGEÇİLDİ olur.
7. Açık hat TASLAK, GÖNDERİLDİ ve REVİZYONDA teklifleri gösterir. KAYBEDİLDİ ve VAZGEÇİLDİ açık hatta durmaz. Liste yeniden eskiye sıralanır. Her satır kimlik, müşteri unvanı, başlık, son tutar, durum, sorumlunun adı ve yaşı gösterir. Yaş, oluşturmadan bugüne tam gün sayısıdır. Sorumlu, teklifi açan kişidir.
8. Finans ve görüntüleyici hattı ve teklifin sürümlerini okur; teklif açamaz, gönderemez, sürüm ekleyemez, kaybedemez ve vazgeçemez.
9. Bir kurumun kullanıcısı başka kurumun teklifini, tutarını ve sürümlerini göremez ve değiştiremez.
10. Giriş yapmamış kişi hattı açamaz ve teklif oluşturamaz.
11. Kurumda müşteri yokken hat “Önce müşteri ekleyin.” der ve teklif açılmaz. Müşteri varken açık teklif yoksa hat “Açık teklif yok.” der. Sahip ve satış “Yeni teklif” eylemini görür. Finans ve görüntüleyici bu eylemi görmez.
12. Müşteri listesinin boş cümlesi, “Yeni müşteri” davranışı ve o ekranda “teklif hattı” yazısının olmaması durur. Teklif ekranına kenar çubuğundaki “Teklifler” ile geçilir.

## User experience

- Flow: Giriş yapmış kişi “Teklifler”e gelir → müşteri yoksa önce müşteri eklemesi söylenir → müşteri varsa ve açık teklif yoksa boş cümleyi görür → sahip veya satış “Yeni teklif” der → müşteri, başlık, tutar, geçerlilik ve isteğe bağlı kapsam notunu girer → taslak hatta görünür → gönderir → gerekirse yeni sürüm ekler ve yeniden gönderir → kaybeder veya vazgeçer → teklif açık hattan kalkar. Satıra basınca sürümler görünür.
- States:
  - **Hat:** empty-no-customer (“Önce müşteri ekleyin.”), empty (“Açık teklif yok.”), loading, error (yığın yok), success (açık teklifler). no permission: finans ve görüntüleyici “Yeni teklif” görmez.
  - **Teklif formu:** empty (alan etiketleri), loading (gönderiliyor), error (başlık, tutar, geçerlilik veya müşteri kuralı; alert), success (hatta döner). no permission yok; yazma yetkisi olmayan kişi forma girmez.
  - **Sürümler:** loading, error (yığın yok), success (R0 ve sonraki sürümler; son sürüm geçerli).
- Design reference: none — the flow above is the design.
- Accessibility: alan etiketleri görünür; hata `role="alert"`; yükleniyor `role="status"`; form klavye ile tamamlanır; teklif başlığı başlık düzeyindedir.

## Constraints & out of scope

- Sensitive area: Para ve hedef; Çok kiracılı izolasyon; Kimlik ve yetki
- OUT OF SCOPE: KAZANILDI, iş, gelir planı, tahsilat, gider, hedef, karne hesabı, kazanma oranı raporu, Excel, teklif PDF, silme, arama, e-posta ile gönderim.
- Split: önerildi — kazanma ve iş ayrı spec; bu spec açık hattın taslak, gönderim, revizyon, kayıp ve vazgeçmesi. Kabul: oznurrk, 2026-12-19, önerilerin tümü.

## Acceptance criteria

- [x] AC-1 — Sahip, müşteriye taslak teklif açar; hat kimliği, başlığı, tutarı ve TASLAK durumunu gösterir.
- [x] AC-2 — Boş başlık, sınır dışı tutar, kuruş, geçmiş geçerlilik veya müşterisiz kayıt reddedilir; teklif oluşmaz; formda alert vardır. Hat tutarı bin ayracıyla gösterir.
- [x] AC-3 — Satış taslak açar ve gönderir. Finans ve görüntüleyici yazamaz; hattı okur; “Yeni teklif” görmez.
- [x] AC-4 — Başka kurumun kullanıcısı teklifin başlığını, tutarını ve sürümlerini göremez.
- [x] AC-5 — Giriş yapmamış kişi hattı ve oluşturmayı açamaz.
- [x] AC-6 — Gönderilen teklif GÖNDERİLDİ olur. Yeni sürüm REVİZYONDA yapar; eski sürüm durur; yeniden gönderim GÖNDERİLDİ olur.
- [x] AC-7 — Nedensiz kayıp reddedilir. Nedenli kayıp ve vazgeçme teklifi açık hattan çıkarır.
- [x] AC-8 — Müşteri yokken “Önce müşteri ekleyin.”, açık teklif yokken “Açık teklif yok.” durur; sahip “Yeni teklif” görür.
- [x] AC-9 — Hat yüklenirken loading, hata varken yığınsız alert vardır.
- [x] AC-10 — Form boşken Müşteri, Başlık, Tutar, Geçerlilik ve Kapsam notu etiketleri görünür; gönderilirken loading vardır.
- [x] AC-11 — Müşteri ekranında “Henüz müşteri yok.” ve “Yeni müşteri” durur; “teklif hattı” yazısı yoktur.

## Definition of Done

- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 2 |
| Fix rounds | 3 |
| Review findings: real / noise / deferred | 12 / 2 / 2 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
