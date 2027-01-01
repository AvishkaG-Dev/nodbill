using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Quotes;
using Nodbill.Domain.Requests;

namespace Nodbill.Application.Features.Quotes;

public class QuoteService(IUserContext user, ProjectAuthorizer access, INodbillDb db, Notifier notifier, AuditLog audit, TimeProvider clock) : IQuoteService
{
    public async Task<Result<List<QuoteResult>>> ListAsync(Guid requestId, CancellationToken ct)
    {
        if (!await access.VisibleRequests().AnyAsync(r => r.Id == requestId, ct)) return Error.NotAvailable;
        var seesPrice = user.Role.SeesQuotePrices();
        return await db.Quotes.Where(q => q.RequestId == requestId)
            .OrderByDescending(q => q.Version)
            .Select(q => new QuoteResult(q.Id, q.Version, q.Title, q.Included, q.NotIncluded, q.Hours, seesPrice ? q.HourlyRate : null, q.Currency, seesPrice ? q.Total : null,
                q.AddedWorkingDays, q.SentBy.DisplayName, q.SentAt,
                q.Decision == null ? null : new DecisionResult(q.Decision.Outcome, q.Decision.Number, q.Decision.Comment, q.Decision.DecidedBy.DisplayName, q.Decision.DecidedAt,
                    q.Decision.DueDateBefore, q.Decision.DueDateAfter)))
            .ToListAsync(ct);
    }

    public async Task<Result<QuoteDraftResult>> GetDraftAsync(Guid requestId, CancellationToken ct)
    {
        if (await CheckAsync(requestId, ct) is { } error) return error;
        var project = await access.VisibleRequests().Where(r => r.Id == requestId).Select(r => r.Project).AsNoTracking().SingleAsync(ct);
        var draft = await db.QuoteDrafts.AsNoTracking().SingleOrDefaultAsync(d => d.RequestId == requestId, ct);
        var last = await db.Quotes.AsNoTracking().Where(q => q.RequestId == requestId).OrderByDescending(q => q.Version).FirstOrDefaultAsync(ct);
        var approvers = await db.ProjectAccess
            .Where(a => a.ProjectId == project.Id && a.Membership.Role == Role.CustomerApprover && a.Membership.RemovedAt == null)
            .Select(a => a.Membership.User.DisplayName).Order().ToListAsync(ct);

        var hours = draft?.Hours ?? last?.Hours;
        return new QuoteDraftResult(hours, draft?.AddedWorkingDays ?? last?.AddedWorkingDays ?? 0, draft?.Included ?? last?.Included ?? "", draft?.NotIncluded ?? last?.NotIncluded ?? "",
            draft?.Revision, project.HourlyRate, project.Currency, hours is { } h ? Quote.TotalOf(h, project.HourlyRate) : null, (last?.Version ?? 0) + 1, approvers);
    }

    public async Task<Result<Done>> SaveDraftAsync(SaveDraftCommand command, CancellationToken ct)
    {
        if (await CheckAsync(command.RequestId, ct) is { } error) return error;
        var (included, notIncluded) = (command.Included?.Trim() ?? "", command.NotIncluded?.Trim() ?? "");
        if (command.Hours is <= 0 or > 10_000 || !Money.IsAmount(command.Hours)) return Error.Invalid("Enter hours between 0.01 and 10,000, with up to two decimals.");
        if (command.AddedWorkingDays is < 0 or > 365) return Error.Invalid("Enter added working days between 0 and 365.");
        if (included.Length is 0 or > 4000) return Error.Invalid("Write what is included, in up to 4,000 characters.");
        if (notIncluded.Length > 4000) return Error.Invalid("Keep what is not included under 4,000 characters.");

        return await db.InTransactionAsync<Done>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            var request = await db.ChangeRequests.SingleAsync(r => r.Id == command.RequestId, ct);
            if (!CanQuote(request)) return AlreadyApproved;
            var draft = await db.QuoteDrafts.SingleOrDefaultAsync(d => d.RequestId == command.RequestId, ct);
            if (draft is null)
            {
                draft = new QuoteDraft { RequestId = command.RequestId, OrganizationId = user.CurrentOrganizationId, Included = included };
                db.QuoteDrafts.Add(draft);
            }
            (draft.Hours, draft.AddedWorkingDays, draft.Included, draft.NotIncluded, draft.Revision) = (command.Hours, command.AddedWorkingDays, included, notIncluded, Guid.NewGuid());
            // While a sent quote waits for a decision, writing a better one does not take it back.
            if (request.Status is RequestStatus.Submitted or RequestStatus.Declined) request.Status = RequestStatus.Estimating;
            return new Done();
        }, ct);
    }

    public async Task<Result<Guid>> SendAsync(SendQuoteCommand command, CancellationToken ct)
    {
        if (await CheckAsync(command.RequestId, ct) is { } error) return error;

        return await db.InTransactionAsync<Guid>(async () =>
        {
            // Everything below is read after the lock, so two people cannot send the same version.
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            var draft = await db.QuoteDrafts.SingleOrDefaultAsync(d => d.RequestId == command.RequestId, ct);
            var request = await db.ChangeRequests.Include(r => r.Project).SingleAsync(r => r.Id == command.RequestId, ct);
            if (!CanQuote(request)) return AlreadyApproved;
            var project = request.Project;
            if (draft is null || draft.Revision != command.Revision || project.HourlyRate != command.HourlyRate || project.Currency != command.Currency)
                return Error.Conflict("This quote was already sent, or something changed since you checked it. Nothing was sent now. Check it again.");
            if (project.HourlyRate == 0) return Error.Invalid("This project has no hourly rate. Set it in the project details first.");

            var total = Quote.TotalOf(draft.Hours, project.HourlyRate);
            if (total is 0 or > Money.Max) return Error.Invalid("The total is too small or too large. Check the hours and the hourly rate.");
            var quote = new Quote
            {
                Id = Guid.CreateVersion7(), OrganizationId = request.OrganizationId, RequestId = request.Id,
                Version = await db.Quotes.CountAsync(q => q.RequestId == request.Id, ct) + 1,
                Title = request.Title, Included = draft.Included, NotIncluded = draft.NotIncluded,
                Hours = draft.Hours, HourlyRate = project.HourlyRate, Currency = project.Currency, Total = total, AddedWorkingDays = draft.AddedWorkingDays,
                SentByUserId = user.UserId, SentAt = clock.GetUtcNow(),
            };
            db.Quotes.Add(quote);
            db.QuoteDrafts.Remove(draft);
            request.Status = RequestStatus.AwaitingDecision;
            audit.Record("quote.sent", quote.Id, project.Id, string.Create(CultureInfo.InvariantCulture,
                $"version {quote.Version}; {quote.Hours:0.00} hours at {quote.Currency} {quote.HourlyRate:0.00}; total {quote.Total:0.00}; added working days: {quote.AddedWorkingDays}"));
            notifier.Queue(await notifier.OnProjectAsync(project.Id, Role.CustomerApprover, ct), request.Id, $"{user.Membership.Organization.Name} sent you a price: {quote.Title}",
                $"{Money.Text(total, quote.Currency)} for {quote.Title}, in the project {project.Name}. Open it in Nodbill to read what is included, and to approve or decline. Work starts only after you approve.");
            return quote.Id;
        }, ct);
    }

    private static readonly Error AlreadyApproved = Error.Conflict("The customer already approved this request. Ask for a new request for more work.");
    private static bool CanQuote(ChangeRequest request) => request.Status is RequestStatus.Submitted or RequestStatus.Estimating or RequestStatus.AwaitingDecision or RequestStatus.Declined;

    /// <summary>Only people who manage projects, and only for requests they can open.</summary>
    private async Task<Error?> CheckAsync(Guid requestId, CancellationToken ct)
    {
        if (!await access.VisibleRequests().AnyAsync(r => r.Id == requestId, ct)) return Error.NotAvailable;
        return user.Role.CanManageProjects() ? null : Error.NotAllowed;
    }
}
