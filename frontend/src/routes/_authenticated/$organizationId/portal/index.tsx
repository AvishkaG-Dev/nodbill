import { createFileRoute, redirect } from '@tanstack/react-router'
import { PageError } from '@/components/common/not-available'
import { CustomerHomePage } from '@/features/customer-portal/pages/CustomerHomePage'
import { isCustomer } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/portal/')({
  errorComponent: PageError,
  beforeLoad: ({ context, params }) => {
    if (!isCustomer(context.organization.role)) throw redirect({ to: '/$organizationId/projects', params })
  },
  component: function Portal() {
    return <CustomerHomePage organizationId={Route.useParams().organizationId} />
  },
})
