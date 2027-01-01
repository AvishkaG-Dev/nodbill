using Microsoft.Extensions.DependencyInjection;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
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

namespace Nodbill.Application;

public static class DependencyInjection
{
    public static void AddApplication(this IServiceCollection services)
    {
        services.AddScoped<UserContext>();
        services.AddScoped<IUserContext>(provider => provider.GetRequiredService<UserContext>());
        services.AddScoped<UserDirectory>();
        services.AddScoped<OrganizationAuthorizer>();
        services.AddScoped<ProjectAuthorizer>();
        services.AddScoped<AuditLog>();
        services.AddScoped<Notifier>();
        services.AddScoped<OpenTasks>();
        services.AddSingleton<OutboxProcessor>();

        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<IPeopleService, PeopleService>();
        services.AddScoped<IInvitationService, InvitationService>();
        services.AddScoped<IInvitationAcceptanceService, InvitationAcceptanceService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IProjectPeopleService, ProjectPeopleService>();
        services.AddScoped<IRequestService, RequestService>();
        services.AddScoped<IQuoteService, QuoteService>();
        services.AddScoped<IQuoteDecisionService, QuoteDecisionService>();
        services.AddScoped<IWorkService, WorkService>();
        services.AddScoped<IInvoicingService, InvoicingService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<ITimeService, TimeService>();
    }
}
