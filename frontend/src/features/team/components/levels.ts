import type { Role } from '@/types/role'

export const levelHelp: Record<Role, string> = {
  owner: 'Owners see every project and control the organization.',
  admin: 'Admins see every project and manage people.',
  manager: 'Managers price work, send quotes and add people to their own projects.',
  teamMember: 'Team members work on tasks and add their own hours. They cannot see prices or invoices.',
  finance: 'Finance sees approved prices and records invoices on their projects.',
  customerApprover: 'Asks for work and decides on quotes. Free.',
  customerMember: 'Asks for work and sees shared items, but cannot decide on quotes. Free.',
}

export const levelsFor = (me: Role): Role[] => [...(me === 'owner' ? (['owner'] as const) : []), 'admin', 'manager', 'teamMember', 'finance']
