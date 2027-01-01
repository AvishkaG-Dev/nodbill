import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { formatDate } from '@/lib/utils'
import { quotesQuery } from '../queries/quote.queries'
import type { Quote } from '../types/quote.types'
import { QuoteCard } from './QuoteCard'

interface Props {
  organizationId: string
  requestId: string
  customerName: string
  canWrite: boolean
  estimating: boolean
}

const noteOf = (quote: Quote) => `Quote version ${quote.version}, sent ${formatDate(quote.sentAt)} by ${quote.sentBy}`

/** The part of a request page about its price: the next step, the newest quote and the older versions. */
export function RequestQuotes({ organizationId, requestId, customerName, canWrite, estimating }: Props) {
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
        {canWrite && write('Write a new version', 'second')}
      </div>
      <QuoteCard title={newest.title} note={noteOf(newest)} quote={newest} />
      {older.length > 0 && (
        <details className="mt-4">
          <summary className="link inline-block min-h-11 cursor-pointer py-2">Earlier versions ({older.length})</summary>
          <p className="small mb-3 text-muted">A newer version replaced these.</p>
          <div className="grid gap-4">{older.map((quote) => <QuoteCard key={quote.id} title={quote.title} note={noteOf(quote)} quote={quote} />)}</div>
        </details>
      )}
    </section>
  )
}
