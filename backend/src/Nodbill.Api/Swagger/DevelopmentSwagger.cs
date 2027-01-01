using Microsoft.OpenApi;
using Nodbill.Contracts.Users;

namespace Nodbill.Api.Swagger;

/// <summary>The API page at /swagger. Development only, so a live API does not publish its endpoints.</summary>
internal static class DevelopmentSwagger
{
    private const string Scheme = "Microsoft";

    public static void AddDevelopmentSwagger(this WebApplicationBuilder builder)
    {
        if (!builder.Environment.IsDevelopment()) return;
        builder.Services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, context, _) =>
            {
                var signIn = context.ApplicationServices.GetRequiredService<SignInConfigResponse>();
                document.Info = new OpenApiInfo { Title = "Nodbill API", Version = "v1" };
                document.Tags = new HashSet<OpenApiTag>(new[] { "Sign-in", "Organization", "Projects", "Invitations", "Health" }.Select(name => new OpenApiTag { Name = name }));
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[Scheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.OAuth2,
                    Flows = new OpenApiOAuthFlows
                    {
                        AuthorizationCode = new OpenApiOAuthFlow
                        {
                            AuthorizationUrl = new Uri($"{signIn.Authority}/oauth2/v2.0/authorize"),
                            TokenUrl = new Uri($"{signIn.Authority}/oauth2/v2.0/token"),
                            Scopes = new Dictionary<string, string> { [signIn.Scope!] = "Use Nodbill as the signed-in person" },
                        },
                    },
                };
                document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(Scheme, document)] = [signIn.Scope!] }];
                return Task.CompletedTask;
            });
            options.AddOperationTransformer((operation, context, _) =>
            {
                operation.Tags = new HashSet<OpenApiTagReference> { new(Group(context.Description.RelativePath ?? ""), context.Document) };
                return Task.CompletedTask;
            });
        });
    }

    /// <summary>Call before UseNodbill, which refuses anyone who is not signed in.</summary>
    public static void UseDevelopmentSwagger(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;
        var signIn = app.Services.GetRequiredService<SignInConfigResponse>();
        app.MapOpenApi().AllowAnonymous();
        app.UseSwaggerUI(options =>
        {
            options.DocumentTitle = "Nodbill API";
            options.SwaggerEndpoint("/openapi/v1.json", "Nodbill API v1");
            options.OAuthClientId(signIn.ClientId);
            options.OAuthScopes(signIn.Scope);
            options.OAuthUsePkce();
        });
    }

    private static string Group(string path) =>
        path.StartsWith("health") ? "Health"
        : path.Contains("/invitations") ? "Invitations"
        : path.Contains("/projects") ? "Projects"
        : path.Contains("/orgs") ? "Organization"
        : "Sign-in";
}
