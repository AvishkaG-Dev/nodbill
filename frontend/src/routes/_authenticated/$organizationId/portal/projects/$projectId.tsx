import { createFileRoute, notFound } from '@tanstack/react-router'
import { NotAvailable, PageError } from '@/components/common/not-available'
import { CustomerProjectPage } from '@/features/customer-portal/pages/CustomerProjectPage'
import { projectQuery } from '@/features/projects'
import { isCustomer } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/portal/projects/$projectId')({
  beforeLoad: ({ context }) => {
    if (!isCustomer(context.organization.role)) throw notFound()
  },
  notFoundComponent: NotAvailable,
  loader: ({ context, params }) => context.queryClient.fetchQuery(projectQuery(params.organizationId, params.projectId)),
  errorComponent: PageError,
  component: function Page() {
    return <CustomerProjectPage {...Route.useParams()} />
  },
})
