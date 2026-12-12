# Architecture

> Şirket Karnesi — modüler monolit; tek deployable API + SPA; PostgreSQL; `org_id` ile çok kiracılı SaaS.

## System overview

Sistem, KOBİ kurumları için teklif–iş–gelir–hedef zincirini sunan bir yönetim karnesidir. Mimari stil: **modüler monolit** — tek ASP.NET Core API süreci ve tek React SPA; kiracı izolasyonu her komut/sorguda `org_id` ile. Modüller bounded context gibi ayrılır; tek veritabanı, şema sahipliği modül bazlıdır. On-prem ve mikroservis bölünmesi v1 kapsamı dışıdır. Stack: .NET 10, React 19 + TypeScript + Vite, PostgreSQL 16. Kod: API `src/api/`, SPA `src/web/`; modül iskeleti `CompanyScorecard.Api/Modules/`.

## Modules / components and ownership

| Module | Single responsibility | Owns |
|---|---|---|
| Identity / Access | Kimlik doğrulama, oturum, roller | User, oturum / token |
| Customers | Hafif müşteri kartı | Customer |
| Pipeline (Quotes) | Teklif yaşam döngüsü ve revizyon zinciri | Quote, QuoteRevision |
| Jobs & Revenue | İş, dağıtım şablonu, gelir satırları, tahsilat | Job, RevenueLine |
| Expenses | Gider girişi ve tekrar projeksiyonu | Expense |
| Targets | Dönemsel hedef ve tarihçe | Target |
| Scorecard | Karne görünümü (salt okunur aggregasyon) | (varlık yok; diğer modüllerden sorgu) |
| Import | Excel içe aktarım (müşteri, açık teklif, gider) | Geçici import job / mapping |
| EventLog | Salt ekleme denetim kaydı | EventLog |

## Communication rules

- UI yalnızca HTTP API üzerinden konuşur; SQL veya başka modülün DbContext’ine erişmez.
- Modüller arası: yalnızca public uygulama servisi / interface; olay gerekirken (ör. teklif KAZANILDI → iş açma) sync application service çağrısı v1’de yeterlidir.
- Scorecard yalnızca okur; yazma komutu barındırmaz.
- Doğrudan tablo/EF entity paylaşımı yasaktır.

## Forbidden dependencies (make them testable)

1. Scorecard hiçbir yazma API’si çağırmaz ve hiçbir tabloya yazmaz.
2. Pipeline, Jobs & Revenue’nun internal tiplerine veya depolamasına erişmez — kazanımda yalnızca public “open job from won quote” sözleşmesi.
3. Hiçbir modül başka modülün `DbContext` / şema tablosuna doğrudan erişmez.
4. SPA veya API istemcisi `org_id`’yi yetki kaynağı olarak kullanamaz; sunucu oturumdaki org’u bağlar.
5. GECİKTİ veya karne toplamları için denormalize “cache tablo” yazan kod yolu yoktur (BR-7, BR-11).

## Deliberately out of scope

v1: muhasebe entegrasyonu (Paraşüt/Logo), çoklu para birimi, teklif PDF, aktivite/görev takibi, public API, SSO, on-prem.
