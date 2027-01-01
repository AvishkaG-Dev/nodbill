using Nodbill.Application.Features.Customers;
using Nodbill.Application.Features.Invitations;
using Nodbill.Application.Features.Invoicing;
using Nodbill.Application.Features.Organizations;
using Nodbill.Application.Features.People;
using Nodbill.Application.Features.Projects;
using Nodbill.Application.Features.Quotes;
using Nodbill.Application.Features.Requests;
using Nodbill.Application.Features.Tasks;
using Nodbill.Application.Features.Time;
using Nodbill.Application.Features.Users;
using Nodbill.Contracts.Common;
using Nodbill.Contracts.Customers;
using Nodbill.Contracts.Invoicing;
using Nodbill.Contracts.Organizations;
using Nodbill.Contracts.Projects;
using Nodbill.Contracts.Quotes;
using Nodbill.Contracts.Requests;
using Nodbill.Contracts.Tasks;
using Nodbill.Contracts.Time;
using Nodbill.Contracts.Users;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Quotes;
using Nodbill.Domain.Requests;

namespace Nodbill.Api.Controllers;

/// <summary>Turns requests into service input, and results into responses. It only copies values: no rules here.</summary>
public static class Mapping
{
    // Role names must match on both sides. A unit test checks that they do.
    public static UserRole ToContract(this Role role) => Enum.Parse<UserRole>(role.ToString());
    public static Role ToDomain(this UserRole role) => Enum.Parse<Role>(role.ToString());

    // Requests
    internal static SendInvitationCommand ToCommand(this SendInvitationRequest r) =>
        new(r.Email ?? "", r.Role.ToDomain(), r.CustomerId, [.. r.ProjectIds ?? []]);
    internal static SaveCustomerCommand ToCommand(this SaveCustomerRequest r) => new(r.Name, r.ContactName, r.ContactEmail);
    internal static SaveProjectCommand ToCommand(this SaveProjectRequest r) => new(r.CustomerId, r.Name, r.StartDate, r.DueDate, r.AgreedScope,
        r.Currency, r.HourlyRate, r.AgreedPrice, r.PlannedHours, r.ShareHours);
    internal static GrantAccessCommand ToCommand(this GrantAccessRequest r, Guid projectId) => new(projectId, [.. r.MembershipIds ?? []]);

    internal static SubmitRequestCommand ToCommand(this SubmitRequestRequest r) =>
        new(r.ProjectId, r.Title, r.Details, r.Source is { } source ? Enum.Parse<RequestSource>(source.ToString()) : null);

    internal static SaveDraftCommand ToCommand(this SaveQuoteDraftRequest r, Guid requestId) => new(requestId, r.Hours, r.AddedWorkingDays, r.Included, r.NotIncluded);
    internal static SendQuoteCommand ToCommand(this SendQuoteRequest r, Guid requestId) => new(requestId, r.Revision, r.HourlyRate, r.Currency);

    internal static DecideCommand ToCommand(this DecideQuoteRequest r, Guid requestId) => new(requestId, r.QuoteId, r.Approve, r.Comment);

    internal static RecordInvoiceCommand ToCommand(this RecordInvoiceRequest r, Guid requestId) => new(requestId, r.Number, r.Date);

    internal static SaveTaskCommand ToCommand(this SaveTaskRequest r) => new(r.Title, r.AssigneeId, r.DueDate, r.PlannedHours, r.Shared);
    internal static AddTimeCommand ToCommand(this AddTimeRequest r) => new(r.TaskId, r.RequestId, r.Hours, r.Date, r.Note);

    // The signed-in person
    internal static MeResponse ToContract(this MeResult me) =>
        new(me.Id, me.Name, me.Email, [.. me.Organizations.Select(o => new MyOrganization(o.Id, o.Name, o.Role.ToContract()))]);
    internal static List<MyInvitationResponse> ToContract(this List<MyInvitation> invitations) =>
        [.. invitations.Select(i => new MyInvitationResponse(i.Id, i.OrganizationName, i.InvitedBy, i.Role.ToContract(), i.CustomerName, i.ExpiresAt))];

    // Organizations and their people
    internal static OrganizationResponse ToContract(this OrganizationResult o) =>
        new(o.Id, o.Name, o.Role.ToContract(), o.CustomerName, o.ProjectCount);
    internal static List<PersonResponse> ToContract(this List<PersonResult> people) =>
        [.. people.Select(p => new PersonResponse(p.MembershipId, p.Name, p.Email, p.Role.ToContract(), p.CustomerName, p.Projects.ToContract(), p.CanChange))];
    internal static List<CustomerResponse> ToContract(this List<CustomerResult> customers) =>
        [.. customers.Select(c => new CustomerResponse(c.Id, c.Name, c.ContactName, c.ContactEmail, c.Projects.ToContract()))];
    internal static CustomerDetailsResponse ToContract(this CustomerDetailsResult c) => new(c.Id, c.Name, c.ContactName, c.ContactEmail, c.Projects.ToContract(),
        [.. c.People.Select(p => new CustomerPersonResponse(p.MembershipId, p.Name, p.Email, p.Role.ToContract(), p.Projects.ToContract()))]);

    // Invitations
    internal static InvitationResponse ToContract(this InvitationResult i) => new(i.Id, i.Email, i.Role.ToContract(), i.CustomerName, i.ExpiresAt);
    internal static List<InvitationResponse> ToContract(this List<InvitationResult> invitations) => [.. invitations.Select(i => i.ToContract())];
    internal static InvitationPreviewResponse ToContract(this InvitationPreview p) =>
        new(p.OrganizationName, p.InvitedBy, p.Email, p.Role.ToContract(), p.CustomerName, p.ExpiresAt);

    // Requests for extra work
    public static RequestState ToContract(this RequestStatus status) => Enum.Parse<RequestState>(status.ToString());
    public static RequestOrigin ToContract(this RequestSource source) => Enum.Parse<RequestOrigin>(source.ToString());
    private static BillingState? Billing(this RequestResult r) => r.Invoice is not null ? BillingState.Invoiced : r.CanBeInvoiced ? BillingState.Ready : null;
    internal static List<RequestResponse> ToContract(this List<RequestResult> requests) => [.. requests.Select(r =>
        new RequestResponse(r.Id, r.Title, r.Status.ToContract(), r.ProjectId, r.ProjectName, r.CustomerName, r.CreatedBy, r.CreatedAt,
            r.Amount, r.Currency, r.Number, r.DoneAt, r.DoneBy, r.Billing(), r.Invoice?.Number, r.Invoice?.Date))];
    internal static RequestDetailsResponse ToContract(this RequestDetailsResult d) => new(d.Request.Id, d.Request.Title, d.Request.Status.ToContract(),
        d.Request.ProjectId, d.Request.ProjectName, d.Request.CustomerName, d.Request.CreatedBy, d.Request.CreatedAt,
        d.Request.Amount, d.Request.Currency, d.Request.Number, d.Request.DoneAt, d.Request.DoneBy, d.Request.Billing(), d.Request.Invoice?.Number, d.Request.Invoice?.Date, d.Details, d.Source?.ToContract(),
        [.. d.Files.Select(f => new RequestFileResponse(f.Id, f.Name, f.Size, f.CustomerCanSee, f.AddedBy, f.AddedAt))], d.CanAddFiles);

    // Quotes
    internal static QuoteDraftResponse ToContract(this QuoteDraftResult d) => new(d.Hours, d.AddedWorkingDays, d.Included, d.NotIncluded, d.Revision,
        d.HourlyRate, d.Currency, d.Total, d.NextVersion, d.Approvers);
    internal static List<QuoteResponse> ToContract(this List<QuoteResult> quotes) => [.. quotes.Select(q => new QuoteResponse(q.Id, q.Version, q.Title, q.Included, q.NotIncluded,
        q.Hours, q.HourlyRate, q.Currency, q.Total, q.AddedWorkingDays, q.SentBy, q.SentAt, q.Decision?.ToContract()))];
    public static DecisionKind ToContract(this DecisionOutcome outcome) => Enum.Parse<DecisionKind>(outcome.ToString());
    internal static DecisionResponse ToContract(this DecisionResult d) => new(d.Outcome.ToContract(), d.Number, d.Comment, d.DecidedBy, d.DecidedAt, d.DueDateBefore, d.DueDateAfter);

    // Invoicing
    internal static List<BillingTotalsResponse> ToContract(this List<BillingTotals> totals) =>
        [.. totals.Select(t => new BillingTotalsResponse(t.Currency, t.Approved, t.Done, t.Invoiced, t.ReadyToInvoice, t.ReadyCount))];

    // Tasks and hours
    public static TaskStep ToContract(this TaskState status) => Enum.Parse<TaskStep>(status.ToString());
    public static TaskState ToDomain(this TaskStep status) => Enum.Parse<TaskState>(status.ToString());
    public static HoursLevel ToContract(this TimeLevel level) => Enum.Parse<HoursLevel>(level.ToString());
    internal static List<TaskResponse> ToContract(this List<TaskResult> tasks) => [.. tasks.Select(t => new TaskResponse(t.Id, t.ProjectId, t.ProjectName, t.Title,
        t.Status.ToContract(), t.DueDate, t.CustomerCanSee, t.AssigneeId, t.Assignee, t.PlannedHours, t.UsedHours, t.IsMine))];
    internal static ProjectTimeResponse ToContract(this ProjectTimeResult t) => new(t.Budget?.Planned, t.UsedHours, t.Budget?.Left, t.Budget?.Over, t.Budget?.Level.ToContract(),
        t.DueDate, t.WorkingDaysLeft, [.. t.ExtraWork.Select(e => new ExtraWorkTimeResponse(e.RequestId, e.Number, e.Title, e.PlannedHours, e.UsedHours))]);
    internal static List<ProjectHoursResponse> ToContract(this List<ProjectBudgetResult> projects) => [.. projects.Select(p => new ProjectHoursResponse(p.ProjectId, p.ProjectName, p.CustomerName,
        p.Budget.Planned, p.Budget.Used, p.Budget.Left, p.Budget.Over, p.Budget.Level.ToContract()))];
    internal static List<TimeEntryResponse> ToContract(this List<TimeEntryResult> entries) => [.. entries.Select(e => new TimeEntryResponse(e.Id, e.ProjectId, e.ProjectName, e.TaskId, e.RequestId,
        e.Work, e.Person, e.Hours, e.Date, e.Note, e.CanRemove))];

    // Projects
    internal static ProjectResponse ToContract(this ProjectResult p) => new(p.Id, p.Name, p.CustomerName, p.DueDate);
    internal static ProjectDetailsResponse ToContract(this ProjectDetailsResult p) => new(p.Id, p.Name, p.CustomerId, p.CustomerName, p.StartDate, p.DueDate,
        p.AgreedScope, p.Currency, p.HourlyRate, p.AgreedPrice, p.PlannedHours, p.ShareHours, p.CanChange, p.ApprovedExtras);
    internal static List<ProjectResponse> ToContract(this List<ProjectResult> projects) => [.. projects.Select(p => p.ToContract())];
    internal static List<ProjectRefResponse> ToContract(this List<ProjectRef> projects) =>
        [.. projects.Select(p => new ProjectRefResponse(p.Id, p.Name))];
    internal static ProjectPeopleResponse ToContract(this ProjectPeopleResult r) =>
        new([.. r.People.Select(p => new ProjectPersonResponse(p.MembershipId, p.Name, p.Role.ToContract(), p.SeesAllProjects, p.CanRemove))], r.CanAdd);
    internal static List<CandidateResponse> ToContract(this List<CandidateResult> people) =>
        [.. people.Select(c => new CandidateResponse(c.MembershipId, c.Name, c.Role.ToContract()))];
}
