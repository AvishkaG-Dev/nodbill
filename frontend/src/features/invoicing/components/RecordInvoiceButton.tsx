import { useState } from 'react'
import { Button } from '@/components/ui/button'
import type { Organization } from '@/features/organizations'
import type { WorkRequest } from '@/features/requests'
import { canRecordInvoices } from '@/types/role'
import { RecordInvoiceDialog } from './RecordInvoiceDialog'

/** Shows nothing to people who cannot record invoices. */
export function RecordInvoiceButton({ organization, request }: { organization: Organization; request: WorkRequest }) {
  const [open, setOpen] = useState(false)
  if (!canRecordInvoices(organization.role)) return null
  return (
    <>
      <Button aria-label={`Record the invoice for ${request.title}`} onClick={() => setOpen(true)}>Record the invoice</Button>
      {open && <RecordInvoiceDialog organization={organization} request={request} onClose={() => setOpen(false)} />}
    </>
  )
}
