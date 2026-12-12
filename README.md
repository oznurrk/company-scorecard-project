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

İlk kimlik şemasından önce, `EnsureCreated` ile kurulmuş yerel `company_scorecard` veritabanını bir kez düşürüp yeniden oluşturun. İçinde yalnızca demo satırı vardır. Ardından:

```bash
dotnet tool restore
```

### 2) API

```bash
cd src/api
dotnet run --project CompanyScorecard.Api --launch-profile http
```

Açılış, veritabanı yoksa migration’ı dener; ulaşamazsa süreç ayakta kalır ve `/health` 503 döner.

- Health (DB ping): `http://localhost:5080/health`
- Demo kurum, geliştirme seed’i ile hazırdır. İlk kayıt olan kişi onun sahibi olur. Kurum listesi herkese açık değildir.

### 3) SPA

```bash
cd src/web
npm ci
npm run dev
```

Tarayıcı: `http://localhost:5173` — giriş yokken marka **Şirket Karnesi**. Girişten sonra boş müşteri listesi: **Henüz müşteri yok.** SPA `/api` çağrılarını Vite üzerinden yapar; çerez bu origin’de kalır.

### Doğrulama

```bash
./scripts/check          # full (kanıt)
./scripts/check --fast   # iç döngü
```

Windows’ta Git Bash ile: `"C:\Program Files\Git\bin\bash.exe" ./scripts/check`
