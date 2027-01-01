import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { format } from 'date-fns'
import { PageTitle } from '@/components/common/states'
import { Card } from '@/components/ui/card'
import { BillingCards } from '@/features/invoicing'
import { organizationQuery } from '@/features/organizations'
import { NewRequestButton, RequestTable, requestsQuery, statusOf, type WorkRequest } from '@/features/requests'
import { TasksDueSoon } from '@/features/tasks'
import { HoursByProject } from '@/features/time'
import { formatMoney } from '@/lib/utils'

/** The first page for people who manage work: what to do next about extra work. */
export function OverviewPage({ organizationId }: { organizationId: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: requests } = useSuspenseQuery(requestsQuery(organizationId))
  // The API sends the newest first. The oldest has waited the longest.
  const oldestFirst = [...requests].reverse()
  return (
    <>
      <PageTitle title="Overview" text={`${format(new Date(), 'EEEE d MMMM yyyy')}. The projects you can open.`} action={organization.projectCount > 0 && <NewRequestButton organization={organization} />} />
      <div className="grid items-start gap-6 lg:grid-cols-[3fr_2fr]">
        <BillingCards organizationId={organizationId} />
        <ByStatus requests={requests} />
      </div>
      <div className="mt-8 grid items-start gap-6 lg:grid-cols-2">
        <WaitingList title="Quotes awaiting a decision" empty="No quotes are waiting for a customer." organizationId={organizationId} requests={oldestFirst.filter((r) => r.status === 'awaitingDecision')} />
        <WaitingList title="Approved, waiting to start" empty="Work appears here as soon as a customer approves it." organizationId={organizationId} requests={oldestFirst.filter((r) => r.status === 'approved')} />
      </div>
      <TasksDueSoon organization={organization} />
      <HoursByProject organizationId={organizationId} />
      {requests.length > 0 && (
        <>
          <h2 className="h2 mt-10 mb-3">Recent requests</h2>
          <RequestTable organizationId={organizationId} requests={requests.slice(0, 5)} show="customer" />
        </>
      )}
    </>
  )
}

function WaitingList({ title, empty, organizationId, requests }: { title: string; empty: string; organizationId: string; requests: WorkRequest[] }) {
  return (
    <section aria-label={title}>
      <div className="mb-3 flex items-baseline justify-between gap-3">
        <h2 className="h2">{title}</h2>
        {requests.length > 1 && <span className="small text-muted">Oldest first</span>}
      </div>
      <Card>
        {requests.length === 0 ? <p className="text-muted">{empty}</p> : (
          <ul className="grid gap-4">
            {requests.slice(0, 5).map((request) => (
              <li key={request.id} className="flex items-baseline justify-between gap-4">
                <div className="min-w-0">
                  <Link to="/$organizationId/requests/$requestId" params={{ organizationId, requestId: request.id }} className="link font-semibold wrap-anywhere">{request.title}</Link>
                  <p className="small text-muted wrap-anywhere">{request.customerName}, {request.projectName}</p>
                </div>
                {request.amount !== null && <span className="whitespace-nowrap">{formatMoney(request.amount, request.currency ?? '')}</span>}
              </li>
            ))}
          </ul>
        )}
        {requests.length > 5 && <p className="small mt-4 text-muted">And {requests.length - 5} more on the Requests page.</p>}
      </Card>
    </section>
  )
}

function ByStatus({ requests }: { requests: WorkRequest[] }) {
  const counts = new Map<string, number>()
  for (const request of requests) {
    const [name] = statusOf(request)
    counts.set(name, (counts.get(name) ?? 0) + 1)
  }
  return (
    <Card>
      <h2 className="h2">Requests by status</h2>
      {requests.length === 0 && <p className="mt-2 text-muted">No requests yet.</p>}
      <ul className="mt-4 grid gap-3">
        {[...counts].sort(([, a], [, b]) => b - a).map(([name, count]) => (
          <li key={name}>
            <p className="flex justify-between gap-4"><span>{name}</span><strong>{count}</strong></p>
            <div aria-hidden="true" className="mt-1 h-2 rounded bg-quiet"><div className="h-full rounded bg-act" style={{ width: `${(count / requests.length) * 100}%` }} /></div>
          </li>
        ))}
      </ul>
    </Card>
  )
}
