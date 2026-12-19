# Spec 0005 — İş ve gelir planı

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0005-plan.md`
- Self-critique: done

## Intent

Sahip ve satış, kazandıkları teklifi veya doğrudan sözleşmeyi iş olarak açmak ve sözleşme tutarını aylara dağıtmak ister. Başarı: GÖNDERİLDİ teklif KAZANILDI olur ve iş açılır; teklifsiz iş de açılabilir; gelir planı satırları oluşur ve toplam sözleşme tutarına eşittir; başka kurumun işi görünmez; finans ve görüntüleyici yazamaz. Bu iş kasıtlı olarak tahsilat, gider, hedef, karne, Excel ve PDF’i içermez. Tahsilat bir sonraki spec’e kalır.

## Requirements

1. Giriş yapmış sahip veya satış, kendi kurumundaki GÖNDERİLDİ teklifi kazanır. Durum KAZANILDI olur. Aynı anda bir iş açılır ve kurum içinde `İŞ-NNN` kimliğini alır; sıra 001’den başlar. İşin müşterisi teklifin müşterisidir. Sözleşme tutarı teklifin son sürüm tutarıdır. Başlangıç dönemi ve dağıtım şablonu zorunludur. Geçerlilik tarihi geçmiş GÖNDERİLDİ teklif de kazanılır; geçerlilik gönderim kuralıdır. TASLAK, REVİZYONDA, KAYBEDİLDİ veya VAZGEÇİLDİ teklif kazanılamaz. REVİZYONDA teklif önce yeniden gönderilir. Bir teklif en çok bir iş açar. Kazanma reddedilirse formda alert vardır; teklif durumu değişmez ve iş oluşmaz.
2. Sahip veya satış teklifsiz iş açabilir. Müşteri zorunludur: bu kurumda kayıtlı olmalıdır. Sözleşme tutarı zorunludur: KDV hariç, kuruşsuz tam sayı, 1 ile 999999999 arasındadır. Girişte bin ayracı kabul edilir; kuruş reddedilir. Dağıtım şablonu zorunludur. Müşteri yoksa, başka kurumun müşterisiyse veya bu kurallar bozulursa iş oluşmaz.
3. Dağıtım şablonları: tek seferlik, N eşit taksit, bitişli aylık, elle. Başlangıç dönemi bir `YYYY-MM` ayıdır. Boş bırakılırsa Europe/Istanbul içindeki bu ay kullanılır. Geçmiş ve gelecek ay kabul edilir. Tek seferlikte tutarın tamamı başlangıç ayına yazılır. N eşit taksitte N 2 ile 36 arasındadır; tutar N aya bölünür, kalan lira son satıra gider. Bitişli aylıkta bitiş dönemi başlangıçtan önce olamaz; dağıtım en çok 36 ay sürer; tutar başlangıç ve bitiş dahil aylara eşit bölünür, kalan lira son satıra gider. Elle planda her satır dönem ve tutar taşır; aynı dönem iki satır olamaz; satır tutarları sözleşme tutarı kuralına uyar; toplam sözleşme tutarına eşit değilse iş ve plan oluşmaz. Süresiz aylık dağıtım bu spec’te yoktur. Plan oluştuktan sonra bu spec’te değiştirilmez.
4. Gelir planı satırı dönem, planlanan tutar ve BEKLIYOR durumunu taşır. Tutar hatta ve iş ekranında bin ayracıyla görünür. Plan satırlarının toplamı sözleşme tutarına eşittir.
5. İş listesi kurumun işlerini yeniden eskiye gösterir. Her satır kimlik, müşteri unvanı, sözleşme tutarı, durum ve varsa kaynak teklif kimliğini gösterir. İş yokken liste “Henüz iş yok.” der. Sahip ve satış “Yeni iş” eylemini görür. Finans ve görüntüleyici bu eylemi görmez.
6. Sahip veya satış AKTİF işi TAMAMLANDI veya İPTAL yapabilir. İptalde neden istenmez. İPTAL satırları silmez. Kapanmış iş yeniden açılmaz.
7. Finans ve görüntüleyici iş listesini ve gelir planını okur; teklif kazanamaz, iş açamaz, durumu değiştiremez.
8. Bir kurumun kullanıcısı başka kurumun işini, tutarını ve gelir planını göremez ve değiştiremez.
9. Giriş yapmamış kişi iş listesini ve iş açmayı göremez.
10. Teklif hattında GÖNDERİLDİ teklif için sahip ve satış “Kazan” eylemini görür. Kazanılan teklif açık hattan kalkar. Müşteri ve teklif ekranlarının mevcut boş cümleleri durur. İş ekranına kenar çubuğundaki “İşler” ile geçilir.

## User experience

- Flow: Giriş yapmış kişi “İşler”e gelir → iş yoksa boş cümleyi görür → sahip veya satış “Yeni iş” der → müşteri, tutar, başlangıç dönemi ve dağıtımı girer → iş listede görünür → satıra basınca gelir planı görünür. Teklif hattında GÖNDERİLDİ teklifte “Kazan” denir → başlangıç dönemi ve dağıtım seçilir → teklif hattan kalkar ve iş açılır. Sahip veya satış AKTİF işi tamamlar veya iptal eder.
- States:
  - **İş listesi:** empty (“Henüz iş yok.”), loading, error (yığın yok), success (işler). no permission: finans ve görüntüleyici “Yeni iş” ve “Kazan” görmez.
  - **İş formu:** empty (alan etiketleri), loading (gönderiliyor), error (müşteri, tutar, dönem veya dağıtım kuralı; alert), success (listeye döner). no permission yok; yazma yetkisi olmayan kişi forma girmez.
  - **Gelir planı:** loading, error (yığın yok), success (dönem, tutar, BEKLIYOR).
  - **Kazan:** loading, error (alert), success (iş listesine veya hatta döner; teklif hattan kalkar).
- Design reference: none — the flow above is the design.
- Accessibility: alan etiketleri görünür; hata `role="alert"`; yükleniyor `role="status"`; form klavye ile tamamlanır; iş kimliği başlık düzeyindedir.

## Constraints & out of scope

- Sensitive area: Para ve hedef; Çok kiracılı izolasyon; Kimlik ve yetki
- OUT OF SCOPE: tahsilat, GECİKTİ görünümü, gider, hedef, karne hesabı, süresiz aylık dağıtım, kısmi tahsilat, planın sonradan değiştirilmesi, Excel, PDF, silme, arama, e-posta.
- Split: önerildi — tahsilat ayrı spec; bu spec kazanma, iş ve gelir planı. AC sayısı 8–10’u aşar çünkü kazanma, doğrudan iş, dağıtım, kapanış ve yetki aynı zincirdir. Kabul: oznurrk, 2026-12-19, önerilerin tümü.

## Acceptance criteria

- [x] AC-1 — Sahip, GÖNDERİLDİ teklifi kazanır; teklif KAZANILDI olur, iş `İŞ-NNN` alır, sözleşme tutarı son sürüm tutarıdır ve açık hattan kalkar. Geçerliliği geçmiş GÖNDERİLDİ teklif de kazanılır.
- [x] AC-2 — TASLAK veya REVİZYONDA teklif kazanılamaz; iş oluşmaz; formda alert vardır.
- [x] AC-3 — Sahip teklifsiz iş açar; tutar kuralı bozulursa veya müşteri yoksa iş oluşmaz; formda alert vardır. Tutar bin ayracıyla görünür. Başlangıç dönemi boşsa Europe/Istanbul içindeki bu ay kullanılır.
- [x] AC-4 — Tek seferlik, N eşit, bitişli aylık ve elle dağıtım satır üretir; toplam sözleşme tutarına eşittir; N eşit ve aylıkta kalan lira son satırdadır. 36 aydan uzun bitişli aylık, aynı dönemi iki kez yazan elle plan ve eşit olmayan toplam reddedilir.
- [x] AC-5 — Satış iş açar. Finans ve görüntüleyici yazamaz; listeyi ve planı okur; “Yeni iş” ve “Kazan” görmez.
- [x] AC-6 — Başka kurumun kullanıcısı işin tutarını ve gelir planını göremez.
- [x] AC-7 — Giriş yapmamış kişi iş listesini ve iş açmayı açamaz.
- [x] AC-8 — İş yokken “Henüz iş yok.” durur; sahip “Yeni iş” görür.
- [x] AC-9 — İş listesi ve gelir planı yüklenirken loading, hata varken yığınsız alert vardır.
- [x] AC-10 — Form boşken Müşteri, Tutar, Başlangıç dönemi ve Dağıtım etiketleri görünür; gönderilirken loading vardır.
- [x] AC-11 — Sahip AKTİF işi TAMAMLANDI veya İPTAL yapar; iptalde neden istenmez; satırlar durur. Plan sonradan değişmez.
- [x] AC-12 — Müşteri ekranında “Henüz müşteri yok.” durur; teklif hattında “Açık teklif yok.” durur; “İşler” iş listesine geçer.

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
| Fix rounds | 1 |
| Review findings: real / noise / deferred | 7 / 0 / 0 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
