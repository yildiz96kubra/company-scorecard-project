# Şirket Karnesi

Proje bazlı çalışan şirketlerin hedef–gerçekleşme karnesi: teklif hattı, işler ve gelir, giderler
ve hedefler tek ekranda. Ürün ve kurallar: [`docs/domain.md`](docs/domain.md).

Bugünkü durum: **walking skeleton** (spec 0001). Uygulama kabuğu ve "Sistem durumu" sayfası
tarayıcı → API → veritabanı zincirinin uçtan uca çalıştığını gösterir; iş ekranları sonraki
spec'lerde gelir.

## Yığın

.NET 10 (ASP.NET Core, modüler monolit) · PostgreSQL 18 · React 19 + TypeScript + Vite.
Sürümler ve sabitleme: [`docs/conventions.md`](docs/conventions.md); yapı:
[`docs/architecture.md`](docs/architecture.md).

## Gereksinimler

- .NET SDK 10 (`global.json`)
- Node 26 (`frontend/.nvmrc`)
- Docker (entegrasyon testleri ve yerel PostgreSQL için)

## Yerelde çalıştırma

```sh
# 1) PostgreSQL 18
docker run -d --name scorecard-db -e POSTGRES_PASSWORD=<yerel-parola> -p 5432:5432 postgres:18

# 2) Şema — tablo sahibi bağlantısıyla (RLS ve scorecard_app rolü dahil)
export ConnectionStrings__ScoreCardMigrations="Host=localhost;Port=5432;Username=postgres;Password=<yerel-parola>;Database=postgres"
dotnet run --project backend/src/Host -- migrate

# 3) Uygulamanın giriş kullanıcısı: RLS'yi aşamayan scorecard_app grubuna üye (bir kez)
docker exec scorecard-db psql -U postgres -c "CREATE ROLE scorecard_app_login LOGIN PASSWORD '<uygulama-parolası>' IN ROLE scorecard_app"

# 4) API — bağlantı dizesi yalnız ortamdan ya da user-secrets'tan gelir (docs/security.md)
export ConnectionStrings__ScoreCard="Host=localhost;Port=5432;Username=scorecard_app_login;Password=<uygulama-parolası>;Database=postgres"
dotnet run --project backend/src/Host --urls http://localhost:5000

# 5) Önyüz (Vite, /api isteklerini 5000'e yönlendirir; başka adres: SCORECARD_API_URL)
npm ci --prefix frontend
npm run --prefix frontend dev
```

Bağlantı dizesi verilmezse API yine açılır; "Sistem durumu" veritabanını **ulaşılamıyor** gösterir.
Uygulama açılınca giriş ekranı gelir: "Kurum oluşturun" ile ilk kurumu ve sahibini kaydedin.
Uygulamayı süper kullanıcıyla (`postgres`) çalıştırmayın: süper kullanıcı RLS'yi aşar.

## Doğrulama

```sh
./scripts/check --fast   # iç döngü: derleme, biçim, birim + mimari testler, lint, tipler, bileşen testleri
./scripts/check          # tam sözleşme: + PostgreSQL 18 entegrasyon testleri, bağımlılık taraması
```

Adımlar [`scripts/check.conf`](scripts/check.conf)'ta; CI aynı tam sözleşmeyi çalıştırır.
Test stratejisi: [`docs/testing.md`](docs/testing.md).

## Nasıl çalışıyoruz

Proje [ANEW](docs/commands.md) süreciyle yürür: her değişiklik bir spec'le başlar
(`specs/active/`), plan onaylanır, `scripts/check` yeşil olmadan iş bitmez. Kurallar
[`AGENTS.md`](AGENTS.md)'de; komutlar [`docs/commands.md`](docs/commands.md); git akışı
[`docs/git.md`](docs/git.md); güvenlik [`docs/security.md`](docs/security.md); kararlar
[`docs/decisions/`](docs/decisions/).
