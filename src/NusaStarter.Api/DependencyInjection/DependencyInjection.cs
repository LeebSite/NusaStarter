using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace NusaStarter.Api.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddOpenApi();
        services.AddHealthChecks();

        services.AddCors(options =>
        {
            options.AddPolicy("Default", policy => policy
                .AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod());
        });

        // Rate limiting khusus login: 5 percobaan per menit per IP.
        services.AddRateLimiter(options =>
        {
            options.AddFixedWindowLimiter("login", limiter => limiter
                .PermitLimit = 5
                .Window = TimeSpan.FromMinutes(1)
                .QueueLimit = 0);
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        });

        return services;
    }
}
