export const roles = ['owner', 'admin', 'manager', 'teamMember', 'finance', 'customerApprover', 'customerMember'] as const
export type Role = (typeof roles)[number]

export const roleNames: Record<Role, string> = {
  owner: 'Owner',
  admin: 'Admin',
  manager: 'Manager',
  teamMember: 'Team member',
  finance: 'Finance',
  customerApprover: 'Customer approver',
  customerMember: 'Customer',
}

// These only decide what to show. The API checks every request again.
export const isCustomer = (role: Role) => role === 'customerApprover' || role === 'customerMember'
export const canManageProjects = (role: Role) => role === 'owner' || role === 'admin' || role === 'manager'
/** Customers ask for work themselves. Managers write down what a customer asked for. */
export const canRequestWork = (role: Role) => canManageProjects(role) || isCustomer(role)
/** Only the customer decides about their money, never the team. */
export const canDecide = (role: Role) => role === 'customerApprover'
export const canDoWork = (role: Role) => canManageProjects(role) || role === 'teamMember'
/** Managers see what is invoiced. People who handle the money record it. */
export const seesInvoices = (role: Role) => canManageProjects(role) || role === 'finance'
export const canRecordInvoices = (role: Role) => role === 'owner' || role === 'admin' || role === 'finance'
/** Hours by person are private. Everyone else sees only their own. */
export const seesAllHours = canManageProjects
export const seesAllProjects = (role: Role) => role === 'owner' || role === 'admin'
