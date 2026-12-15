using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using OpenTelemetry.Trace;

namespace NusaStarter.Api.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration config,
        bool isDevelopment)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddOpenApi();
        // Health check database didaftarkan di Infrastructure.
        // OpenTelemetry: console exporter di Development,
        // OTLP bila OpenTelemetry:OtlpEndpoint diisi.
        services.AddOpenTelemetry()
            .WithTracing(tracing =>
            {
                tracing.AddAspNetCoreInstrumentation();
                if (isDevelopment)
                {
                    tracing.AddConsoleExporter();
                }

                var otlpEndpoint = config["OpenTelemetry:OtlpEndpoint"];
                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                {
                    tracing.AddOtlpExporter(options => options.Endpoint = new Uri(otlpEndpoint));
                }
            });

        // CORS dari konfigurasi "Cors:AllowedOrigins".
        // Di Development, kalau daftarnya kosong, baru dilonggarkan
        // ke semua origin. Di luar Development, daftar kosong berarti
        // tidak ada origin yang diizinkan (fail closed).
        var allowedOrigins = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options =>
        {
            options.AddPolicy("Default", policy =>
            {
                if (allowedOrigins.Length > 0)
                {
                    policy.WithOrigins(allowedOrigins);
                }
                else if (isDevelopment)
                {
                    policy.AllowAnyOrigin();
                }

                policy.AllowAnyHeader().AllowAnyMethod();
            });
        });

        // Rate limiting auth: 5 percobaan per menit per IP.
        // "login" dipakai Login dan Refresh, "register" untuk Register.
        services.AddRateLimiter(options =>
        {
            options.AddFixedWindowLimiter("login", limiter =>
            {
                limiter.PermitLimit = 5;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
            });
            options.AddFixedWindowLimiter("register", limiter =>
            {
                limiter.PermitLimit = 5;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
            });
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        });

        return services;
    }
}
