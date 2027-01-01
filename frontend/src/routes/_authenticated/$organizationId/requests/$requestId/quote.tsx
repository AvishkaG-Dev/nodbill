import { createFileRoute, notFound } from '@tanstack/react-router'
import { NotAvailable, PageError } from '@/components/common/not-available'
import { QuoteFormPage } from '@/features/quotes/pages/QuoteFormPage'
import { draftQuery } from '@/features/quotes/queries/quote.queries'
import { canManageProjects } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/requests/$requestId/quote')({
  beforeLoad: ({ context }) => {
    if (!canManageProjects(context.organization.role)) throw notFound()
  },
  // Always the newest draft, so the form never starts from an old one.
  loader: ({ context, params }) => context.queryClient.fetchQuery(draftQuery(params.organizationId, params.requestId)),
  notFoundComponent: NotAvailable,
  errorComponent: PageError,
  component: function Quote() {
    return <QuoteFormPage {...Route.useParams()} />
  },
})
