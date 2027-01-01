namespace Nodbill.Domain.Organizations;

/// <summary>Fixed access levels. Stored as text, so the order has no meaning.</summary>
public enum Role { Owner, Admin, Manager, TeamMember, Finance, CustomerApprover, CustomerMember }

public static class RoleRules
{
    public static bool SeesAllProjects(this Role role) => role is Role.Owner or Role.Admin;
    public static bool IsCustomer(this Role role) => role is Role.CustomerApprover or Role.CustomerMember;
    public static bool CanManageProjects(this Role role) => role is Role.Owner or Role.Admin or Role.Manager;
    /// <summary>Rates and prices inside the organization. Customers see only the price agreed with them.</summary>
    public static bool SeesPrices(this Role role) => role is Role.Owner or Role.Admin or Role.Manager or Role.Finance;
    /// <summary>Customers ask for work themselves. Managers write down what a customer asked for.</summary>
    public static bool CanRequestWork(this Role role) => role.CanManageProjects() || role.IsCustomer();
    /// <summary>A quote is written for the customer. Team members see the work in it, not the price.</summary>
    public static bool SeesQuotePrices(this Role role) => role.SeesPrices() || role.IsCustomer();
    /// <summary>Only the customer decides. Nobody in the organization can do it for them.</summary>
    public static bool CanDecide(this Role role) => role is Role.CustomerApprover;
    /// <summary>People who do the work or plan it.</summary>
    public static bool CanDoWork(this Role role) => role.CanManageProjects() || role is Role.TeamMember;
    /// <summary>Managers see what is invoiced. People who handle the money record it.</summary>
    public static bool CanRecordInvoices(this Role role) => role is Role.Owner or Role.Admin or Role.Finance;
    /// <summary>Hours by person are private. Everyone else sees only their own.</summary>
    public static bool SeesAllHours(this Role role) => role.CanManageProjects();
    public static bool CanManageProjectPeople(this Role role) => role is Role.Owner or Role.Admin or Role.Manager;
}
