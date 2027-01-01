using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nodbill.Application.Abstractions.Messaging;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Infrastructure.Messaging;
using Nodbill.Infrastructure.Persistence;

namespace Nodbill.Infrastructure;

public static class DependencyInjection
{
    public static void AddInfrastructure(this IServiceCollection services, string? developmentMailFolder)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ScopeInterceptor>();
        services.AddDbContext<NodbillDbContext>((provider, options) => options
            .UseNpgsql(Connection(provider.GetRequiredService<IConfiguration>(), "App"))
            .AddInterceptors(provider.GetRequiredService<ScopeInterceptor>()));
        services.AddScoped<INodbillDb>(provider => provider.GetRequiredService<NodbillDbContext>());
        services.AddSingleton<IInvitationSender>(provider =>
        {
            var config = provider.GetRequiredService<IConfiguration>();
            if (EmailSettings.Read(config) is { } email) return ActivatorUtilities.CreateInstance<SmtpInvitationSender>(provider, email);
            return developmentMailFolder is not null ? new FolderInvitationSender(developmentMailFolder, config) : new EmailNotSetUp();
        });
    }

    /// <summary>For commands such as "migrate". The running API never uses this connection.</summary>
    public static NodbillDbContext OwnerDb(IConfiguration config) =>
        new(new DbContextOptionsBuilder<NodbillDbContext>().UseNpgsql(Connection(config, "Owner")).Options);

    // A value that starts with "<" is a placeholder from appsettings.json.
    private static string Connection(IConfiguration config, string name) =>
        config.GetConnectionString(name) is { Length: > 0 } value && !value.StartsWith('<') ? value
            : throw new InvalidOperationException($"ConnectionStrings:{name} is missing. See README.md.");
}
