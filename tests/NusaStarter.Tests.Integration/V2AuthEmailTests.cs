using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace NusaStarter.Tests.Integration;

public class V2AuthEmailTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public V2AuthEmailTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ForgotPassword_ForUnknownEmail_ShouldReturnGeneric200()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/forgot-password", new { email = "tidak-ada@demo.id" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ResendConfirmation_ForUnknownEmail_ShouldReturnGeneric200()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/resend-confirmation", new { email = "tidak-ada@demo.id" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ResetPassword_WithInvalidToken_ShouldReturn400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email = "admin@demo.id",
            token = "token-tidak-valid",
            newPassword = "PasswordBaru123"
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
