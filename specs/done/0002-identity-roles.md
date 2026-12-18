# Spec 0002 — Kimlik ve roller

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0002-plan.md`
- Self-critique: done

## Intent

Şirket sahibi ve ekibi, sonraki kayıtların (müşteri, teklif, tahsilat) doğru kuruma ve doğru yetkiye bağlanması için e-posta ve parola ile giriş ister. Başarı: kişi girer, dört rolden birini taşır, veriyi yalnızca kendi kurumunda görür; görüntüleyici yazamaz. İlk kayıt olan kullanıcı mevcut “Demo Organizasyon”un sahibi olur. Sonraki her kayıt kendi kurumunu açar ve onun sahibi olur; demo kuruma katılmaz. Bu iş kasıtlı olarak Google/Microsoft girişi, SSO, davet, müşteri kartı oluşturma, teklif ve karne rakamlarını içermez.

## Requirements

1. Kişi ad, e-posta ve parola ile kayıt olur. E-postada `@` vardır. Parola 8–72 karakterdir; dışı kabul edilmez. Aynı e-posta ile ikinci kayıt reddedilir.
2. İlk kayıt, hazırdaki “Demo Organizasyon”a sahip rolüyle bağlanır. İkinci ve sonraki her kayıt yeni bir kurum açar; o kişi o kurumun sahibi olur. Demo kuruma katılmaz. Davet yoktur.
3. Kişi doğru e-posta ve parola ile giriş yapar. Yanlış parola veya bilinmeyen e-posta ile giriş olmaz; oturum açılmaz ve parola doğru mu belli edilmez.
4. Giriş yapmış kişi çıkış yapabilir. Çıkıştan sonra korumalı ekranlar açılmaz.
5. Roller: sahip, satış, finans, görüntüleyici. Görüntüleyici kurumun görünen adını değiştiremez. Sahip değiştirebilir. Satış ve finans bu spec’te kurum adını değiştiremez.
6. Bir kurumun kullanıcısı, başka kurumun kullanıcılarını ve kurum adını göremez ve değiştiremez.
7. Giriş yapmamış kişi bugünkü karşılama kabuğunu görür (ürün adı ve boş durum veya sağlık hatası). Giriş yapmış kişi müşteri listesinin boş halini görür: henüz müşteri yoktur ve karne rakamları yoktur.

## User experience

- Flow: Karşılama kabuğundan “Giriş”e geçer → e-posta ve parola girer → girişten sonra boş müşteri listesi. Hesabı yoksa kayıt formuna geçer (ad, e-posta, parola) → aynı sonuç. Çıkış, karşılama kabuğuna döner.
- States:
  - **Karşılama (giriş yok):** mevcut kabuk — loading, empty, error (spec 0001). Yeni durum yok.
  - **Giriş formu:** empty (boş alanlar), loading (gönderiliyor), error (bilgiler geçersiz veya parola kısa), success (boş müşteri listesine geçer). no permission yok.
  - **Kayıt formu:** empty, loading, error (e-posta dolu, parola kısa, zorunlu alan boş), success (boş müşteri listesi).
  - **Boş müşteri listesi:** empty (“Henüz müşteri yok.”), loading, error (oturum veya sunucu hatası, yığın yok). no permission: görüntüleyici kurum adı değiştirme eylemini görmez; sahip görür. Mockup’taki “Yeni müşteri” bu spec’te yoktur.
- Design reference: giriş formu mockup `0002-login-mockup` ve boş müşteri listesi mockup `0002-empty-customers-mockup` (ANALYZE 2026-12-12, repo dışı). SHIP bu iki görsele göre bakar. “Yeni müşteri” düğmesi sonraki müşteri feature’ına aittir; bu spec onu çizmez.
- Accessibility: alan etiketleri görünür; hata metni `role="alert"`; form klavye ile tamamlanır; marka başlıktır.

## Constraints & out of scope

- Sensitive area: Kimlik ve yetki; Çok kiracılı izolasyon
- OUT OF SCOPE: Google/Microsoft, SSO, davet, parola sıfırlama e-postası, müşteri oluşturma, teklif, iş, gelir, gider, hedef, karne hesabı, Excel.
- Split: önerilmedi — tek yetenek (giriş, rol, kurum bağı).

## Acceptance criteria

- [x] AC-1 — Ad, e-posta ve en az 8 karakterlik parola ile kayıt olunur; kişi “Demo Organizasyon”un sahibi olur.
- [x] AC-2 — 8 karakterden kısa veya 72 karakterden uzun parola, ya da `@` içermeyen e-posta ile kayıt reddedilir; oturum açılmaz.
- [x] AC-3 — Aynı e-posta ile ikinci kayıt reddedilir.
- [x] AC-4 — Doğru e-posta ve parola ile giriş, boş müşteri listesini açar; metin “Henüz müşteri yok.”; karne rakamı yoktur.
- [x] AC-5 — Yanlış parola veya bilinmeyen e-posta ile giriş olmaz; mesaj hangisinin yanlış olduğunu ayırmaz.
- [x] AC-6 — Çıkıştan sonra boş müşteri listesi açılmaz; karşılama kabuğu görünür.
- [x] AC-7 — Görüntüleyici kurumun görünen adını değiştiremez. Sahip değiştirebilir. Satış ve finans değiştiremez.
- [x] AC-8 — İkinci kayıt yeni bir kurum açar ve o kişi onun sahibi olur. Bu kişi “Demo Organizasyon”un adını ve kullanıcılarını okuyamaz.
- [x] AC-9 — Giriş formu boşken alan etiketleri görünür; gönderilirken loading, hata varken alert vardır.
- [x] AC-10 — Giriş yapmamış kişi karşılama kabuğunda “Şirket Karnesi” görür.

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
| Review findings: real / noise / deferred | 0 / 1 / 0 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
