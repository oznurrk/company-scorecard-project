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
