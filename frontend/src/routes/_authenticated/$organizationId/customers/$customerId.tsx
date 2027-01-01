import { createFileRoute } from '@tanstack/react-router'
import { PageError } from '@/components/common/not-available'
import { CustomerPage } from '@/features/customers/pages/CustomerPage'
import { customerQuery } from '@/features/customers/queries/customer.queries'

export const Route = createFileRoute('/_authenticated/$organizationId/customers/$customerId')({
  loader: ({ context, params }) => context.queryClient.fetchQuery(customerQuery(params.organizationId, params.customerId)),
  errorComponent: PageError,
  component: function Customer() {
    return <CustomerPage {...Route.useParams()} />
  },
})
