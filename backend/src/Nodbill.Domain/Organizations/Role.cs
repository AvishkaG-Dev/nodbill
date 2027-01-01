namespace Nodbill.Domain.Organizations;

/// <summary>Fixed access levels. Stored as text, so the order has no meaning.</summary>
public enum Role { Owner, Admin, Manager, TeamMember, Finance, CustomerApprover, CustomerMember }

public static class RoleRules
{
    public static bool SeesAllProjects(this Role role) => role is Role.Owner or Role.Admin;
    public static bool IsCustomer(this Role role) => role is Role.CustomerApprover or Role.CustomerMember;
    public static bool CanManageProjectPeople(this Role role) => role is Role.Owner or Role.Admin or Role.Manager;
}
