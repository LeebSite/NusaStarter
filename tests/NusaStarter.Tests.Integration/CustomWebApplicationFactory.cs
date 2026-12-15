using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NusaStarter.Infrastructure.Persistence;

namespace NusaStarter.Tests.Integration;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            // Secret test yang panjang, hanya untuk integration test.
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "TEST_SECRET_MIN_32_CHARACTERS_LONG_FOR_INTEGRATION_ONLY_123456",
                ["Jwt:Issuer"] = "NusaStarter",
                ["Jwt:Audience"] = "NusaStarter",
                ["Seed:AdminPassword"] = "Admin123!",
                ["Email:Host"] = "",
                ["Auth:RequireEmailConfirmation"] = "false",
                ["Storage:LocalPath"] = Path.Combine(Path.GetTempPath(), "nusastarter-test-uploads")
            });
        });

        builder.ConfigureServices(services =>
        {
            // Ganti SQL Server dengan InMemory supaya test tidak butuh database nyata.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            // Nama database unik per factory agar seeding antar test class paralel tidak bentrok.
            var databaseName = $"TestDb-{Guid.NewGuid()}";
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
        });
    }
}
