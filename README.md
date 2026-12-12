# Şirket Karnesi (Company Scorecard)

KOBİ’ler için teklif → iş → gelir planı → tahsilat → hedef zincirini tek yönetim karnesinde birleştiren ürün.

Süreç ve kapılar: [ANEW](docs/commands.md) · Domain: [`docs/domain.md`](docs/domain.md) · Mimari: [`docs/architecture.md`](docs/architecture.md)

## Yerelden çalıştırma

### Önkoşullar

- .NET SDK 10
- Node.js ≥ 20
- PostgreSQL 16 — **Docker Compose** *veya* yerel kurulum

### 1) Veritabanı

Docker varsa:

```bash
docker compose up -d db
```

Yerel PostgreSQL: `.env.example` içindeki connection string’e uygun kullanıcı/DB oluşturun (`company_scorecard` / `scorecard` / `scorecard`).

### 2) API

```bash
cd src/api
dotnet run --project CompanyScorecard.Api --launch-profile http
```

- Health (DB ping): `http://localhost:5080/health`
- Organizasyonlar: `http://localhost:5080/api/organizations` (seed: **Demo Organizasyon**)

### 3) SPA

```bash
cd src/web
npm ci
npm run dev
```

Tarayıcı: `http://localhost:5173` — marka **Şirket Karnesi**, boş durum metni mockup ile aynı.

### Doğrulama

```bash
./scripts/check          # full (kanıt)
./scripts/check --fast   # iç döngü
```

Windows’ta Git Bash ile: `"C:\Program Files\Git\bin\bash.exe" ./scripts/check`
