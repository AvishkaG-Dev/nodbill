import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import type { Organization } from '@/features/organizations'
import { formatDate } from '@/lib/utils'
import { canDecide, canManageProjects, isCustomer } from '@/types/role'
import { quotesQuery } from '../queries/quote.queries'
import type { Quote } from '../types/quote.types'
import { DecisionForm } from './DecisionForm'
import { DecisionNote } from './DecisionNote'
import { QuoteCard } from './QuoteCard'

interface Props {
  organization: Organization
  requestId: string
  customerName: string
  estimating: boolean
}

const noteOf = (quote: Quote) => `Quote version ${quote.version}, sent ${formatDate(quote.sentAt)} by ${quote.sentBy}`
const decidedOf = ({ decision }: Quote) => decision && `Declined by ${decision.decidedBy}, ${formatDate(decision.decidedAt)}.${decision.comment && ` Comment: ${decision.comment}`}`

/** The part of a request page about its price: the next step, the newest quote, its decision and the older versions. */
export function RequestQuotes({ organization, requestId, customerName, estimating }: Props) {
  const organizationId = organization.id
  const canWrite = canManageProjects(organization.role)
  const fromCustomer = isCustomer(organization.role)
  const { data: quotes } = useSuspenseQuery(quotesQuery(organizationId, requestId))
  const [newest, ...older] = quotes
  const write = (label: string, variant: 'main' | 'second') => (
    <Button asChild variant={variant}><Link to="/$organizationId/requests/$requestId/quote" params={{ organizationId, requestId }}>{label}</Link></Button>
  )
  if (!newest) {
    return canWrite ? (
      <Card className="mt-6 flex flex-wrap items-center justify-between gap-4">
        <div>
          <h2 className="h2">{estimating ? 'Next: finish the quote' : 'Next: write the quote'}</h2>
          <p>{customerName} is waiting for a price.</p>
        </div>
        {write(estimating ? 'Continue quote' : 'Write quote', 'main')}
      </Card>
    ) : null
  }
  return (
    <section aria-label="Quote" className="mt-8">
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
        <h2 className="h2">Quote</h2>
        {canWrite && newest.decision?.outcome !== 'approved' && write(estimating ? 'Continue new version' : 'Write a new version', newest.decision ? 'main' : 'second')}
      </div>
      <QuoteCard title={newest.title} note={noteOf(newest)} quote={newest} />
      {newest.decision && <DecisionNote organizationId={organizationId} organizationName={organization.name} requestId={requestId} decision={newest.decision} fromCustomer={fromCustomer} hasReceipt={newest.total !== null} />}
      {!newest.decision && canDecide(organization.role) && <DecisionForm organization={organization} requestId={requestId} quote={newest} />}
      {!newest.decision && !canDecide(organization.role) && (
        <p className="mt-4 text-muted">{fromCustomer ? 'An approver from your company decides on this quote.' : `${customerName} decides on this quote.`} Only an approver can approve or decline.</p>
      )}
      {older.length > 0 && (
        <details className="mt-4">
          <summary className="link inline-block min-h-11 cursor-pointer py-2">Earlier versions ({older.length})</summary>
          <p className="small mb-3 text-muted">A newer version replaced these.</p>
          <div className="grid gap-4">{older.map((quote) => <QuoteCard key={quote.id} title={quote.title} note={noteOf(quote)} quote={quote}>{quote.decision && <p className="whitespace-pre-line wrap-anywhere">{decidedOf(quote)}</p>}</QuoteCard>)}</div>
        </details>
      )}
    </section>
  )
}
