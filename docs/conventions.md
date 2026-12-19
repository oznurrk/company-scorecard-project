# Conventions

> Şirket Karnesi — yalnızca gerçekten uyulan kurallar.

## Language

- Chat language (interviews, sessions): Turkish (`tr`)
- Document language (docs/, specs, plans, ADRs, review and verify reports): Turkish (`tr`)
- Always English (protocol, not prose): ANEW core files, template headings and field labels,
  `Status:` values (Draft / Approved / In progress / Shipped), `Approved by / on:`, `Source:`.
- Code identifiers, branch names, commit messages: English
- Agent messages (handoff summaries, refusals, `Next:` lines): chat language; command names, file
  paths and protocol fields verbatim.

## Language & framework versions

- Backend: .NET 10 (ASP.NET Core)
- Frontend: React 19, TypeScript, Vite
- Database: PostgreSQL 16
- Auth (v1): e-posta + parola; Google / Microsoft OIDC
- Yerel orkestrasyon: Docker Compose (walking skeleton’da netleşir)

## Naming

- Domain / API / kod: İngilizce (`Quote`, `RevenueLine`, `Job`)
- UI metinleri: Türkçe
- İş kimlikleri: `TKF-YYYY-NNN`, `İŞ-NNN`; iç teknik id: UUID
- Brief sözlüğü (`docs/domain.md`) birebir; eşanlamlı uydurma yok

## Error handling

- API hataları: Problem Details (`application/problem+json`)
- İş kuralı ihlali: HTTP 422 + makine kodu (ör. `QUOTE_NOT_SENDABLE`)
- UI: kullanıcıya Türkçe mesaj; stack / teknik detay yalnız log’da
- PII (e-posta, iletişim) hata gövdesine veya log’a yazılmaz

## Data rules

- Para: `decimal`; kuruşsuz varsayılan; v1 tek para birimi (Organization ayarı); KDV hariç
- JSON’da para: string (JS `number` tuzağı — Known traps)
- Dönem: `YYYY-MM`; anlık zamanlar UTC saklanır; UI kurum yerel saati
- Soft-delete yok (v1); EventLog ve revizyonlar salt ekleme
- Hedef değişikliği tarihçeli

## Mockups (UI features)

- Brief’teki görsel örneklere (`sirket-karnesi-domain-brief.pdf` ve bağlı mockuplar) uygun üretilir.
- UI içeren her feature/spec: ANALYZE sırasında mockup üretilir; spec’in User experience bölümünde mockup’a referans zorunludur (ekran + durum listesi + artifact/bağlantı).
- Mockuplar Claude artifact olarak gösterilir; spece ilişkilendirilir (dosya yolu veya artifact kimliği).
- Uygulama UI’si onaylı mockup ile uyumlu olmalı; sapma CHANGE veya spec revizyonu ister.
- SHIP’te UI kanıtı: mockup + agent-captured screenshot karşılaştırması (`docs/testing.md`).

## Known traps

1. Decimal / JSON — JS `number` para için güvenli değil; API’de decimal-as-string — aksi halde kuruş kaybı.
2. N+1 / karne — EF Include zinciriyle karne şişer; bilinçli tek sorgu / SQL view.
3. Kiracı sızıntısı — global `org_id` query filter unutulursa çapraz org; her DbSet + izolasyon testi.
4. GECİKTİ kolon — hesaplanan durumu persist etmek yasak (BR-7).
5. UTC vs yerel ay — dönem sınırları kurum saat dilimine göre; aksi halde yanlış ay.
6. React Strict Mode — dev’de çift effect; tahsilat gibi yazmalar idempotent olsun.
7. Testcontainers — Docker yoksa integration profili koşmaz; `requires` ile ayrım (R-13).
8. Açılış seed / `EnsureCreated` — `app.Run()` öncesinde korumasız çağrılmaz; DB yokken süreç çöker ve health sinyali hiç oluşmaz — hatayı yakala, logla, API ayakta kalsın — from 0001 review round 1 M-1.
9. PostgreSQL unique ihlali + açık transaction — unique hatasından sonra aynı işlemde `SaveChanges` yeniden denenemez; savepoint’e dönülür. `QuoteId` tekil ihlali numara çakışması sayılmaz — from 0005 review round 1 M-3.
10. SPA yazma sonrası plan yenilemesi — tahsil veya geri alma bitince `lineRequest` jetonu yalnız açık iş hâlâ aynıysa artar; sürmekte olan iş seçiminin jetonu çalınmaz. Aksi halde önceki işin gelir satırları seçili işin altında görünür — from 0006 review round 2 H-1.

## Enforced by tooling

- `scripts/check`: `backend-build`, `backend-unit`, `frontend-lint` (oxlint), `frontend-typecheck` (`tsc -b`), `frontend-unit` (Vitest) — hepsi `[fast]`.
- NuGet: `src/api/nuget.config` yalnızca nuget.org (+ kırık makine fallback’lerini clear).
- CI: `.github/workflows/check.yml` içinde setup-dotnet 10.x + setup-node 22.
