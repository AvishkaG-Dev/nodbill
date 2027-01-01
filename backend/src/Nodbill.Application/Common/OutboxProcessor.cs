using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nodbill.Application.Abstractions.Messaging;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Domain.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Common;

/// <summary>Sends waiting emails. Each one is handled as its recipient, with the same access rules as when they open the page.</summary>
public class OutboxProcessor(IServiceScopeFactory scopes, INotificationSender sender, TimeProvider clock, ILogger<OutboxProcessor> logger)
{
    /// <summary>Returns how many messages it handled.</summary>
    public async Task<int> RunAsync(CancellationToken ct)
    {
        if (!sender.IsReady) return 0;
        List<OutboxMessage> messages;
        await using (var scope = scopes.CreateAsyncScope())
            messages = await scope.ServiceProvider.GetRequiredService<INodbillDb>().ClaimOutboxAsync(10, clock.GetUtcNow(), ct);
        foreach (var message in messages) await DeliverAsync(message, ct);
        return messages.Count;
    }

    private async Task DeliverAsync(OutboxMessage claimed, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<INodbillDb>();
        var recipient = await db.Users.AsNoTracking().SingleAsync(u => u.Id == claimed.UserId, ct);
        var user = services.GetRequiredService<UserContext>();
        user.SignIn(recipient, null);
        var isMember = await services.GetRequiredService<OrganizationAuthorizer>().OpenAsync(claimed.OrganizationId, ct);
        // These emails contain prices, and a level can change while an email waits.
        var mayRead = isMember && user.Role.SeesQuotePrices() && await services.GetRequiredService<ProjectAuthorizer>().VisibleRequests().AnyAsync(r => r.Id == claimed.RequestId, ct);

        var message = await db.OutboxMessages.SingleAsync(m => m.Id == claimed.Id, ct);
        var now = clock.GetUtcNow();
        if (!mayRead || recipient.Email is null || now - message.CreatedAt > OutboxMessage.TooOld)
            message.GivenUpAt = now;
        else if (await sender.SendAsync(new NotificationEmail(recipient.Email, message.Subject, message.Body, $"/{message.OrganizationId}/requests/{message.RequestId}", message.OrganizationId), ct))
            message.SentAt = now;
        else if (message.Attempts > OutboxMessage.Waits.Count)
        {
            message.GivenUpAt = now;
            logger.LogError("Email {MessageId} was not sent after {Attempts} tries. Organization {OrganizationId}", message.Id, message.Attempts, message.OrganizationId);
        }
        else message.NextTryAt = now + OutboxMessage.Waits[message.Attempts - 1];
        // Even when the server is stopping: otherwise a sent email would be sent again.
        await db.SaveChangesAsync(CancellationToken.None);
    }
}
