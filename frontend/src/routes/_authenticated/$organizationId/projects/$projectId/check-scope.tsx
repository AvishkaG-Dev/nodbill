import { createFileRoute, notFound } from '@tanstack/react-router'
import { NotAvailable, PageError } from '@/components/common/not-available'
import { CheckScopePage } from '@/features/tasks/pages/CheckScopePage'
import { canManageProjects } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/projects/$projectId/check-scope')({
  beforeLoad: ({ context }) => {
    if (!canManageProjects(context.organization.role)) throw notFound()
  },
  notFoundComponent: NotAvailable,
  errorComponent: PageError,
  component: function Page() {
    return <CheckScopePage {...Route.useParams()} />
  },
})
