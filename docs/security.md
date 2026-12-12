# Security

> Şirket Karnesi — her plan ve review’da zorunlu lens.

## Secrets

- Secrets never enter the repo, specs, prompts, or chat. `.env` is gitignored; provide `.env.example`.
- Agents never print secret values, even when debugging.
- Connection string, OAuth client secret yalnızca env / secret store.
  İstisna: yerel geliştirme için Compose ile aynı atılabilir kimlik bilgileri `appsettings.Development.json`’da durabilir; gerçek ortamlar yalnızca env / secret store.

## Input & output

- Tüm yazma API’lerinde sunucu tarafı doğrulama (FluentValidation veya eşdeğeri).
- Excel import: boyut limiti, uzantı allowlist (xlsx/csv); formül/macro içeriği yok sayılır / reddedilir.
- Hata mesajlarında PII ve stack trace yok; Problem Details’da güvenli kod + Türkçe başlık.
- Çıktıda XSS: React varsayılan escaping; kullanıcı HTML’i raw render edilmez.

## AuthN / AuthZ

- AuthN: e-posta + parola (ASP.NET Identity hash); Google / Microsoft OIDC. SSO = v2.
- AuthZ: rol bazlı — `sahip` | `satış` | `finans` | `görüntüleyici`. Default-deny: yetkisiz yazma → 403.
- `görüntüleyici` tüm mutasyon endpoint’lerinde reddedilir.
- `org_id` istemciden yetki kaynağı değildir; oturumdaki kurum bağlanır (hassas alan: izolasyon).
- Her veri erişiminde kiracı filtresi zorunlu.

## Dependencies

- Yalnızca bakımı süren paketler; bilinen kritik CVE ile ekleme yok.
- Yeni üçüncü parti: kısa gerekçe (neden / alternatif) + lisans kontrolü; review’da Dependencies maddesi.
- Lockfile commit edilir (`packages.lock.json` / `package-lock.json`); sürüm kayması PR’siz merge edilmez.

## Review lens

Security is a mandatory dimension of every independent review (see `prompts/review.md`), not a
separate afterthought phase. Hassas alan speclerinde AuthZ, izolasyon ve para yolları özellikle
sorulur.
