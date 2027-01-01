import { useSuspenseQuery } from '@tanstack/react-query'
import { BillingCards } from '@/features/invoicing'
import { organizationQuery } from '@/features/organizations'
import { seesInvoices } from '@/types/role'
import { NewRequestButton } from '../components/NewRequestButton'
import { RequestTable } from '../components/RequestTable'
import { requestsQuery } from '../queries/request.queries'

/** The Extra work tab of a project. */
export function ProjectRequestsPage({ organizationId, projectId }: { organizationId: string; projectId: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: requests } = useSuspenseQuery(requestsQuery(organizationId, projectId))
  return (
    <>
      {seesInvoices(organization.role) && <div className="mb-8 empty:hidden"><BillingCards organizationId={organizationId} projectId={projectId} /></div>}
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
        <h2 className="h2">Extra work</h2>
        <NewRequestButton organization={organization} projectId={projectId} />
      </div>
      {requests.length === 0 ? <p className="text-muted">Nobody asked for extra work on this project yet.</p> : <RequestTable organizationId={organizationId} requests={requests} />}
    </>
  )
}
