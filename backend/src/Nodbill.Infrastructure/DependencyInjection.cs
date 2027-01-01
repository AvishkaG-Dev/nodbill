using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nodbill.Application.Abstractions.Documents;
using Nodbill.Application.Abstractions.Messaging;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Abstractions.Storage;
using Nodbill.Infrastructure.Documents;
using Nodbill.Infrastructure.Messaging;
using Nodbill.Infrastructure.Persistence;
using Nodbill.Infrastructure.Storage;

namespace Nodbill.Infrastructure;

public static class DependencyInjection
{
    /// <param name="developmentFolder">Development only: keeps emails and files on this computer.</param>
    public static void AddInfrastructure(this IServiceCollection services, string? developmentFolder)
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
            if (EmailSettings.Read(config) is { } email) return ActivatorUtilities.CreateInstance<SmtpEmailSender>(provider, email);
            return developmentFolder is not null ? new FolderEmailSender(Path.Combine(developmentFolder, "mail"), config) : new EmailNotSetUp();
        });
        // The same object: every class that sends invitations also sends notifications.
        services.AddSingleton(provider => (INotificationSender)provider.GetRequiredService<IInvitationSender>());
        services.AddSingleton<IReceiptRenderer, PdfReceiptRenderer>();
        services.AddSingleton<IFileStore>(developmentFolder is not null ? new FolderFileStore(Path.Combine(developmentFolder, "files")) : new FilesNotSetUp());
    }

    /// <summary>For commands such as "migrate". The running API never uses this connection.</summary>
    public static NodbillDbContext OwnerDb(IConfiguration config) =>
        new(new DbContextOptionsBuilder<NodbillDbContext>().UseNpgsql(Connection(config, "Owner")).Options);

    // A value that starts with "<" is a placeholder from appsettings.json.
    private static string Connection(IConfiguration config, string name) =>
        config.GetConnectionString(name) is { Length: > 0 } value && !value.StartsWith('<') ? value
            : throw new InvalidOperationException($"ConnectionStrings:{name} is missing. See README.md.");
}
