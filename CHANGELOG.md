# Changelog

Semua perubahan penting pada proyek ini dicatat di file ini.

Format mengikuti [Keep a Changelog](https://keepachangelog.com/id/1.1.0/).

## [1.0.0] - 2026-12-08

Rilis stabil pertama NusaStarter — template API .NET yang siap dipakai untuk memulai proyek baru dalam 10 menit, tanpa setup auth, role, dan validasi dari nol lagi.

### Ditambahkan

- Clean Architecture 4 layer: Domain, Application, Infrastructure, Api (.NET 10, C# 14)
- Auth JWT (access token 15 menit) + refresh token (7 hari) dengan ASP.NET Core Identity
- Role + Permission (`users.read`, `users.manage`, `products.read`, `products.create`, `products.update`, `products.delete`) dan otorisasi berbasis policy permission
- Audit otomatis, soft delete, pagination + search + sorting generik
- Validasi FluentValidation, Result pattern, ProblemDetails, dan global exception handler
- Rate limiting login, register, dan refresh (5/menit), health check `/health`, Serilog, Swagger/OpenAPI + Scalar
- CORS dibaca dari konfigurasi `Cors:AllowedOrigins`
- Contoh modul Products lengkap (CRUD) sebagai pola copy-paste fitur baru
- Test unit + integration (xUnit + FluentAssertions)
- Docker + docker-compose (API + SQL Server 2022) dan template `dotnet new` (`nusastarter`)
- Dokumentasi: `README.md`, `docs/ARCHITECTURE.md`, `docs/GETTING_STARTED.md`, `docs/ADD_FEATURE.md`, `CONTRIBUTING.md`

### Diperbaiki (Batch 1 — Hardening)

- Refresh token dan register sekarang memuat permission seperti login, jadi permission tidak hilang setelah refresh
- Refresh token disimpan sebagai hash SHA256, bukan plaintext — token refresh lama dari sebelum Batch 1 jadi tidak valid
- Secret default dikeluarkan dari `appsettings.json`; password admin seed wajib diisi lewat environment di luar Development, dan `Jwt:Secret` divalidasi minimal 32 karakter
- Endpoint Products memakai policy permission (`products.read/create/update/delete`), bukan lagi `Roles="Admin"`; role User hanya bisa baca produk
- Rate limit ditambahkan untuk register dan refresh, selain login
- CORS tidak lagi `AllowAnyOrigin`; daftar origin dibaca dari konfigurasi dan fail closed di luar Development
- Duplikasi `TargetFramework`/`Nullable`/`ImplicitUsings` dihapus dari tiap `.csproj` (diatur `Directory.Build.props`) dan urutan `using` dirapikan
- Test baru: refresh token tetap membawa permission dan user biasa ditolak 403 saat membuat produk

### Catatan

- **Build dan test belum terverifikasi di lingkungan ini** — jalankan `dotnet build` dan `dotnet test` di laptop sebelum memakai rilis ini, dan laporkan error bila ada.
- **Folder `Migrations` belum ada di repo.** Sebelum run pertama di SQL Server, wajib buat migrasi pertama: `dotnet ef migrations add InitialCreate --project src/NusaStarter.Infrastructure --startup-project src/NusaStarter.Api`, lalu `dotnet ef database update` dengan argumen yang sama. Startup memakai fallback `EnsureCreatedAsync` bila migrasi belum ada, tapi database hasil fallback harus dihapus dulu sebelum migrasi pertama ditambahkan.
- **`.github/workflows/ci.yml` belum ada di GitHub** dan masih harus ditambahkan manual lewat web GitHub (Add file → Create new file, path `.github/workflows/ci.yml`) karena izin Workflows. Jadi **badge CI dan klaim CI hijau belum bisa dibuktikan** sampai file itu ditambahkan dan workflow pertama berjalan.
- Rilis ini bukan klaim "production-ready tanpa bukti" — jalankan build, test, dan migrasi di atas dulu sebelum memakai template ini untuk proyek produksi.
