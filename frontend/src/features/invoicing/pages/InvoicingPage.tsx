import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { PeopleTable } from '@/components/common/people-table'
import { EmptyState, PageTitle } from '@/components/common/states'
import { Card } from '@/components/ui/card'
import { organizationQuery } from '@/features/organizations'
import { RequestStatusLabel, requestsQuery, type WorkRequest } from '@/features/requests'
import { changeNumber, formatDate, formatMoney } from '@/lib/utils'
import { RecordInvoiceButton } from '../components/RecordInvoiceButton'
import type { BillingList } from '../types/invoicing.types'

const lists: Record<BillingList, { title: string; empty: string; has: (request: WorkRequest) => boolean }> = {
  ready: { title: 'Ready to invoice', empty: 'Finished extra work appears here until you record its invoice.', has: (r) => r.billing === 'ready' },
  approved: { title: 'Approved', empty: 'Extra work appears here after a customer approves it.', has: (r) => r.number !== null },
  done: { title: 'Done', empty: 'Extra work appears here when it is finished.', has: (r) => r.status === 'done' },
  invoiced: { title: 'Invoiced', empty: 'Extra work appears here after you record its invoice.', has: (r) => r.billing === 'invoiced' },
}
const nameOf = (request: WorkRequest) => `${request.number === null ? '' : `${changeNumber(request.number)}, `}${request.title}`

export function InvoicingPage({ organizationId, show, currency }: { organizationId: string; show: BillingList; currency: string | undefined }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: requests } = useSuspenseQuery(requestsQuery(organizationId))
  const rows = requests.filter((request) => lists[show].has(request) && (!currency || request.currency === currency))
  const open = (request: WorkRequest) => <Link to="/$organizationId/requests/$requestId" params={{ organizationId, requestId: request.id }} className="link font-semibold wrap-anywhere">{nameOf(request)}</Link>
  return (
    <>
      <PageTitle title="Invoicing" text="Extra work of the projects you can open. Invoiced does not mean paid." />
      <nav aria-label="Lists" className="mb-6 flex gap-6 overflow-x-auto border-b border-line">
        {(Object.keys(lists) as BillingList[]).map((list) => (
          <Link key={list} to="/$organizationId/invoicing" params={{ organizationId }} search={{ show: list, currency }} aria-current={list === show ? 'page' : undefined}
            className="border-b-[3px] border-transparent py-2.5 font-semibold whitespace-nowrap aria-[current=page]:border-act">{lists[list].title}</Link>
        ))}
      </nav>
      {currency && <p className="small mb-4">Only {currency}. <Link to="/$organizationId/invoicing" params={{ organizationId }} search={{ show }} className="link">Show every currency</Link></p>}
      {rows.length === 0 && <EmptyState title="Nothing here" text={lists[show].empty} />}
      {rows.length > 0 && show === 'ready' && (
        <ul aria-label={lists.ready.title} className="grid gap-4">
          {rows.map((request) => (
            <li key={request.id}>
              <Card className="flex flex-wrap items-center justify-between gap-4">
                <div className="min-w-0">
                  <h2>{open(request)}</h2>
                  <p className="small text-muted wrap-anywhere">{request.customerName}, {request.projectName}. Done {request.doneAt && formatDate(request.doneAt)} by {request.doneBy}</p>
                </div>
                <div className="flex flex-wrap items-center gap-5">
                  <p className="h2">{formatMoney(request.amount ?? 0, request.currency ?? '')}</p>
                  <RecordInvoiceButton organization={organization} request={request} />
                </div>
              </Card>
            </li>
          ))}
        </ul>
      )}
      {rows.length > 0 && show !== 'ready' && (
        <PeopleTable label={lists[show].title} rows={rows} rowKey={(request) => request.id} columns={[
          { title: 'Extra work', cell: open },
          { title: 'Customer', cell: (request) => <span className="wrap-anywhere">{request.customerName}, {request.projectName}</span> },
          { title: 'Status', cell: (request) => <RequestStatusLabel request={request} /> },
          ...(show === 'invoiced' ? [{ title: 'Invoice', cell: (request: WorkRequest) => <span className="wrap-anywhere">{request.invoiceNumber}{request.invoiceDate && `, ${formatDate(request.invoiceDate)}`}</span> }] : []),
          { title: 'Price', cell: (request) => formatMoney(request.amount ?? 0, request.currency ?? '') },
        ]} />
      )}
    </>
  )
}
