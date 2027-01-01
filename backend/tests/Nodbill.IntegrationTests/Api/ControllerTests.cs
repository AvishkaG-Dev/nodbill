using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Nodbill.TestHost;

namespace Nodbill.IntegrationTests.Api;

public class ControllerTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private List<ControllerActionDescriptor> Actions => [.. api.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.Cast<ControllerActionDescriptor>()];

    /// <summary>Calls every organization address as an outsider. New addresses are included by themselves.</summary>
    [Fact]
    public async Task Every_organization_address_refuses_outsiders()
    {
        var routes = Actions.Where(a => a.AttributeRouteInfo!.Template!.Contains("{orgId:guid}")).ToList();
        Assert.NotEmpty(routes);
        foreach (var route in routes)
        {
            var path = Regex.Replace(route.AttributeRouteInfo!.Template!.Replace("{orgId:guid}", Seed.Northpine.ToString()), "{[^}]+}", Guid.NewGuid().ToString());
            var method = route.EndpointMetadata.OfType<HttpMethodMetadata>().Single().HttpMethods.Single();
            var response = await api.As("nina").SendAsync(new HttpRequestMessage(new HttpMethod(method), "/" + path));
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{method} {path} answered {response.StatusCode}");
        }
    }

    /// <summary>The access check finds the organization by this name, so every address under orgs/ must use it.</summary>
    [Fact]
    public void Organization_addresses_use_the_same_name() => Assert.DoesNotContain(
        Actions.Select(a => a.AttributeRouteInfo!.Template!), t => t.Contains("orgs/{") && !t.Contains("orgs/{orgId:guid}"));

    [Fact]
    public void Controllers_depend_on_service_interfaces_only()
    {
        var services = Actions.Select(a => a.ControllerTypeInfo).Distinct().SelectMany(c => c.GetConstructors().Single().GetParameters())
            .Select(p => p.ParameterType).Where(t => t.Assembly != typeof(Nodbill.Contracts.Users.SignInConfigResponse).Assembly).ToList();
        Assert.NotEmpty(services);
        Assert.Empty(services.Where(t => !t.IsInterface || !t.Name.EndsWith("Service", StringComparison.Ordinal)).Select(t => t.Name));
    }

    [Fact]
    public void Only_these_actions_are_public() => Assert.Equal(["Invitations.Preview", "SignInConfig.Get"],
        Actions.Where(a => a.EndpointMetadata.OfType<Microsoft.AspNetCore.Authorization.IAllowAnonymous>().Any()).Select(a => $"{a.ControllerName}.{a.ActionName}").Order());

    [Fact]
    public async Task Membership_is_checked_before_the_body_is_read()
    {
        var outsider = api.As("nina");
        var response = await outsider.PostAsJsonAsync(ApiFixture.Org(Seed.Northpine, "/invitations"), new { role = "not-a-role" });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.As("dana").PostAsJsonAsync(ApiFixture.Org(Seed.Northpine, "/invitations"), new { role = "not-a-role" })).StatusCode);
    }
}
