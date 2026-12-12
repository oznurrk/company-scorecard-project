# Spec 0001 — Walking skeleton

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0001-plan.md`
- Self-critique: done

## Intent

Geliştirme ekibi, Şirket Karnesi’ni feature feature inşa etmeden önce güvenilir bir çalışma zemini istiyor: yerelde ayağa kalkan uygulama kabuğu ve tek doğrulama komutunun (`scripts/check`) gerçek adımlarla yeşil vermesi. Başarı, sonraki işlerin boş repoda başlamaması ve doktorun “adım yok” uyarısının kalkmasıdır. Bu iş kasıtlı olarak karne / teklif / iş / tahsilat davranışını, Excel içe aktarımı, kimlik doğrulamayı (e-posta veya OAuth) ve üretim ortamına deploy’u içermez.

## Requirements

1. Geliştirici, projeyi klonladıktan sonra belgelenen yerelden çalıştırma adımlarıyla API’yi ve SPA’yı birlikte ayağa kaldırabilir; API, veritabanına bağlanabildiğini kanıtlayan bir sağlık sinyali verir. Sağlık sinyali DB erişimini içerir; veritabanı yokken sinyal başarısız (veya degraded) olur.
2. Geliştirme seed’i uygulama açılışında veya belgelenen bir seed komutuyla en az bir Organization kaydı oluşturur; kurum adı “Demo Organizasyon”dur. Kayıt login olmadan okunabilir. Login / oturum zorunluluğu yoktur.
3. SPA açılışında ürün adı “Şirket Karnesi” görünür ve boş durum metni birebir şudur: “Henüz veri yok. Karne, teklifler ve hedefler burada görünecek.” Karne rakamları veya teklif listesi yoktur.
4. Modül sınırları için kod yapısı, mimari dokümandaki bounded context’leri yansıtacak şekilde hazırdır; teklif/iş/karne iş kuralları bu spec’te uygulanmaz. Somut klasör düzeni plana aittir.
5. `scripts/check` en az şunları çalıştırır ve yeşil biter: backend derleme, backend birim/smoke test, frontend lint veya typecheck, frontend birim/smoke test. Testcontainers / Docker integration bu spec’te zorunlu değildir; kullanılırsa `requires` ile adlandırılır. Adımlar kaynak bırakmaz (resource hygiene).
6. Yerel PostgreSQL (veya Compose ile eşdeğeri) ile API’nin konuştuğu yol belgelenir.

## User experience

- Flow: Geliştirici uygulamayı yerelde başlatır → tarayıcıda SPA açılır → “Şirket Karnesi” markasını ve boş durum metnini görür. Son kullanıcı login etmez; korumalı iş akışı yok.
- States (tek ekran — karşılama kabuğu):
  - **loading** — uygulama yüklenirken yükleniyor göstergesi (kodda mevcut; süre iddiası yok)
  - **success / empty** — marka + metin: “Henüz veri yok. Karne, teklifler ve hedefler burada görünecek.”; karne kahraman sayıları yok
  - **error** — API/sağlık ulaşılamazsa kullanıcıya anlaşılır hata mesajı (teknik stack yok)
  - **no permission** — yok (auth yok)
- Design reference: Walking skeleton karşılama kabuğu mockup (ANALYZE 2026-12-12, Claude/Cursor artifact: `0001-walking-skeleton-shell-mockup` — repo dışı assets). Brief Karne ekranının sadeleştirilmiş karşılama hali (rakamlar/grafikler yok). SHIP doğrulaması bu mockup’a göre.
- Accessibility: Marka bir başlık düzeyinde; boş durum metni düz metin; klavye ile sayfa okunabilir; anlamlı kontrast.

## Constraints & out of scope

- OUT OF SCOPE: Teklif, iş, gelir planı, tahsilat, gider, hedef, karne hesapları, Excel import, AuthN/AuthZ, OAuth, e-posta özeti, Playwright e2e, Testcontainers zorunluluğu, üretim deploy hedefi (mevcut CI check workflow hariç).
- Sensitive area: None
- Performans: Karne <2 sn hedefi bu spec’te uygulanmaz; health yanıtı makul sürede (saniyeler) yeter.
- Split: önerilmedi — tek yetenek (iskelet + check).

## Acceptance criteria

- [x] AC-1 — Belgelenen yerelden çalıştırma adımlarıyla API ayağa kalkar; sağlık sinyali DB erişimini doğrular ve başarılı yanıt verir. DB yokken sinyal başarısız veya degraded olur (test ile kırık senaryo).
- [x] AC-2 — Seed sonrası en az bir Organization okunur; adı “Demo Organizasyon”dur; login gerekmez.
- [x] AC-3 — SPA açılışında “Şirket Karnesi” ürün adı görünür.
- [x] AC-4 — Boş durumda metin birebir “Henüz veri yok. Karne, teklifler ve hedefler burada görünecek.” görünür; karne kahraman sayıları veya teklif listesi gösterilmez.
- [x] AC-5 — API veya sağlık sinyali ulaşılamazken SPA kullanıcıya anlaşılır bir hata durumu gösterir.
- [x] AC-6 — Loading state kodda vardır; component test loading → empty (veya error) geçişini kanıtlar (süre iddiası yok).
- [x] AC-7 — `./scripts/check` (full) yeşil biter; en az backend derleme + bir backend test + bir frontend doğrulama (lint/typecheck veya test) adımı içerir. Integration/Testcontainers zorunlu değildir.
- [x] AC-8 — `./scripts/check` bittikten sonra check’in başlattığı süreç kalmaz (`./scripts/residue` fast + full: clean).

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
| Review findings: real / noise / deferred | 7 / 2 / 3 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |
