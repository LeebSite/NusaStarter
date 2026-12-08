# Arsitektur

Template ini memakai Clean Architecture versi sederhana — 4 project, bukan microservices, bukan DDD berat. Tujuannya: gampang dibaca developer baru, tapi cukup rapi untuk proyek enterprise.

## Diagram dependensi

```
Api → Application → Domain
Api → Infrastructure → Application → Domain
Infrastructure → Domain
```

Aturan utama: **Domain tidak boleh bergantung ke project lain.** Application hanya tahu Domain dan interface-nya sendiri. Infrastructure yang mengimplementasikan interface itu. Api hanya memanggil MediatR dan mengatur HTTP.

## Layer

### Domain — `NusaStarter.Domain`

Tempat entity dan aturan bisnis paling dasar. Tidak ada dependensi ke EF Core, MediatR, atau framework lain — kecuali `Microsoft.Extensions.Identity.Core` untuk `AppUser` / `AppRole`.

Isinya:

- `Common/BaseEntity` — `Id Guid`
- `Common/AuditableEntity` — `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `IsDeleted`, `DeletedAt`
- `Identity/AppUser`, `AppRole`, `Permission`, `RolePermission`, `RefreshToken`
- `Entities/Product` — contoh entity

### Application — `NusaStarter.Application`

Tempat use case. Satu fitur = satu folder di `Features/`, berisi Command/Query, Validator, Handler, dan DTO.

Isinya:

- `Common/Models/Result`, `Result<T>`, `Error`, `PagedResult<T>`, `PaginationParams`
- `Common/Interfaces/IAppDbContext`, `ICurrentUserService`, `ITokenService`, `IDateTimeService`
- `Common/Behaviors/ValidationBehavior`, `LoggingBehavior` (pipeline MediatR)
- `Features/Auth` — Register, Login, RefreshToken, Logout
- `Features/Products` — Create, Update, Delete, GetById, List (contoh lengkap)
- `Features/Users` — GetMe, ListUsers

Handler selalu async, menerima `CancellationToken`, dan hanya memakai `IAppDbContext` — tidak pernah memakai `DbContext` langsung. Ini yang membuat handler gampang di-test.

### Infrastructure — `NusaStarter.Infrastructure`

Implementasi teknis: database, Identity, JWT, dan waktu.

Isinya:

- `Persistence/AppDbContext` — `IdentityDbContext<AppUser, AppRole, Guid>`, query filter soft-delete untuk `Product`, audit otomatis di `SaveChangesAsync`
- `Persistence/Configurations/` — konfigurasi EF per entity (panjang kolom, index, relasi)
- `Persistence/Seed/SeedData` — role Admin/User, permission, admin demo, 5 produk contoh
- `Services/DateTimeService`, `CurrentUserService`, `TokenService`

### Api — `NusaStarter.Api`

Lapisan HTTP saja: controller tipis, `Program.cs`, middleware, dan konfigurasi.

Isinya:

- `Controllers/AuthController`, `ProductsController`, `UsersController`
- `Middleware/GlobalExceptionHandler` — mengembalikan ProblemDetails, tidak pernah log password/token
- `Program.cs` — Serilog, Swagger/OpenAPI + Scalar (Development), CORS, rate limiting login, register, dan refresh, health check

## Alur request

```
HTTP → Controller → MediatR → ValidationBehavior → LoggingBehavior → Handler
     → IAppDbContext / UserManager / ITokenService → Database
     ← Result<T> → Controller → HTTP (200 / 400 / 401 / 404)
```

Error tidak dilempar sebagai exception untuk kasus bisnis (misal produk tidak ditemukan). Handler mengembalikan `Result.Failure(Error.NotFound(...))`, controller mengubahnya menjadi status HTTP yang sesuai. Exception hanya untuk kesalahan tak terduga, dan ditangani `GlobalExceptionHandler`.

## Auth & otorisasi

- Login memakai ASP.NET Core Identity (`UserManager.CheckPasswordAsync`), bukan hash manual.
- Access token JWT 15 menit, refresh token 7 hari. Refresh token disimpan di database sebagai hash SHA256 (bukan plaintext) agar bisa dicabut (logout / refresh) tanpa membocorkan token asli kalau database bocor. Token refresh yang lama di-revoke saat refresh (rotasi).
- Permission dimuat dari tabel `Permissions` + `RolePermissions` lewat satu helper (`PermissionLoader`) — dipakai Login, Register, dan Refresh, supaya permission di token selalu sama dan tidak hilang setelah refresh.
- Otorisasi berbasis policy permission, bukan `Roles`: setiap permission punya policy di `AddAuthorization` yang mensyaratkan claim `permission`. Contoh: `ProductsController` memakai `products.read` (List/Get), `products.create`, `products.update`, `products.delete`; `UsersController` memakai `users.read`. Role User di-seed hanya dengan `products.read`, Admin dengan semua permission.
- Login, register, dan refresh dibatasi 5 percobaan per menit (rate limiting). CORS dibaca dari konfigurasi `Cors:AllowedOrigins`; `AllowAnyOrigin` hanya dipakai di Development bila daftar origin kosong, di luar itu daftar kosong berarti tidak ada origin yang diizinkan.

## Database

Default SQL Server. `AppDbContext` memakai `UseSqlServer` di `AddInfrastructure`. Untuk PostgreSQL, lihat README bagian "Cara ganti database ke PostgreSQL" — cukup ganti provider dan connection string, tanpa mengubah handler.

Migrasi: folder `Migrations` tidak di-commit di template ini — buat migrasi pertama di proyekmu dengan `dotnet ef migrations add InitialCreate` sebelum run pertama (lihat README). `SeedData` menjalankan `MigrateAsync` saat startup; kalau belum ada migrasi sama sekali, ia memakai fallback `EnsureCreatedAsync` dengan warning di log, dan kalau `MigrateAsync` gagal karena kesalahan migrasi (`InvalidOperationException`), ia juga jatuh ke `EnsureCreatedAsync`. Kesalahan lain (misal koneksi) tetap dilempar, tidak disembunyikan. Perhatian: database yang dibuat lewat `EnsureCreatedAsync` harus dihapus dulu sebelum migrasi pertama ditambahkan.

Soft delete: `IsDeleted = true` + `DeletedAt` diisi saat delete. Query filter di `OnModelCreating` menyembunyikan data yang sudah dihapus dari semua query biasa.

## Batasan yang diketahui

- Handler mengakses database lewat `IAppDbContext` yang mengekspos `DbSet<T>` langsung, bukan repository. Disengaja demi kesederhanaan template; kalau proyek butuh aturan query terpusat (misal multi-tenant), bungkus akses data di repository.
