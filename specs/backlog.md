# Backlog — deferred findings

Findings triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7) — a human's, or `auto` by the Approvals rule (a Low/Info finding still reported after
fix-2 lands here with `Deferred by: auto`). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name, or auto>, <YYYY-MM-DD>, <why>
  A decision deferred at bootstrap (its REPORT) uses Source: bootstrap <YYYY-MM-DD>.
-->

- **B-1** — Gerçekleşme esası: v1 nakit (tahsilat); tahakkuk parametresi istenebilir mi? — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: pilot sonrası karar; şimdilik nakit sabit — Deferred by: bootstrap, 2026-12-12, brief §9
- **B-2** — Ay kapanışı kilidi: geçmiş ay serbest mi / kilitlensin mi? — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: v1 serbest + EventLog; pilot geri bildirimi — Deferred by: bootstrap, 2026-12-12, brief §9
- **B-3** — Kısmi tahsilat modeli (satır bölme vs kısmi işaret) — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: v1 yok; ihtiyaç doğunca mini-spec — Deferred by: bootstrap, 2026-12-12, brief §9
- **B-4** — Ek hedef metrikleri (yeni iş sayısı, marj, tahsilat oranı) — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: v1 yalnız gelir; v2+ — Deferred by: bootstrap, 2026-12-12, brief §9
- **B-5** — Yıllara sari / süresiz sözleşmelerde projeksiyon ufku — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: walking skeleton sonrası netleştir — Deferred by: bootstrap, 2026-12-12, brief §9
- **B-6** — Fiyatlama modeli (kurum başı vs kullanıcı başı) — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: ürün/satış kararı; teknik bootstrap dışı — Deferred by: bootstrap, 2026-12-12, brief §9
- **B-7** — KDV / brüt gösterim tercihi — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: v1 KDV hariç sabit; tercih parametresi sonra — Deferred by: bootstrap, 2026-12-12, brief §9
- **B-8** — Hosting / deploy hedefi (bulut sağlayıcı) — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: walking skeleton PLAN’da karar — Deferred by: bootstrap, 2026-12-12, henüz sorulmadı
- **B-9** — CI `extension` işi kırmızı: şablonun eklenti testleri yapılandırılmamış `AGENTS.md` bekliyor, bootstrap commit’i (`4a73d9f`) onu yapılandırdı — Source: spec 0001, review round 2 (`extensions/vscode/test/setup.test.ts:45`, `integration.test.ts:300`) — Severity: Medium — Recommendation: türetilmiş projede `extension` işini devre dışı bırakan / kaldıran ayrı bir CHANGE veya `/upgrade`; testi zayıflatmak yok (kural 5) — Deferred by: auto, 2026-12-12, spec 0001 kapsamı dışı, hiçbir AC’yi etkilemiyor; kırmızı işle merge kararı SHIP’te insanın
- **B-10** — Açılışta seed atlanırsa tekrar denenmiyor; DB sonradan gelirse `/api/organizations` yeniden başlatmaya kadar 500 döner — Source: spec 0001, review round 2 (`src/api/CompanyScorecard.Api/Program.cs:52-64`) — Severity: Low — Recommendation: ilk domain feature’ında `EnsureCreated` → migration geçişiyle (plan 0001 Risk 5) seed’i de yeniden ele al — Deferred by: auto, 2026-12-12, iskelet için kabul edilebilir; planlı migration geçişinde yeniden yazılacak kod
- **B-11** — AC-4 boş durum cümlesi testte `EMPTY_STATE_TEXT` bileşenden import edilip kendi kendine assert ediliyor; sabit değişirse test yeşil kalır — Source: spec 0001, VERIFY round 1 (`src/web/src/App.test.tsx`) — Severity: Low — Recommendation: aynı testte spec cümlesinin literal assert’i — Deferred by: auto, 2026-12-12, Low/Info tur sınırı (2) doldu (fix-1, fix-2); gate yeni Low real turunu reddetti; kriter bu commit’te DOM ve S-2 ile PASS
- **B-12** — BR-12 EventLog: teklif durum geçişi ve revizyon salt ekleme denetim kaydı yazılmıyor — Source: spec 0004, plan check round 2 (`docs/domain.md:41`) — Severity: Info — Recommendation: EventLog’u ayrı spec’te, onaylı 0004 kapsamı dışında ele al — Deferred by: oznurrk, 2026-12-19, onaylı spec EventLog istemiyor; kriterler kayıtsız karşılanır
- **B-13** — Hat satırında GÖNDERİLDİ / REVİZYONDA durumu liste testinde yok — Source: spec 0004, plan check round 3 (`specs/plans/0004-plan.md`) — Severity: Low — Recommendation: liste testine gönderim sonrası satır durumunu ekle — Deferred by: oznurrk, 2026-12-19, AC-6 durum geçişini API’de kanıtlar
- **B-14** — Sürüm tutarında 0 / kuruş / üst sınır kanıtı yok — Source: spec 0004, plan check round 3 — Severity: Low — Recommendation: geçersiz sürüm tutarında 422 ve sürüm sayısı aynı — Deferred by: oznurrk, 2026-12-19, tutar kuralı adım 2’de genel
- **B-15** — Kayıp neden kodları planda yok — Source: spec 0004, plan check round 3 — Severity: Low — Recommendation: fiyat, rakip, zamanlama, diğer dışını 422 yap — Deferred by: oznurrk, 2026-12-19, AC-7 nedensiz kaybı kanıtlar
- **B-16** — Sürümler loading ve error UX kanıtı yok — Source: spec 0004, plan check round 3 — Severity: Low — Recommendation: Pipeline testine sürüm status ve alert ekle — Deferred by: oznurrk, 2026-12-19, ayrı AC yok
- **B-17** — Taslak yamada yabancı müşteri cümlesi yok — Source: spec 0004, plan check round 3 — Severity: Low — Recommendation: yamada da yabancı müşteri 422 ve satır değişmez — Deferred by: oznurrk, 2026-12-19, oluşturma ve kiracı filtresi aynı sonucu üretir
- **B-18** — Başka kurumun gönder / sürüm / kayıp / vazgeç yazmaları ve finans-görüntüleyici sürüm okuması testsiz — Source: spec 0004, review round 1 (`src/api/CompanyScorecard.Api.Tests/Quotes/QuoteEndpointTests.cs:263-286`) — Severity: Low — Recommendation: diğer kurum için bu yazmalarda 404 ve satırın durması; finans ve görüntüleyici için sürüm GET 200 — Deferred by: oznurrk, 2026-12-19, planın istediği yama 404 var; kalan uçlar aynı kiracı filtresini kullanır
- **B-19** — Hat tutarı bin ayracını JS Number ile basıyor — Source: spec 0004, review round 1 (`src/web/src/api/quotes.ts:120-125`) — Severity: Info — Recommendation: bin ayracını Number kullanmadan basamak gruplayarak üret — Deferred by: oznurrk, 2026-12-19, onaylı tutar üst sınırı Number.MAX_SAFE_INTEGER altındadır; AC-1 ve AC-2 bin ayracı testleri yeşil
- **B-20** — TAMAMLANDI işte tahsil ve geri alma testi yalnız HTTP 200 bakar; satırın TAHSIL_EDILDI / BEKLIYOR olduğunu okumaz — Source: spec 0006, VERIFY round 1 (`src/api/CompanyScorecard.Api.Tests/Jobs/JobEndpointTests.cs:328-332`, `406-411`) — Severity: Low — Recommendation: TAMAMLANDI tahsilinden sonra satır TAHSIL_EDILDI, geri almadan sonra BEKLIYOR ve tarih/not boş — Deferred by: oznurrk, 2026-12-20, AKTİF yolda durum, tutar, tarih ve not assert edilir; aynı CollectAsync ve UndoCollectAsync çalışır
