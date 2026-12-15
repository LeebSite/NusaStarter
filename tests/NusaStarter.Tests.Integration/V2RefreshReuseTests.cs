using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace NusaStarter.Tests.Integration;

public class V2RefreshReuseTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public V2RefreshReuseTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ReusingRevokedRefreshToken_ShouldRevokeAllSessions()
    {
        var login = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "admin@demo.id",
            password = "Admin123!"
        });
        login.EnsureSuccessStatusCode();
        var loginJson = JsonDocument.Parse(await login.Content.ReadAsStringAsync()).RootElement;
        var oldRefreshToken = loginJson.GetProperty("refreshToken").GetString()!;

        var refresh = await _client.PostAsJsonAsync(
            "/api/auth/refresh", new { refreshToken = oldRefreshToken });
        refresh.EnsureSuccessStatusCode();
        var refreshJson = JsonDocument.Parse(await refresh.Content.ReadAsStringAsync()).RootElement;
        var newRefreshToken = refreshJson.GetProperty("refreshToken").GetString()!;

        // Token lama yang sudah dicabut dipakai lagi.
        var reuse = await _client.PostAsJsonAsync(
            "/api/auth/refresh", new { refreshToken = oldRefreshToken });
        reuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Akibatnya token baru yang tadinya aktif ikut dicabut.
        var afterReuse = await _client.PostAsJsonAsync(
            "/api/auth/refresh", new { refreshToken = newRefreshToken });
        afterReuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
