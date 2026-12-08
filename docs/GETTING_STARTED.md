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

```bash
dotnet restore
dotnet run --project src/NusaStarter.Api
```

Migrasi database dijalankan otomatis saat startup oleh `SeedData`. Kalau mau buat migrasi sendiri:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add Initial --project src/NusaStarter.Infrastructure --startup-project src/NusaStarter.Api
dotnet ef database update --project src/NusaStarter.Infrastructure --startup-project src/NusaStarter.Api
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
