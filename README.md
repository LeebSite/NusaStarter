# NusaStarter

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Version: 2.0.0](https://img.shields.io/badge/version-2.0.0-blue)](CHANGELOG.md)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![Build](https://github.com/LeebSite/NusaStarter/actions/workflows/ci.yml/badge.svg)](https://github.com/LeebSite/NusaStarter/actions/workflows/ci.yml)
[![Smoke Test Runtime](https://github.com/LeebSite/NusaStarter/actions/workflows/smoke.yml/badge.svg)](https://github.com/LeebSite/NusaStarter/actions/workflows/smoke.yml)

Template API .NET yang siap produksi untuk memulai proyek baru dalam 10 menit — tanpa setup auth, role, dan validasi dari nol lagi.

> Production-ready ASP.NET Core 10 Clean Architecture starter kit with JWT Auth, Roles & Permissions, Audit Log, and Docker.

## Isi v2.0.0

- Clean Architecture 4 layer: Domain, Application, Infrastructure, Api
- Auth JWT + refresh token (access 15 menit, refresh 7 hari), ASP.NET Core Identity
- Role + Permission (`users.read`, `products.create`, dan seterusnya)
- Audit otomatis, soft delete, pagination + search + sorting generik
- Validasi FluentValidation, Result pattern, ProblemDetails, global exception handler
- Rate limiting login, register, dan refresh (5/menit), health check `/health`, Serilog, Swagger/OpenAPI + Scalar
- Otorisasi berbasis policy permission — endpoint produk memakai policy `products.read/create/update/delete`; role User hanya bisa baca produk
- Refresh token disimpan sebagai hash SHA256 (bukan plaintext) dan permission ikut terbawa setelah refresh
- CORS dibaca dari konfigurasi `Cors:AllowedOrigins`, bukan `AllowAnyOrigin`
- Contoh modul Products lengkap (CRUD) sebagai pola copy-paste fitur baru
- Test unit + integration, GitHub Actions CI, Docker + docker-compose (API + SQL Server)
- Provider database bisa dipilih lewat `Database:Provider`: SQL Server (default) atau PostgreSQL
- Konfirmasi email, lupa dan reset password, deteksi pemakaian ulang refresh token
- Upload file lokal, background job ringan, caching memory atau Redis
- OpenTelemetry, health check database, dan architecture test

## Rilis

Rilis terbaru: **v2.0.0**, terverifikasi GitHub Actions pada 15 Desember 2026 dengan CI hijau 22 dari 22 test dan smoke test runtime docker compose sukses termasuk login admin demo. Lihat [CHANGELOG.md](CHANGELOG.md), [docs/MIGRASI_V2.md](docs/MIGRASI_V2.md), dan halaman [Releases](https://github.com/LeebSite/NusaStarter/releases).

## Quick Start — 3 langkah

### Opsi A: Docker (paling cepat)

```bash
git clone https://github.com/LeebSite/NusaStarter.git
cd NusaStarter
cp .env.example .env
docker compose up --build
```

Buka `http://localhost:5000/scalar/v1` untuk coba API.

### Opsi B: dotnet run (butuh SQL Server lokal)

```bash
git clone https://github.com/LeebSite/NusaStarter.git
cd NusaStarter
dotnet restore
dotnet run --project src/NusaStarter.Api
```

Pastikan connection string di `appsettings.Development.json` menunjuk ke SQL Server lokalmu, lalu buat migrasi pertama (wajib — folder `Migrations` belum ada di repo):

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project src/NusaStarter.Infrastructure --startup-project src/NusaStarter.Api
dotnet ef database update --project src/NusaStarter.Infrastructure --startup-project src/NusaStarter.Api
```

Migrasi juga dijalankan otomatis saat seed di startup. Kalau migrasi belum dibuat, startup memakai fallback `EnsureCreatedAsync` (dengan warning di log) agar run pertama tetap jalan — tapi database yang dibuat dengan cara itu harus dihapus dulu sebelum migrasi pertama ditambahkan, karena EF Core tidak bisa menggabungkan skema `EnsureCreated` dengan migrasi.

### Login admin demo

```
Email:    admin@demo.id
Password: Admin123!
```

Password di atas hanya untuk development. Di produksi, isi `SEED_ADMIN_PASSWORD` dari environment dan ganti segera setelah login pertama.

Contoh login:

```bash
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@demo.id","password":"Admin123!"}'
```

## Struktur folder

```
src/
  NusaStarter.Domain/         # Entity, Identity, tanpa dependensi luar
  NusaStarter.Application/    # Use case (MediatR), validator, Result
  NusaStarter.Infrastructure/ # DbContext, Identity, JWT, Seed
  NusaStarter.Api/            # Controller, Program.cs, middleware
tests/
  NusaStarter.Tests.Unit/
  NusaStarter.Tests.Integration/
docs/
  ARCHITECTURE.md
  GETTING_STARTED.md
  ADD_FEATURE.md
```

Penjelasan lengkap: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

## Cara tambah fitur baru

Salin folder `src/NusaStarter.Application/Features/Products` menjadi fitur barumu, lalu ikuti langkah di [docs/ADD_FEATURE.md](docs/ADD_FEATURE.md). Polanya sama: Command/Query + Validator + Handler + DTO + Controller.

## Cara ganti database ke PostgreSQL

Sejak v2, cukup ubah konfigurasi, tanpa mengubah kode:

1. Set `Database:Provider` menjadi `PostgreSql`, atau environment `Database__Provider=PostgreSql`.
2. Ganti `ConnectionStrings:DefaultConnection` ke format PostgreSQL, misalnya `Host=localhost;Port=5432;Database=NusaStarterDb;Username=postgres;Password=...`
3. Buat migrasi awal khusus PostgreSQL. Migrasi SQL Server dan PostgreSQL terpisah, jangan dicampur.

Detail: [docs/GETTING_STARTED.md](docs/GETTING_STARTED.md) dan [docs/MIGRASI_V2.md](docs/MIGRASI_V2.md)

## Pakai sebagai template `dotnet new`

```bash
dotnet new install NusaStarter
dotnet new nusastarter -n TokoSaya
cd TokoSaya
dotnet run --project src/NusaStarter.Api
```

Atau klik **Use this template** di halaman GitHub repo ini.

## Perintah yang sering dipakai

```bash
dotnet build
dotnet test
dotnet ef migrations add NamaMigrasi --project src/NusaStarter.Infrastructure --startup-project src/NusaStarter.Api
docker compose up --build
docker compose down -v   # hapus juga volume database
```

## CI GitHub Actions (tambah manual)

File `.github/workflows/ci.yml` belum ada di repo ini — file workflow tidak bisa dibuat lewat GitHub App yang dipakai untuk push awal. Tambahkan manual lewat web GitHub: **Add file → Create new file**, path `.github/workflows/ci.yml`, lalu salin isi file yang sama dari template (atau dari clone lokal). Isinya: build + test di .NET 10 setiap push dan pull request ke `main`.

## Batasan yang diketahui

- Handler mengakses database lewat `IAppDbContext` yang mengekspos `DbSet<T>` langsung, bukan lewat repository. Ini disengaja untuk kesederhanaan template, tapi berarti aturan query (misal filter tenant) tidak terpusat — kalau proyekmu butuh itu, bungkus akses data di repository.

## Topics yang disarankan di GitHub

`aspnet-core`, `dotnet`, `clean-architecture`, `starter-kit`, `boilerplate`, `cqrs`, `jwt`, `entity-framework-core`, `dotnet-template`

## Kontribusi

Baca [CONTRIBUTING.md](CONTRIBUTING.md). Cari label `good first issue` kalau baru pertama kali kontribusi.

## Lisensi

MIT — Copyright (c) 2026 Muhammad Ghalib Pradipa. Lihat [LICENSE](LICENSE).
