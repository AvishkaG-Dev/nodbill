import { createFileRoute, notFound } from '@tanstack/react-router'
import { NotAvailable, PageError } from '@/components/common/not-available'
import { OverviewPage } from '@/features/overview/pages/OverviewPage'
import { canManageProjects } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/overview/')({
  beforeLoad: ({ context }) => {
    if (!canManageProjects(context.organization.role)) throw notFound()
  },
  notFoundComponent: NotAvailable,
  errorComponent: PageError,
  component: function Overview() {
    return <OverviewPage {...Route.useParams()} />
  },
})
