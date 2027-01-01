import { createFileRoute } from '@tanstack/react-router'
import { PageError } from '@/components/common/not-available'
import { RequestPage } from '@/features/requests/pages/RequestPage'
import { requestQuery } from '@/features/requests/queries/request.queries'

export const Route = createFileRoute('/_authenticated/$organizationId/requests/$requestId')({
  loader: ({ context, params }) => context.queryClient.fetchQuery(requestQuery(params.organizationId, params.requestId)),
  errorComponent: PageError,
  component: function Request() {
    return <RequestPage {...Route.useParams()} />
  },
})
