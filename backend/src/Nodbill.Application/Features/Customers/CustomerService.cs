using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Application.Features.Projects;
using Nodbill.Domain.Customers;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Customers;

public class CustomerService(IUserContext user, ProjectAuthorizer access, INodbillDb db, AuditLog audit) : ICustomerService
{
    public async Task<Result<List<CustomerResult>>> ListAsync(CancellationToken ct)
    {
        if (!user.Role.CanManageProjects()) return Error.NotAllowed;
        var projects = access.VisibleProjects().Where(p => p.ArchivedAt == null);
        return await db.Customers
            .OrderBy(c => c.Name)
            .Select(c => new CustomerResult(c.Id, c.Name, c.ContactName, c.ContactEmail,
                projects.Where(p => p.CustomerId == c.Id).OrderBy(p => p.Name).Select(p => new ProjectRef(p.Id, p.Name)).ToList()))
            .ToListAsync(ct);
    }

    public async Task<Result<CustomerDetailsResult>> GetAsync(Guid customerId, CancellationToken ct)
    {
        if (!user.Role.CanManageProjects()) return Error.NotAllowed;
        var customer = await db.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.Id == customerId, ct);
        if (customer is null) return Error.NotAvailable;

        var projects = access.VisibleProjects().Where(p => p.CustomerId == customerId && p.ArchivedAt == null);
        var people = await db.Memberships
            .Where(m => m.CustomerId == customerId && m.RemovedAt == null)
            .OrderBy(m => m.User.DisplayName)
            .Select(m => new CustomerPersonResult(m.Id, m.User.DisplayName, m.User.Email, m.Role,
                // Only through projects the caller can open, so a hidden project's name stays hidden.
                projects.Where(p => db.ProjectAccess.Any(a => a.ProjectId == p.Id && a.MembershipId == m.Id))
                    .OrderBy(p => p.Name).Select(p => new ProjectRef(p.Id, p.Name)).ToList()))
            .ToListAsync(ct);
        var list = await projects
            .OrderBy(p => p.DueDate).ThenBy(p => p.Name)
            .Select(p => new ProjectResult(p.Id, p.Name, p.Customer.Name, p.DueDate))
            .ToListAsync(ct);
        return new CustomerDetailsResult(customer.Id, customer.Name, customer.ContactName, customer.ContactEmail, list, people);
    }

    public async Task<Result<Guid>> AddAsync(SaveCustomerCommand command, CancellationToken ct)
    {
        if (!user.Role.CanManageProjects()) return Error.NotAllowed;
        var checkedValues = Check(command);
        if (checkedValues.Error is { } error) return error;
        var values = checkedValues.Value!;

        return await db.InTransactionAsync<Guid>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            if (await NameIsUsedAsync(values.Name!, null, ct)) return NameUsed;
            var customer = new Customer
            {
                Id = Guid.CreateVersion7(), OrganizationId = user.CurrentOrganizationId,
                Name = values.Name!, ContactName = values.ContactName, ContactEmail = values.ContactEmail,
            };
            db.Customers.Add(customer);
            audit.Record("customer.added", customer.Id);
            return customer.Id;
        }, ct);
    }

    public async Task<Result<Done>> ChangeAsync(Guid customerId, SaveCustomerCommand command, CancellationToken ct)
    {
        if (!user.Role.CanManageProjects()) return Error.NotAllowed;
        var checkedValues = Check(command);
        if (checkedValues.Error is { } error) return error;
        var values = checkedValues.Value!;

        return await db.InTransactionAsync<Done>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            var customer = await db.Customers.SingleOrDefaultAsync(c => c.Id == customerId, ct);
            if (customer is null) return Error.NotAvailable;
            if (await NameIsUsedAsync(values.Name!, customerId, ct)) return NameUsed;
            (customer.Name, customer.ContactName, customer.ContactEmail) = (values.Name!, values.ContactName, values.ContactEmail);
            audit.Record("customer.changed", customer.Id);
            return new Done();
        }, ct);
    }

    private static readonly Error NameUsed = Error.Conflict("You already have a customer with this name.");

    private Task<bool> NameIsUsedAsync(string name, Guid? except, CancellationToken ct)
    {
        var lower = name.ToLowerInvariant();
        return db.Customers.AnyAsync(c => c.Id != except && c.Name.ToLower() == lower, ct);
    }

    private static Result<SaveCustomerCommand> Check(SaveCustomerCommand command)
    {
        var name = command.Name?.Trim() ?? "";
        if (name.Length is 0 or > 200) return Error.Invalid("Enter a business name of up to 200 characters.");
        var contact = command.ContactName?.Trim() is { Length: > 0 } c ? c : null;
        if (contact?.Length > 200) return Error.Invalid("Enter a contact name of up to 200 characters.");
        var email = EmailAddress.Normalize(command.ContactEmail ?? "") is { Length: > 0 } e ? e : null;
        if (email is not null && !EmailAddress.IsValid(email)) return Error.Invalid("Enter an email address, such as name@example.com.");
        return new SaveCustomerCommand(name, contact, email);
    }
}
