# Getting Started

## Prasyarat

- .NET 10 SDK (`dotnet --version` harus 10.x)
- Salah satu:
  - Docker + Docker Compose (paling cepat, database ikut jalan), atau
  - SQL Server lokal (Developer / Express) di `localhost,1433`

## 1. Clone

```bash
git clone https://github.com/LeebSite/NusaStarter.git
cd NusaStarter
```

## 2. Jalankan dengan Docker

```bash
cp .env.example .env
docker compose up --build
```

Tunggu sampai log API muncul, lalu buka:

- Scalar (coba API): `http://localhost:5000/scalar/v1`
- Health check: `http://localhost:5000/health`

Berhenti dan hapus volume database:

```bash
docker compose down -v
```

## 3. Jalankan dengan `dotnet run`

Edit `src/NusaStarter.Api/appsettings.Development.json` — isi connection string SQL Server lokal dan `Jwt:Secret` minimal 32 karakter (jangan pakai placeholder di produksi).

**Langkah wajib sebelum run pertama — buat migrasi.** Folder `Migrations` memang belum ada di repo ini, jadi jalankan:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project src/NusaStarter.Infrastructure --startup-project src/NusaStarter.Api
dotnet ef database update --project src/NusaStarter.Infrastructure --startup-project src/NusaStarter.Api
```

Migrasi database dijalankan otomatis saat startup oleh `SeedData`. Kalau migrasi belum dibuat, startup memakai fallback `EnsureCreatedAsync` (dengan warning di log) agar run pertama tetap jalan — tapi database yang dibuat dengan cara itu harus dihapus dulu sebelum migrasi pertama ditambahkan.

```bash
dotnet restore
dotnet run --project src/NusaStarter.Api
```

## 4. Login admin demo

```
Email:    admin@demo.id
Password: Admin123!
```

Password ini hanya untuk development. Di produksi isi `SEED_ADMIN_PASSWORD` dari environment.

```bash
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@demo.id","password":"Admin123!"}'
```

Simpan `accessToken` dari respons, lalu pakai di request berikutnya:

```bash
curl http://localhost:5000/api/products \
  -H "Authorization: Bearer <accessToken>"
```

## 5. Test

```bash
dotnet build
dotnet test
```

Test unit memakai xUnit + FluentAssertions. Test integration memakai `WebApplicationFactory` + database InMemory, jadi tidak butuh SQL Server.

## Ganti database ke PostgreSQL

1. Tambah package ke Infrastructure:
   ```bash
   dotnet add src/NusaStarter.Infrastructure package Npgsql.EntityFrameworkCore.PostgreSQL
   ```
2. Di `src/NusaStarter.Infrastructure/DependencyInjection/DependencyInjection.cs`, ganti:
   ```csharp
   options.UseSqlServer(connectionString, ...)
   ```
   menjadi:
   ```csharp
   options.UseNpgsql(connectionString);
   ```
3. Ganti connection string di `appsettings.json`:
   ```
   Host=localhost;Database=NusaStarterDb;Username=postgres;Password=...
   ```
4. Hapus migrasi lama (jika ada) dan buat migrasi baru seperti langkah di atas.

## Troubleshooting

- **Login gagal 401 padahal password benar:** pastikan seed sudah jalan dan database tidak dihapus di tengah jalan. Cek log API saat startup.
- **SQL Server tidak bisa connect di Docker:** pastikan `SA_PASSWORD` di `.env` memenuhi syarat password SQL Server (minimal 8 karakter, ada huruf besar, kecil, dan angka/simbol).
- **Port 5000 sudah dipakai:** ubah mapping di `docker-compose.yml` (misal `"5001:8080"`).
- **`Jwt:Secret belum dikonfigurasi`:** isi `Jwt:Secret` di `appsettings.Development.json` atau environment `Jwt__Secret` dengan string acak minimal 32 karakter.
- **Request dari frontend ditolak CORS:** isi `Cors:AllowedOrigins` di `appsettings.Development.json` dengan origin frontend-mu (misal `http://localhost:3000`). Di Development, kalau daftar origin kosong, API mengizinkan semua origin — di luar Development, daftar kosong berarti tidak ada origin yang diizinkan.
- **Seed gagal `Password admin seed belum diisi`:** isi environment `SEED_ADMIN_PASSWORD` atau `Seed:AdminPassword` di konfigurasi. Password demo `Admin123!` hanya berlaku di Development.

## Provider database di v2

Sejak v2, provider dipilih lewat konfigurasi `Database:Provider`, tanpa mengubah kode:

- `SqlServer` adalah default. Connection string contoh: `Server=localhost,1433;Database=NusaStarterDb;User Id=sa;Password=...`
- `PostgreSql` memakai Npgsql. Connection string contoh: `Host=localhost;Port=5432;Database=NusaStarterDb;Username=postgres;Password=...`

Di Docker Compose, SQL Server tetap yang berjalan secara default. PostgreSQL tersedia sebagai profile opsional:

```bash
docker compose --profile postgres up
```

Untuk benar-benar memakai PostgreSQL dari API, set `DATABASE_PROVIDER=PostgreSql` dan ganti `ConnectionStrings__DefaultConnection` pada service `api` di `docker-compose.yml` ke format PostgreSQL dengan host `postgres`.

Migrasi EF Core terpisah per provider. Migrasi yang dibuat untuk SQL Server tidak dipakai untuk PostgreSQL, begitu juga sebaliknya. Saat berganti provider, buat migrasi awal baru untuk provider tujuan, misalnya dengan folder output migrasi khusus provider tersebut, lalu jalankan `dotnet ef database update`. Jangan mencampur file migrasi dua provider dalam satu folder tanpa strategi yang jelas.

## Email dan auth di v2

Konfigurasi email ada di bagian `Email` pada appsettings: `Host`, `Port`, `Username`, `Password`, `From`, dan `UseSsl`. Isi password lewat environment, misalnya `Email__Password`, jangan commit password asli. Bila `Email:Host` kosong, email hanya dicatat di log dan aplikasi tetap jalan, cocok untuk development lokal.

Endpoint baru: `POST /api/auth/resend-confirmation`, `POST /api/auth/confirm-email`, `POST /api/auth/forgot-password`, dan `POST /api/auth/reset-password`. Respons kirim ulang dan lupa password selalu generik supaya tidak membocorkan apakah email terdaftar.

Isi `App:BaseUrl` bila frontend punya halaman konfirmasi dan reset password, misalnya `http://localhost:3000`. Bila kosong, isi email berisi token yang bisa dikirim client ke endpoint di atas.

`Auth:RequireEmailConfirmation` default `false`. Bila diubah menjadi `true`, pengguna yang emailnya belum terkonfirmasi tidak bisa login. Aktifkan hanya setelah pengiriman email benar-benar jalan.

## Upload file, background job, dan cache di v2

Upload file tersedia di `POST /api/files/upload` dengan form-data field `file`, wajib login. Implementasi bawaan menyimpan ke folder lokal dari `Storage:LocalPath`, dengan batas `Storage:MaxSizeMb` dan daftar `Storage:AllowedExtensions`. Nama file selalu dibuat baru memakai GUID.

Untuk S3-compatible, konfigurasi contoh ada di `Storage:S3` (`Endpoint`, `Bucket`, `AccessKey`, `SecretKey`, `Region`). Implementasi S3 belum disertakan di v2 ini. Buat class baru yang mengimplementasikan `IFileStorageService`, lalu ganti registrasi di Infrastructure DependencyInjection. Jangan isi secret S3 asli di appsettings yang ter-commit, pakai environment.

Background job memakai antrean `Channel` dan hosted service, tanpa package tambahan. Contohnya `POST /api/jobs/example` wajib login. Untuk job terjadwal, retry, dan dashboard, naikkan implementasi `IBackgroundJobQueue` ke Hangfire atau Quartz.

Cache memakai `ICacheService`. Bila `ConnectionStrings:Redis` kosong, aplikasi memakai memory cache. Bila diisi, misalnya `localhost:6379`, aplikasi memakai Redis. Daftar Products di-cache satu menit dan dibersihkan saat produk dibuat, diubah, atau dihapus.

## Observability di v2

OpenTelemetry menginstrumentasikan request ASP.NET Core. Di Development, trace ditulis ke console. Untuk mengirim trace ke collector, isi `OpenTelemetry:OtlpEndpoint`, misalnya `http://localhost:4317`, lewat appsettings atau environment `OpenTelemetry__OtlpEndpoint`.

Endpoint `GET /health` sekarang memeriksa database lewat DbContext, bukan hanya memastikan proses aplikasi hidup.

Test arsitektur memeriksa arah dependensi assembly: Domain tidak bergantung ke layer lain, Application tidak bergantung ke Infrastructure dan Api. Integration test fitur v2 memakai database InMemory, email log-only, memory cache, dan folder upload sementara, jadi tidak butuh SMTP, Redis, atau S3 sungguhan. Testcontainers untuk database nyata belum ditambahkan dan dicatat sebagai pekerjaan berikutnya setelah build dan test dasar terbukti hijau.
