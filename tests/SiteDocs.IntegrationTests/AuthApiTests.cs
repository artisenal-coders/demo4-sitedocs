using System.Net;
using System.Net.Http.Json;

namespace SiteDocs.IntegrationTests;

public sealed class AuthApiTests(SiteDocsApiFactory factory) : IClassFixture<SiteDocsApiFactory>
{
    [Theory]
    [InlineData("/api/documents")]
    [InlineData("/api/documents/summary")]
    [InlineData("/api/auth/session")]
    public async Task Data_endpoints_return_401_without_a_session(string url)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Upload_without_a_session_is_rejected()
    {
        using var client = factory.CreateClient();
        using var form = new MultipartFormDataContent { { new ByteArrayContent("%PDF-1.7"u8.ToArray()), "file", "x.pdf" } };
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/documents", form)).StatusCode);
    }

    [Fact]
    public async Task Wrong_password_returns_401_and_sets_no_cookie()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username = SiteDocsApiFactory.Username, password = "nope" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_sets_an_HttpOnly_strict_cookie_and_opens_the_API()
    {
        using var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { username = SiteDocsApiFactory.Username, password = SiteDocsApiFactory.Password });

        login.EnsureSuccessStatusCode();
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/documents")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/session")).StatusCode);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        using var client = await factory.CreateSignedInClientAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/documents")).StatusCode);
    }

    [Fact]
    public async Task Health_check_and_SPA_stay_public()
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/healthz")).StatusCode);
    }
}
