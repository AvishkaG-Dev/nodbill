using Nodbill.TestHost;
using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;

namespace Nodbill.IntegrationTests.Api;

public class TokenTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly TestPerson Dana = ApiFixture.Person("dana");

    [Fact]
    public async Task No_token_is_refused() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.CreateClient().GetAsync("/api/v1/me")).StatusCode);

    [Fact]
    public async Task A_good_token_works() => Assert.Equal(HttpStatusCode.OK, await Status(api.SignIn.CreateToken(Dana)));

    [Fact]
    public async Task Tokens_from_elsewhere_are_refused()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await Status(api.SignIn.CreateToken(Dana, issuer: "https://other.example")));
        Assert.Equal(HttpStatusCode.Unauthorized, await Status(api.SignIn.CreateToken(Dana, audience: "another-api")));
        Assert.Equal(HttpStatusCode.Unauthorized, await Status(api.SignIn.CreateToken(Dana, expires: DateTime.UtcNow.AddMinutes(-5))));
        Assert.Equal(HttpStatusCode.Unauthorized, await Status(api.SignIn.CreateToken(Dana, key: new RsaSecurityKey(RSA.Create(2048)) { KeyId = "test" })));
    }

    [Fact]
    public async Task The_right_scope_and_tenant_are_required()
    {
        Assert.Equal(HttpStatusCode.Forbidden, await Status(api.SignIn.CreateToken(Dana, scope: null)));
        Assert.Equal(HttpStatusCode.Forbidden, await Status(api.SignIn.CreateToken(Dana, scope: "something_else")));
        Assert.Equal(HttpStatusCode.Forbidden, await Status(api.SignIn.CreateToken(Dana, tenantId: Guid.NewGuid())));
    }

    [Fact]
    public async Task Health_needs_no_sign_in_and_unknown_paths_show_nothing()
    {
        Assert.Equal(HttpStatusCode.OK, (await api.CreateClient().GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await api.CreateClient().GetAsync("/health/ready")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.WithToken(api.SignIn.CreateToken(Dana)).GetAsync("/api/v1/nothing")).StatusCode);
    }

    /// <summary>The product itself has no test sign-in, and does not start until Entra is set up.</summary>
    [Theory, InlineData("Production"), InlineData("Development"), InlineData("Testing")]
    public void The_product_does_not_start_without_entra(string environment)
    {
        using var product = new WebApplicationFactory<Nodbill.Api.ProductMarker>().WithWebHostBuilder(b => b.UseEnvironment(environment)
            .UseSetting("AzureAd:TenantId", "")); // Development has real values in appsettings.Development.json.
        var error = Assert.ThrowsAny<Exception>(() => product.CreateClient());
        Assert.Contains("Entra is not set up", error.ToString());
    }

    /// <summary>A live API must not publish its list of endpoints.</summary>
    [Theory, InlineData("Development", true), InlineData("Production", false)]
    public async Task The_product_needs_sign_in_and_shows_swagger_only_in_development(string environment, bool visible)
    {
        using var product = new WebApplicationFactory<Nodbill.Api.ProductMarker>().WithWebHostBuilder(b => b.UseEnvironment(environment)
            .UseSetting("ConnectionStrings:App", api.AppConnection).UseSetting("ConnectionStrings:Owner", api.OwnerConnection)
            .UseSetting("AzureAd:Instance", "https://example.ciamlogin.com/").UseSetting("AzureAd:TenantId", Guid.NewGuid().ToString())
            .UseSetting("AzureAd:ClientId", Guid.NewGuid().ToString()).UseSetting("Spa:ClientId", Guid.NewGuid().ToString()));
        foreach (var path in new[] { "/swagger/index.html", "/openapi/v1.json" })
            Assert.Equal(visible, (await product.CreateClient().GetAsync(path)).IsSuccessStatusCode);
        // The product has its own list of middleware steps, so check them here as well.
        Assert.Equal(HttpStatusCode.Unauthorized, (await product.CreateClient().GetAsync("/api/v1/me")).StatusCode);
    }

    private async Task<HttpStatusCode> Status(string token) => (await api.WithToken(token).GetAsync("/api/v1/me")).StatusCode;
}
