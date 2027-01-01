import { createFileRoute, notFound } from '@tanstack/react-router'
import { NotAvailable, PageError } from '@/components/common/not-available'
import { QuotePreviewPage } from '@/features/quotes/pages/QuotePreviewPage'
import { draftQuery } from '@/features/quotes/queries/quote.queries'
import { canManageProjects } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/requests/$requestId/preview')({
  beforeLoad: ({ context }) => {
    if (!canManageProjects(context.organization.role)) throw notFound()
  },
  // Always the newest draft, so the form never starts from an old one.
  loader: ({ context, params }) => context.queryClient.fetchQuery(draftQuery(params.organizationId, params.requestId)),
  notFoundComponent: NotAvailable,
  errorComponent: PageError,
  component: function Quote() {
    return <QuotePreviewPage {...Route.useParams()} />
  },
})
