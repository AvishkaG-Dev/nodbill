import { createFileRoute } from '@tanstack/react-router'
import { RequestsPage } from '@/features/requests/pages/RequestsPage'

export const Route = createFileRoute('/_authenticated/$organizationId/requests/')({
  component: function Requests() {
    return <RequestsPage {...Route.useParams()} />
  },
})
