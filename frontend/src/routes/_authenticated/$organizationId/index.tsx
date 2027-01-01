import { createFileRoute, redirect } from '@tanstack/react-router'
import { canManageProjects, isCustomer, type Role } from '@/types/role'

/** The page with the next thing to do for this person. Without projects, the projects page explains the first step. */
const homeOf = (role: Role, projectCount: number) =>
  isCustomer(role) ? '/$organizationId/portal' : canManageProjects(role) && projectCount > 0 ? '/$organizationId/overview' : role === 'finance' ? '/$organizationId/invoicing' : role === 'teamMember' && projectCount > 0 ? '/$organizationId/my-work' : '/$organizationId/projects'

export const Route = createFileRoute('/_authenticated/$organizationId/')({
  beforeLoad: ({ context, params }) => {
    throw redirect({ to: homeOf(context.organization.role, context.organization.projectCount), params })
  },
})
