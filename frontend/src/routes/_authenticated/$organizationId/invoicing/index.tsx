import { createFileRoute, notFound } from '@tanstack/react-router'
import { z } from 'zod'
import { NotAvailable, PageError } from '@/components/common/not-available'
import { InvoicingPage } from '@/features/invoicing/pages/InvoicingPage'
import { billingLists } from '@/features/invoicing/types/invoicing.types'
import { seesInvoices } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/invoicing/')({
  validateSearch: z.object({ show: z.enum(billingLists).optional().catch(undefined), currency: z.string().optional().catch(undefined) }),
  beforeLoad: ({ context }) => {
    if (!seesInvoices(context.organization.role)) throw notFound()
  },
  notFoundComponent: NotAvailable,
  errorComponent: PageError,
  component: function Invoicing() {
    return <InvoicingPage {...Route.useParams()} show={Route.useSearch().show ?? 'ready'} currency={Route.useSearch().currency} />
  },
})
