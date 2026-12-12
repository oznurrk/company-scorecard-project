# Domain

> Şirket Karnesi (Company Scorecard) — KOBİ’ler için teklif–gelir–hedef zinciri.
> Kaynak brief: `sirket-karnesi-domain-brief.pdf` (v1.0).

## Ubiquitous language

| Term | Meaning | Notes / not to be confused with |
|---|---|---|
| Şirket Karnesi / Company Scorecard | Teklif→iş→gelir planı→tahsilat→hedef karşılaştırmasını tek yönetim görünümünde birleştiren ürün | CRM veya muhasebe programı değil |
| Organization (Kurum) | Kiracı; para birimi, mali yıl, gider kategorileri | Kullanıcı hesabı değil |
| Müşteri / Customer | Hafif kart: unvan, iletişim, etiketler; teklif ve işlerin çapası | CRM iletişim geçmişi / aktivite yok |
| Teklif / Quote | TKF-YYYY-NNN; durumlu teklif hattı kaydı | Revizyon ayrı varlık değil |
| Revizyon / QuoteRevision | Aynı teklifin sürüm zinciri (R0, R1, …); salt ekleme | Eski sürüm silinmez; son sürüm geçerli |
| Teklif Hattı / Pipeline | Açık tekliflerin listesi ve yaşı | Pazarlama hunisi değil |
| İş / Job | Kazanılan (veya doğrudan) sözleşme; İŞ-NNN | Muhasebe faturası değil |
| Gelir Planı Satırı / Revenue Line | İşin aylara dağılımı; BEKLIYOR \| TAHSIL_EDILDI | GECİKTİ ayrı kolon/durum değil |
| Tahsilat / Collection | Satırın tahsil edildi işaretlenmesi (tarih + isteğe bağlı not) | Fatura / KDV kaydı değil |
| Geciken tahsilat / Overdue | BEKLIYOR + dönemi geçmiş → hesaplanan görünüm | Persist edilen durum değil |
| Gider / Expense | Tarih, kategori, tutar; isteğe bağlı tekrar kuralı | Muhasebe gider fişi değil |
| Hedef / Target | Dönem (YYYY-MM) × tutar; değişiklik tarihçeli | Gerçekleşme elle girilmez |
| Gerçekleşme / Actual | v1: nakit esas = tahsil edilen gelir (zincirden akar) | Tahakkuk / hak ediş (v1 varsayılanı değil) |
| Karne / Scorecard | Hesaplanan görünüm (varlık değil): hedef vs gerçekleşme, açık hat, gelir−gider, gecikenler, projeksiyon | Ayrı aggregate tablo tutulmaz |
| Kazanma oranı / Win rate | Sonuçlanan tekliflerde kazanılanların oranı; kayıp neden kodlarıyla | Pipeline değeri değil |
| Dağıtım şablonu / Allocation template | tek seferlik / N eşit taksit / aylık tekrarlı / elle | — |
| Rol | sahip \| satış \| finans \| görüntüleyici | — |

## Business rules

1. **BR-1:** Hedef gerçekleşmesi elle girilmez; teklif→iş→gelir planı→tahsilat zincirinden akar.
2. **BR-2:** Teklif revizyonu yeni teklif kaydı açmaz; aynı teklifin sürüm zincirine eklenir. Eski sürüm silinmez.
3. **BR-3:** Teklif durumları: TASLAK → GÖNDERİLDİ → (REVİZYONDA ↔ GÖNDERİLDİ) → KAZANILDI \| KAYBEDİLDİ \| VAZGEÇİLDİ.
4. **BR-4:** KAZANILDI olunca iş açılır, dağıtım şablonu uygulanır, gelir planı satırları oluşur. Son sürüm tutarı = sözleşme tutarı.
5. **BR-5:** KAYBEDİLDİ kapanışında neden kodu zorunlu (fiyat / rakip / zamanlama / diğer).
6. **BR-6:** İş durumları: AKTİF → TAMAMLANDI \| İPTAL. Teklifsiz iş açılabilir (zincir varsayılan, zorunlu değil).
7. **BR-7:** Gelir satırı durumları: BEKLIYOR \| TAHSIL_EDILDI. GECİKTİ = BEKLIYOR + dönemi geçmiş (hesaplanır; kolon değil).
8. **BR-8:** Hedef metrik v1: tahsil edilen gelir. Çeyrek/yıl = ay hedeflerinin toplamı (roll-up); elle çeyrek hedefi girilirse fark uyarıyla gösterilir.
9. **BR-9:** Hedef değişikliği tarihçeli tutulur (kim, ne zaman, eski değer).
10. **BR-10:** Tutarlar KDV hariç yönetim rakamlarıdır; v1 tek para birimi (kurum ayarı).
11. **BR-11:** Karne tabloları / aylık toplamlar sorgu veya görünümüdür; tutarlılığı bozan ayrı aggregate tablo yok.
12. **BR-12:** EventLog salt eklemedir (durum geçişi, revizyon, hedef değişikliği).
13. **BR-13:** v1 ay kapanışı kilidi yoktur; geçmiş ay düzeltilebilir (EventLog ile izlenir).
14. **BR-14:** v1 kısmi tahsilat yok; satır ya BEKLIYOR ya TAHSIL_EDILDI.

## Key domain invariants

- Gerçekleşme zincirden gelir; manuel override yok.
- Kiracılar (`org_id`) arası veri görünürlüğü yok.
- GECİKTİ asla persist edilen bir durum alanı olarak yazılmaz.
- Revizyon ve EventLog kayıtları güncellenmez / silinmez.

## Sensitive areas

1. **Para ve hedef** — tutarlar, tahsilat, gelir planı, hedef tarihçesi.
2. **Çok kiracılı izolasyon** — kurumlar arası veri ayrımı.
3. **Kimlik ve yetki** — roller; görüntüleyicinin yazma yasağı.
4. **İçe aktarım** — Excel ile toplu müşteri / teklif / gider aktarımı.

## Deferred (brief §9 → backlog)

Nakit vs tahakkuk parametresi · ay kilidi politikası (pilot sonrası) · kısmi tahsilat modeli · ek hedef metrikleri · projeksiyon ufku · fiyatlama · KDV/brüt gösterim tercihi.
