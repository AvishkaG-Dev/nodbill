using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Quotes;
using Nodbill.Domain.Requests;

namespace Nodbill.Application.Features.Requests;

public class WorkService(IUserContext user, ProjectAuthorizer access, INodbillDb db, Notifier notifier, AuditLog audit, TimeProvider clock) : IWorkService
{
    public Task<Result<Done>> StartAsync(Guid requestId, CancellationToken ct) => ChangeAsync(requestId, user.Role.CanDoWork(), request =>
    {
        if (request.Status is RequestStatus.InProgress or RequestStatus.Done) return Task.FromResult<Result<Done>>(new Done());
        if (request.Status is not RequestStatus.Approved) return Task.FromResult<Result<Done>>(Error.Conflict("Work can start only after the customer approves."));
        request.Status = RequestStatus.InProgress;
        audit.Record("work.started", request.Id, request.ProjectId);
        return Task.FromResult<Result<Done>>(new Done());
    }, ct);

    public Task<Result<Done>> CompleteAsync(Guid requestId, CancellationToken ct) => ChangeAsync(requestId, user.Role.CanDoWork(), async request =>
    {
        if (request.Status is RequestStatus.Done) return new Done();
        if (request.Status is not RequestStatus.InProgress) return Error.Conflict("Start the work first.");
        (request.Status, request.DoneAt, request.DoneByUserId) = (RequestStatus.Done, clock.GetUtcNow(), user.UserId);
        audit.Record("work.completed", request.Id, request.ProjectId);

        var decision = await db.QuoteDecisions.AsNoTracking().Include(d => d.Quote).SingleAsync(d => d.RequestId == request.Id && d.Outcome == DecisionOutcome.Approved, ct);
        var name = QuoteDecision.NumberText(decision.Number!.Value);
        var people = await notifier.OnProjectOrOwnersAsync(request.ProjectId, Role.Finance, ct);
        notifier.Queue(people.Where(id => id != user.UserId), request.Id, $"Ready to invoice: {name}, {request.Title}",
            $"{user.DisplayName} finished {name} of {request.Project.Name}. {Money.Text(decision.Quote.Total, decision.Quote.Currency)} is ready to invoice.");
        return new Done();
    }, ct);

    public Task<Result<Done>> ReopenAsync(Guid requestId, CancellationToken ct) => ChangeAsync(requestId, user.Role.CanManageProjects(), async request =>
    {
        if (request.Status is RequestStatus.InProgress) return new Done();
        if (request.Status is not RequestStatus.Done) return Error.Conflict("This work is not done.");
        if (await db.InvoiceRecords.AnyAsync(i => i.RequestId == request.Id && i.RemovedAt == null, ct))
            return Error.Conflict("This work is already invoiced. Remove the invoice record first.");
        (request.Status, request.DoneAt, request.DoneByUserId) = (RequestStatus.InProgress, null, null);
        audit.Record("work.reopened", request.Id, request.ProjectId);
        return new Done();
    }, ct);

    private async Task<Result<Done>> ChangeAsync(Guid requestId, bool allowed, Func<ChangeRequest, Task<Result<Done>>> change, CancellationToken ct)
    {
        if (!await access.VisibleRequests().AnyAsync(r => r.Id == requestId, ct)) return Error.NotAvailable;
        if (!allowed) return Error.NotAllowed;
        return await db.InTransactionAsync<Done>(async () =>
        {
            // Recording an invoice waits for the same lock, so work cannot be reopened and invoiced at once.
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            var request = await access.VisibleRequests().Include(r => r.Project).SingleOrDefaultAsync(r => r.Id == requestId, ct);
            return request is null ? Error.NotAvailable : await change(request);
        }, ct);
    }
}
