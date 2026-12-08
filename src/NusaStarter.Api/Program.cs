using NusaStarter.Api.DependencyInjection;
using NusaStarter.Api.Middleware;
using NusaStarter.Application.DependencyInjection;
using NusaStarter.Infrastructure.DependencyInjection;
using NusaStarter.Infrastructure.Persistence.Seed;
using Scalar.AspNetCore;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    builder.Services.AddApiServices(builder.Configuration, builder.Environment.IsDevelopment());
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();

    var app = builder.Build();

    app.UseExceptionHandler();
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference();
    }

    app.UseCors("Default");
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHealthChecks("/health");

    // Seed role, permission, admin demo, dan produk contoh.
    // Di produksi, pastikan SEED_ADMIN_PASSWORD diisi dari environment.
    await SeedData.InitializeAsync(app.Services, builder.Configuration);

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Aplikasi gagal dijalankan.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// Dibutuhkan WebApplicationFactory pada integration test.
public partial class Program
{
}
