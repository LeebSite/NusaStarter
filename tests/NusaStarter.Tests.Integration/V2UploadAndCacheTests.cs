using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;

namespace NusaStarter.Tests.Integration;

public class V2UploadAndCacheTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public V2UploadAndCacheTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> LoginAdminAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "admin@demo.id",
            password = "Admin123!"
        });
        response.EnsureSuccessStatusCode();
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        return json.GetProperty("accessToken").GetString()!;
    }

    [Fact]
    public async Task Upload_WithoutToken_ShouldReturn401()
    {
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("halo")), "file", "catatan.txt");

        var response = await _client.PostAsync("/api/files/upload", form);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Upload_AsAdmin_ShouldSucceed_AndRejectBadExtension()
    {
        var token = await LoginAdminAsync();

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("halo"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(fileContent, "file", "catatan.txt");
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/files/upload") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var badForm = new MultipartFormDataContent();
        var badContent = new ByteArrayContent(Encoding.UTF8.GetBytes("halo"));
        badContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        badForm.Add(badContent, "file", "program.exe");
        var badRequest = new HttpRequestMessage(HttpMethod.Post, "/api/files/upload") { Content = badForm };
        badRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var badResponse = await _client.SendAsync(badRequest);
        badResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateProduct_ShouldInvalidateCachedList()
    {
        var token = await LoginAdminAsync();
        var uniqueName = $"Produk Cache {Guid.NewGuid():N}";

        var before = new HttpRequestMessage(
            HttpMethod.Get, $"/api/products?search={Uri.EscapeDataString(uniqueName)}");
        before.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        (await _client.SendAsync(before)).EnsureSuccessStatusCode();

        var create = new HttpRequestMessage(HttpMethod.Post, "/api/products")
        {
            Content = JsonContent.Create(new
            {
                name = uniqueName,
                description = "Produk untuk test cache",
                price = 10000,
                stock = 1,
                isAvailable = true
            })
        };
        create.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        (await _client.SendAsync(create)).StatusCode.Should().Be(HttpStatusCode.Created);

        var after = new HttpRequestMessage(
            HttpMethod.Get, $"/api/products?search={Uri.EscapeDataString(uniqueName)}");
        after.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var afterResponse = await _client.SendAsync(after);
        afterResponse.EnsureSuccessStatusCode();
        var body = await afterResponse.Content.ReadAsStringAsync();
        body.Should().Contain(uniqueName);
    }
}
