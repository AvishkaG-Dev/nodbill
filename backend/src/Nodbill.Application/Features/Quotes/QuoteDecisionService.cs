using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Documents;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Quotes;
using Nodbill.Domain.Requests;

namespace Nodbill.Application.Features.Quotes;

public class QuoteDecisionService(
    IUserContext user, ProjectAuthorizer access, INodbillDb db, IReceiptRenderer receipts, Notifier notifier, AuditLog audit, TimeProvider clock) : IQuoteDecisionService
{
    public async Task<Result<DecisionResult>> DecideAsync(DecideCommand command, CancellationToken ct)
    {
        if (!await access.VisibleRequests().AnyAsync(r => r.Id == command.RequestId, ct)) return Error.NotAvailable;
        if (!user.Role.CanDecide()) return Error.NotAllowed;
        var comment = command.Comment?.Trim() ?? "";
        if (comment.Length > QuoteDecision.MaxComment) return Error.Invalid("Keep the comment under 2,000 characters.");

        return await db.InTransactionAsync<DecisionResult>(async () =>
        {
            // Sending quotes, deciding and removing people all wait for this lock. What is read below cannot change until the end.
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            var membershipId = user.Membership.Id;
            if (!await db.Memberships.AnyAsync(m => m.Id == membershipId && m.RemovedAt == null && m.Role == Role.CustomerApprover, ct)) return Error.NotAllowed;
            var request = await access.VisibleRequests().Include(r => r.Project).SingleOrDefaultAsync(r => r.Id == command.RequestId, ct);
            if (request is null) return Error.NotAvailable;
            var quote = await db.Quotes.AsNoTracking().Include(q => q.Decision!).ThenInclude(d => d.DecidedBy)
                .Where(q => q.RequestId == request.Id).OrderByDescending(q => q.Version).FirstOrDefaultAsync(ct);
            if (quote is null) return Error.NotAvailable;

            var outcome = command.Approve ? DecisionOutcome.Approved : DecisionOutcome.Declined;
            if (quote.Id != command.QuoteId) return Error.Conflict("There is a newer version of this quote. Nothing was decided. Read the new version first.");
            if (quote.Decision is { } earlier)
                return earlier.Outcome == outcome ? ToResult(earlier, earlier.DecidedBy.DisplayName)
                    : Error.Conflict($"{earlier.DecidedBy.DisplayName} already {(earlier.Outcome == DecisionOutcome.Approved ? "approved" : "declined")} this quote. That decision stays.");

            var project = request.Project;
            var (before, after) = (project.DueDate, project.DueDate);
            int? number = null;
            if (command.Approve)
            {
                number = (await db.QuoteDecisions.Where(d => d.ProjectId == project.Id).MaxAsync(d => d.Number, ct) ?? 0) + 1;
                if (before is { } due) project.DueDate = after = WorkingDays.Add(due, quote.AddedWorkingDays);
            }
            request.Status = command.Approve ? RequestStatus.Approved : RequestStatus.Declined;
            var decision = new QuoteDecision
            {
                Id = Guid.CreateVersion7(), OrganizationId = request.OrganizationId, ProjectId = project.Id, RequestId = request.Id, QuoteId = quote.Id,
                Outcome = outcome, Number = number, Comment = comment, DecidedByUserId = user.UserId, DecidedAt = clock.GetUtcNow(), DueDateBefore = before, DueDateAfter = after,
            };
            db.QuoteDecisions.Add(decision);
            var price = Money.Text(quote.Total, quote.Currency);
            audit.Record(command.Approve ? "quote.approved" : "quote.declined", decision.Id, project.Id, command.Approve
                ? $"{QuoteDecision.NumberText(number!.Value)}; version {quote.Version}; {price}; due {DateText(before)} to {DateText(after)}" : $"version {quote.Version}; {price}");
            Tell(request, quote, decision, price);
            return ToResult(decision, user.DisplayName);
        }, ct);
    }

    private void Tell(ChangeRequest request, Quote quote, QuoteDecision decision, string price)
    {
        var words = decision.Comment == "" ? "" : $"\n\nTheir comment: {decision.Comment}";
        if (decision.Number is { } number)
        {
            var name = QuoteDecision.NumberText(number);
            var due = decision.DueDateAfter is { } date ? $" The new due date of {request.Project.Name} is {date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}."
                : $" {request.Project.Name} has no due date yet.";
            notifier.Queue([quote.SentByUserId], request.Id, $"{user.DisplayName} approved {name}: {quote.Title}", $"{user.DisplayName} approved {price}. The work can start.{due}{words}");
            notifier.Queue([user.UserId], request.Id, $"Your approval of {name}: {quote.Title}", $"You approved {price}.{due} Your receipt is on the page of this request.");
        }
        else notifier.Queue([quote.SentByUserId], request.Id, $"{user.DisplayName} declined: {quote.Title}", $"{user.DisplayName} declined the quote of {price}. You can send a new version.{words}");
    }

    public async Task<Result<ReceiptFile>> GetReceiptAsync(Guid requestId, CancellationToken ct)
    {
        var request = await access.VisibleRequests().AsNoTracking().Include(r => r.Project.Customer).SingleOrDefaultAsync(r => r.Id == requestId, ct);
        if (request is null) return Error.NotAvailable;
        if (!user.Role.SeesQuotePrices()) return Error.NotAllowed;
        var decision = await db.QuoteDecisions.AsNoTracking().Include(d => d.Quote).Include(d => d.DecidedBy)
            .SingleOrDefaultAsync(d => d.RequestId == requestId && d.Outcome == DecisionOutcome.Approved, ct);
        if (decision is null) return Error.NotAvailable;
        var pdf = receipts.Render(new Receipt(user.Membership.Organization.Name, request.Project.Customer.Name, request.Project.Name, decision.Quote, decision, decision.DecidedBy.DisplayName));
        return new ReceiptFile(pdf, $"{QuoteDecision.NumberText(decision.Number!.Value)} receipt.pdf");
    }

    private static string DateText(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "none";

    private static DecisionResult ToResult(QuoteDecision d, string decidedBy) => new(d.Outcome, d.Number, d.Comment, decidedBy, d.DecidedAt, d.DueDateBefore, d.DueDateAfter);
}
