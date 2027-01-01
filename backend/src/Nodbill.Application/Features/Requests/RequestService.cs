using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Abstractions.Storage;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Requests;

namespace Nodbill.Application.Features.Requests;

public class RequestService(IUserContext user, ProjectAuthorizer access, INodbillDb db, IFileStore files, Notifier notifier, AuditLog audit, TimeProvider clock) : IRequestService
{
    private Expression<Func<ChangeRequest, RequestResult>> ToResult()
    {
        var (seesPrice, seesInvoices) = (user.Role.SeesQuotePrices(), user.Role.SeesPrices());
        return r => new RequestResult(r.Id, r.Title, r.Status, r.ProjectId, r.Project.Name, r.Project.Customer.Name, r.CreatedBy.DisplayName, r.CreatedAt,
            seesPrice ? db.Quotes.Where(q => q.RequestId == r.Id).OrderByDescending(q => q.Version).Select(q => (decimal?)q.Total).FirstOrDefault() : null,
            seesPrice ? db.Quotes.Where(q => q.RequestId == r.Id).OrderByDescending(q => q.Version).Select(q => q.Currency).FirstOrDefault() : null,
            db.QuoteDecisions.Where(d => d.RequestId == r.Id).Max(d => d.Number), r.DoneAt, r.DoneBy!.DisplayName,
            seesInvoices && r.Status == RequestStatus.Done,
            seesInvoices ? db.InvoiceRecords.Where(i => i.RequestId == r.Id && i.RemovedAt == null).Select(i => new InvoiceResult(i.Number, i.Date)).FirstOrDefault() : null);
    }

    public Task<List<RequestResult>> ListAsync(Guid? projectId, CancellationToken ct) => access.VisibleRequests()
        .Where(r => projectId == null || r.ProjectId == projectId)
        .OrderByDescending(r => r.CreatedAt)
        .Select(ToResult())
        .ToListAsync(ct);

    public async Task<Result<RequestDetailsResult>> GetAsync(Guid requestId, CancellationToken ct)
    {
        var request = await access.VisibleRequests().Where(r => r.Id == requestId).Select(ToResult()).SingleOrDefaultAsync(ct);
        if (request is null) return Error.NotAvailable;
        var more = await access.VisibleRequests().Where(r => r.Id == requestId).Select(r => new { r.Details, r.Source }).SingleAsync(ct);
        var list = await VisibleFiles(requestId)
            .OrderBy(f => f.AddedAt)
            .Select(f => new RequestFileResult(f.Id, f.Name, f.Size, f.CustomerCanSee, f.AddedBy.DisplayName, f.AddedAt))
            .ToListAsync(ct);
        return new RequestDetailsResult(request, more.Details, more.Source, list, user.Role.CanRequestWork());
    }

    public async Task<Result<Guid>> SubmitAsync(SubmitRequestCommand command, CancellationToken ct)
    {
        if (!await access.VisibleProjects().AnyAsync(p => p.Id == command.ProjectId && p.ArchivedAt == null, ct)) return Error.NotAvailable;
        if (!user.Role.CanRequestWork()) return Error.NotAllowed;
        var title = command.Title?.Trim() ?? "";
        if (title.Length is 0 or > 200) return Error.Invalid("Enter a title of up to 200 characters.");
        var details = command.Details?.Trim() ?? "";
        if (details.Length > 8000) return Error.Invalid("Keep the details under 8,000 characters.");

        return await db.InTransactionAsync<Guid>(async () =>
        {
            var request = new ChangeRequest
            {
                Id = Guid.CreateVersion7(), OrganizationId = user.CurrentOrganizationId, ProjectId = command.ProjectId, Title = title, Details = details,
                // A customer wrote it here, so there is no other source.
                Source = user.Role.IsCustomer() ? null : command.Source,
                CreatedByUserId = user.UserId, CreatedAt = clock.GetUtcNow(),
            };
            db.ChangeRequests.Add(request);
            audit.Record("request.submitted", request.Id, request.ProjectId);
            if (user.Role.IsCustomer())
                notifier.Queue(await notifier.OnProjectOrOwnersAsync(request.ProjectId, Role.Manager, ct), request.Id, $"{user.Membership.Customer?.Name} asked for extra work: {title}",
                    $"{user.DisplayName} asked for: {title}\n\n{(details == "" ? "No more details." : details)}");
            return request.Id;
        }, ct);
    }

    public async Task<Result<Guid>> AddFileAsync(AddFileCommand command, CancellationToken ct)
    {
        var projectId = await access.VisibleRequests().Where(r => r.Id == command.RequestId).Select(r => (Guid?)r.ProjectId).SingleOrDefaultAsync(ct);
        if (projectId is null) return Error.NotAvailable;
        if (!user.Role.CanRequestWork()) return Error.NotAllowed;
        var name = FileRules.CleanName(command.Name);
        if (FileRules.ContentType(name) is not { } contentType) return Error.Invalid("This type of file is not allowed. Use PDF, an image, text, CSV, Word, Excel or PowerPoint.");
        if (command.Size is 0) return Error.Invalid("This file is empty.");
        if (command.Size > FileRules.MaxBytes) return Error.Invalid("This file is larger than 10 MB.");
        if (!files.IsReady) return new Error(ErrorKind.FilesNotReady, "Files are not set up on this server yet.");

        var file = new RequestFile
        {
            Id = Guid.CreateVersion7(), OrganizationId = user.CurrentOrganizationId, RequestId = command.RequestId,
            Name = name, ContentType = contentType, Size = command.Size, CustomerCanSee = user.Role.IsCustomer(),
            AddedByUserId = user.UserId, AddedAt = clock.GetUtcNow(),
        };
        var saved = false;
        try
        {
            await files.SaveAsync(file.StorageKey, command.Content, ct);
            var result = await db.InTransactionAsync<Guid>(async () =>
            {
                // One at a time, so that two uploads cannot both be the tenth file.
                await db.LockOrganizationAsync(file.OrganizationId, ct);
                // The team may have added files that a customer does not see, so the message has no number of files in it.
                if (await db.RequestFiles.CountAsync(f => f.RequestId == file.RequestId && f.CustomerCanSee == file.CustomerCanSee, ct) >= FileRules.MaxPerRequest)
                    return Error.Conflict("This request has the most files it can have. Send a new request for more.");
                db.RequestFiles.Add(file);
                audit.Record("request.file_added", file.Id, projectId, file.CustomerCanSee ? "customer can see" : "team only");
                return file.Id;
            }, ct);
            saved = result.Error is null;
            return result;
        }
        finally
        {
            // Nothing points to it, so nobody could ever open or remove it.
            if (!saved) await files.DeleteAsync(file.StorageKey);
        }
    }

    public async Task<Result<FileContent>> OpenFileAsync(Guid requestId, Guid fileId, CancellationToken ct)
    {
        // Checked again on every download, so access ends at once when a person is removed.
        if (!await access.VisibleRequests().AnyAsync(r => r.Id == requestId, ct)) return Error.NotAvailable;
        var file = await VisibleFiles(requestId).AsNoTracking().SingleOrDefaultAsync(f => f.Id == fileId, ct);
        if (file is null || await files.OpenAsync(file.StorageKey, ct) is not { } content) return Error.NotAvailable;
        return new FileContent(content, file.Name, file.ContentType);
    }

    private IQueryable<RequestFile> VisibleFiles(Guid requestId)
    {
        var isCustomer = user.Role.IsCustomer();
        return db.RequestFiles.Where(f => f.RequestId == requestId && (!isCustomer || f.CustomerCanSee));
    }
}
