using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Invoicing;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Quotes;
using Nodbill.Domain.Requests;

namespace Nodbill.Application.Features.Invoicing;

public class InvoicingService(IUserContext user, ProjectAuthorizer access, INodbillDb db, AuditLog audit, TimeProvider clock) : IInvoicingService
{
    public async Task<Result<List<BillingTotals>>> GetTotalsAsync(Guid? projectId, CancellationToken ct)
    {
        if (!user.Role.SeesPrices()) return Error.NotAllowed;
        var work = from request in access.VisibleRequests()
                   join decision in db.QuoteDecisions on request.Id equals decision.RequestId
                   where decision.Outcome == DecisionOutcome.Approved && (projectId == null || request.ProjectId == projectId)
                   select new
                   {
                       decision.Quote.Currency, decision.Quote.Total, IsDone = request.Status == RequestStatus.Done,
                       IsInvoiced = db.InvoiceRecords.Any(i => i.RequestId == request.Id && i.RemovedAt == null),
                   };
        return await work.GroupBy(w => w.Currency).OrderBy(g => g.Key)
            .Select(g => new BillingTotals(g.Key, g.Sum(w => w.Total), g.Sum(w => w.IsDone ? w.Total : 0), g.Sum(w => w.IsInvoiced ? w.Total : 0),
                g.Sum(w => w.IsDone && !w.IsInvoiced ? w.Total : 0), g.Count(w => w.IsDone && !w.IsInvoiced)))
            .ToListAsync(ct);
    }

    public async Task<Result<Done>> RecordAsync(RecordInvoiceCommand command, CancellationToken ct)
    {
        if (await CheckAsync(command.RequestId, ct) is { } error) return error;
        var number = command.Number?.Trim() ?? "";
        if (number.Length is 0 or > InvoiceRecord.MaxNumber) return Error.Invalid("Enter the invoice number, in up to 50 characters.");
        // A year off is a typing mistake, such as 2072.
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        if (command.Date < today.AddYears(-5) || command.Date > today.AddYears(1)) return Error.Invalid("Check the year of the invoice date.");

        return await db.InTransactionAsync<Done>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            var request = await access.VisibleRequests().AsNoTracking().SingleOrDefaultAsync(r => r.Id == command.RequestId, ct);
            if (request is null) return Error.NotAvailable;
            if (await CurrentAsync(request.Id, ct) is { } current)
                return current.Number == number && current.Date == command.Date ? new Done() : Error.Conflict($"This work is already invoiced with {current.Number}.");
            if (request.Status is not RequestStatus.Done) return Error.Conflict("Only finished work can be invoiced.");
            var record = new InvoiceRecord
            {
                Id = Guid.CreateVersion7(), OrganizationId = request.OrganizationId, RequestId = request.Id, Number = number, Date = command.Date,
                RecordedByUserId = user.UserId, RecordedAt = clock.GetUtcNow(),
            };
            db.InvoiceRecords.Add(record);
            audit.Record("invoice.recorded", record.Id, request.ProjectId, Detail(record));
            return new Done();
        }, ct);
    }

    public async Task<Result<Done>> RemoveAsync(Guid requestId, CancellationToken ct)
    {
        if (await CheckAsync(requestId, ct) is { } error) return error;
        return await db.InTransactionAsync<Done>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            if (await CurrentAsync(requestId, ct) is not { } record) return Error.Conflict("There is no invoice record to remove.");
            (record.RemovedAt, record.RemovedByUserId) = (clock.GetUtcNow(), user.UserId);
            var projectId = await db.ChangeRequests.Where(r => r.Id == requestId).Select(r => r.ProjectId).SingleAsync(ct);
            audit.Record("invoice.removed", record.Id, projectId, Detail(record));
            return new Done();
        }, ct);
    }

    private Task<InvoiceRecord?> CurrentAsync(Guid requestId, CancellationToken ct) => db.InvoiceRecords.SingleOrDefaultAsync(i => i.RequestId == requestId && i.RemovedAt == null, ct);

    private static string Detail(InvoiceRecord record) => string.Create(CultureInfo.InvariantCulture, $"{record.Number}; {record.Date:yyyy-MM-dd}");

    private async Task<Error?> CheckAsync(Guid requestId, CancellationToken ct)
    {
        if (!await access.VisibleRequests().AnyAsync(r => r.Id == requestId, ct)) return Error.NotAvailable;
        return user.Role.CanRecordInvoices() ? null : Error.NotAllowed;
    }
}
