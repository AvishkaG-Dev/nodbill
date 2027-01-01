import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Card } from '@/components/ui/card'
import { InvoiceCard } from '@/features/invoicing'
import { organizationQuery } from '@/features/organizations'
import { RequestQuotes } from '@/features/quotes'
import { changeNumber, formatDate } from '@/lib/utils'
import { isCustomer } from '@/types/role'
import { RequestFiles } from '../components/RequestFiles'
import { RequestStatusLabel } from '../components/RequestTable'
import { WorkSteps } from '../components/WorkSteps'
import { requestQuery } from '../queries/request.queries'
import type { RequestSource } from '../types/request.types'

const sources: Record<RequestSource, string> = { whatsApp: 'by WhatsApp', email: 'by email', phone: 'by phone', other: 'in another way' }

export function RequestPage({ organizationId, requestId }: { organizationId: string; requestId: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: request } = useSuspenseQuery(requestQuery(organizationId, requestId))
  const fromCustomer = isCustomer(organization.role)
  return (
    <>
      <Link to="/$organizationId/requests" params={{ organizationId }} className="link small">Requests</Link>
      <h1 className="h1 mt-2 wrap-anywhere">{request.title}</h1>
      <p className="small mt-1 mb-2 text-muted">{request.number !== null && `${changeNumber(request.number)}, `}{request.customerName}, {request.projectName}</p>
      <RequestStatusLabel request={request} />
      {fromCustomer && (request.status === 'submitted' || request.status === 'estimating') && <p className="mt-4">{organization.name} will reply with a price before any work starts.</p>}
      <WorkSteps organization={organization} request={request} />
      <InvoiceCard organization={organization} request={request} />
      <RequestQuotes organization={organization} requestId={requestId} customerName={request.customerName} estimating={request.status === 'estimating'} />
      <h2 className="h2 mt-8 mb-3">{fromCustomer ? 'What you asked for' : 'What they asked for'}</h2>
      <Card>
        <p className="whitespace-pre-line wrap-anywhere">{request.details || 'No more details.'}</p>
        <p className="small mt-4 text-muted">Added by {request.createdBy}, {formatDate(request.createdAt)}{request.source && `. The customer asked ${sources[request.source]}`}</p>
      </Card>
      <RequestFiles organizationId={organizationId} request={request} fromCustomer={fromCustomer} />
    </>
  )
}
