import { createFileRoute } from '@tanstack/react-router'
import { CustomersPage } from '@/features/customers/pages/CustomersPage'

export const Route = createFileRoute('/_authenticated/$organizationId/customers/')({
  component: function Customers() {
    return <CustomersPage {...Route.useParams()} />
  },
})
