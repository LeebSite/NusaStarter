# Cara Tambah Fitur Baru

Contoh di bawah memakai fitur **Booking** — salin pola dari modul **Products** yang sudah lengkap.

## Langkah 1: Entity di Domain

Buat `src/NusaStarter.Domain/Entities/Booking.cs`:

```csharp
using NusaStarter.Domain.Common;

namespace NusaStarter.Domain.Entities;

public class Booking : AuditableEntity
{
    public string CustomerName { get; set; } = string.Empty;
    public DateTimeOffset Date { get; set; }
    public decimal TotalPrice { get; set; }
}
```

## Langkah 2: Daftarkan ke DbContext

Di `src/NusaStarter.Infrastructure/Persistence/AppDbContext.cs`:

```csharp
public DbSet<Booking> Bookings => Set<Booking>();
```

Tambahkan juga ke `IAppDbContext` di Application:

```csharp
DbSet<Booking> Bookings { get; }
```

Buat konfigurasi EF di `Persistence/Configurations/BookingConfiguration.cs` (lihat `ProductConfiguration.cs` sebagai contoh), lalu buat migrasi:

```bash
dotnet ef migrations add AddBookings --project src/NusaStarter.Infrastructure --startup-project src/NusaStarter.Api
```

## Langkah 3: Salin folder Products

```bash
cp -r src/NusaStarter.Application/Features/Products \
      src/NusaStarter.Application/Features/Bookings
```

Lalu di dalam folder `Bookings`, ubah:

- `ProductDto` → `BookingDto`
- `CreateProductCommand` → `CreateBookingCommand` (dan validatornya)
- `UpdateProductCommand`, `DeleteProductCommand`, `GetProductByIdQuery`, `ListProductsQuery` — sesuaikan nama dan field-nya

Jangan ubah pola dasarnya: Command/Query adalah `record`, Handler `IRequestHandler<...>`, Validator `AbstractValidator<...>`, dan Handler hanya memakai `IAppDbContext`.

## Langkah 4: Controller

Salin `src/NusaStarter.Api/Controllers/ProductsController.cs` menjadi `BookingsController.cs`, ganti nama class, route, dan tipe Command/Query-nya. Atur `[Authorize(Roles = "Admin")]` hanya untuk endpoint yang memang butuh admin.

## Langkah 5: Permission (opsional, tapi disarankan)

Tambahkan permission baru di `SeedData.PermissionKeys`:

```csharp
"bookings.read",
"bookings.create",
"bookings.update",
"bookings.delete"
```

Permission ini otomatis diberikan ke role Admin saat seed.

## Langkah 6: Test

Tambahkan test validator di `tests/NusaStarter.Tests.Unit/` — salin `CreateProductValidatorTests.cs` dan sesuaikan. Lalu jalankan:

```bash
dotnet build
dotnet test
```

## Checklist sebelum Pull Request

- [ ] Handler async + `CancellationToken`
- [ ] Validator untuk semua input dari client
- [ ] Error bisnis memakai `Result.Failure(...)`, bukan throw exception
- [ ] Endpoint admin dilindungi `[Authorize(Roles = "Admin")]`
- [ ] Migrasi dibuat dan test hijau
