using NusaStarter.Domain.Entities;
using NusaStarter.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace NusaStarter.Infrastructure.Persistence.Seed;

public static class SeedData
{
    public static readonly string[] PermissionKeys =
    [
        "users.read",
        "users.manage",
        "products.read",
        "products.create",
        "products.update",
        "products.delete"
    ];

    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Database.IsInMemory())
        {
            await db.Database.EnsureCreatedAsync();
        }
        else
        {
            await db.Database.MigrateAsync();
        }

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        foreach (var (name, description) in new[] { ("Admin", "Administrator sistem"), ("User", "Pengguna biasa") })
        {
            if (!await roleManager.RoleExistsAsync(name))
            {
                await roleManager.CreateAsync(new AppRole { Name = name, Description = description });
            }
        }

        foreach (var key in PermissionKeys)
        {
            if (!await db.Permissions.AnyAsync(p => p.Key == key))
            {
                db.Permissions.Add(new Permission { Key = key, Description = $"Izin {key}" });
            }
        }
        await db.SaveChangesAsync();

        var allPermissions = await db.Permissions.ToListAsync();
        var adminRole = await roleManager.FindByNameAsync("Admin");
        if (adminRole is not null)
        {
            foreach (var permission in allPermissions)
            {
                if (!await db.RolePermissions.AnyAsync(rp => rp.RoleId == adminRole.Id && rp.PermissionId == permission.Id))
                {
                    db.RolePermissions.Add(new RolePermission { RoleId = adminRole.Id, PermissionId = permission.Id });
                }
            }
            await db.SaveChangesAsync();
        }

        // Password admin HANYA dari environment / appsettings.Development.
        // Nilai fallback di bawah ini hanya untuk development lokal.
        // JANGAN pakai di produksi — isi SEED_ADMIN_PASSWORD di environment.
        var adminPassword = Environment.GetEnvironmentVariable("SEED_ADMIN_PASSWORD")
            ?? config["Seed:AdminPassword"]
            ?? "Admin123!";
        const string adminEmail = "admin@demo.id";

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new AppUser { UserName = adminEmail, Email = adminEmail, FullName = "Administrator" };
            var created = await userManager.CreateAsync(admin, adminPassword);
            if (created.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }

        if (!await db.Products.AnyAsync())
        {
            db.Products.AddRange(
                new Product { Name = "Kopi Gula Aren", Description = "Kopi susu gula aren 250 ml", Price = 15000, Stock = 50, IsAvailable = true },
                new Product { Name = "Teh Melati", Description = "Teh melati hangat", Price = 8000, Stock = 100, IsAvailable = true },
                new Product { Name = "Mie Goreng", Description = "Mie goreng telur", Price = 12000, Stock = 30, IsAvailable = true },
                new Product { Name = "Nasi Goreng", Description = "Nasi goreng ayam", Price = 15000, Stock = 25, IsAvailable = true },
                new Product { Name = "Es Jeruk", Description = "Es jeruk peras", Price = 7000, Stock = 80, IsAvailable = true });
            await db.SaveChangesAsync();
        }
    }
}
