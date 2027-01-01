import { useState } from 'react'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import type { Organization } from '@/features/organizations'
import type { WorkRequest } from '@/features/requests'
import { formatDate, formatMoney } from '@/lib/utils'
import { canRecordInvoices } from '@/types/role'
import { RecordInvoiceButton } from './RecordInvoiceButton'
import { RemoveInvoiceDialog } from './RemoveInvoiceDialog'

/** The invoice part of a request page. Empty until the work is done, and for people who may not see invoices. */
export function InvoiceCard({ organization, request }: { organization: Organization; request: WorkRequest }) {
  const [removing, setRemoving] = useState(false)
  if (request.billing === null) return null
  const price = formatMoney(request.amount ?? 0, request.currency ?? '')
  return (
    <section aria-labelledby="invoice" className="mt-8">
      <h2 id="invoice" className="h2 mb-3">Invoice</h2>
      <Card className="flex flex-wrap items-center justify-between gap-4">
        {request.billing === 'ready' ? (
          <>
            <p>{price} is ready to invoice.</p>
            <RecordInvoiceButton organization={organization} request={request} />
          </>
        ) : (
          <>
            <div>
              <p><strong className="wrap-anywhere">{request.invoiceNumber}</strong>{request.invoiceDate && `, ${formatDate(request.invoiceDate)}`}, {price}</p>
              <p className="small text-muted">Invoiced does not mean paid.</p>
            </div>
            {canRecordInvoices(organization.role) && <Button variant="second" size="small" onClick={() => setRemoving(true)}>Remove the record</Button>}
          </>
        )}
      </Card>
      {removing && request.billing === 'invoiced' && <RemoveInvoiceDialog organization={organization} request={request} onClose={() => setRemoving(false)} />}
    </section>
  )
}
