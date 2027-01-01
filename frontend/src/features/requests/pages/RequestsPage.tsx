import { useSuspenseQuery } from '@tanstack/react-query'
import { EmptyState, PageTitle } from '@/components/common/states'
import { organizationQuery } from '@/features/organizations'
import { isCustomer } from '@/types/role'
import { NewRequestButton } from '../components/NewRequestButton'
import { RequestTable } from '../components/RequestTable'
import { requestsQuery } from '../queries/request.queries'

export function RequestsPage({ organizationId }: { organizationId: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: requests } = useSuspenseQuery(requestsQuery(organizationId))
  const fromCustomer = isCustomer(organization.role)
  return (
    <>
      <PageTitle title="Requests" text={fromCustomer ? `Extra work you asked ${organization.name} for` : 'Extra work your customers asked for'} action={organization.projectCount > 0 && <NewRequestButton organization={organization} />} />
      {requests.length === 0 ? (
        <EmptyState title="No requests yet" text={organization.projectCount > 0 ? 'A request is work that is not part of the agreed price.' : 'You need a project first.'} />
      ) : (
        <>
          <RequestTable organizationId={organizationId} requests={requests} show={fromCustomer ? 'project' : 'customer'} />
          {!fromCustomer && <p className="small mt-4 text-muted">You see requests only from projects you can open.</p>}
        </>
      )}
    </>
  )
}
