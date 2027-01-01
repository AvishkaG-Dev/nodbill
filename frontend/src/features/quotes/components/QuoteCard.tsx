import type { ReactNode } from 'react'
import { Card } from '@/components/ui/card'
import { formatMoney } from '@/lib/utils'

interface Props {
  title: string
  /** Such as "Quote version 1, sent 12 Feb 2027". */
  note: string
  quote: { included: string; notIncluded: string; hours: number; hourlyRate: number | null; currency: string; total: number | null; addedWorkingDays: number }
  children?: ReactNode
}

/** The quote as the customer sees it. The preview uses the same card, so both always match. */
export function QuoteCard({ title, note, quote, children }: Props) {
  const hours = `${quote.hours} ${quote.hours === 1 ? 'hour' : 'hours'}`
  return (
    <Card className="grid gap-5">
      <div>
        <h2 className="h2 wrap-anywhere">{title}</h2>
        <p className="small text-muted">{note}</p>
      </div>
      <div>
        <h3 className="font-semibold">What is included</h3>
        <p className="whitespace-pre-line wrap-anywhere">{quote.included}</p>
      </div>
      {quote.notIncluded && (
        <div>
          <h3 className="font-semibold">What is not included</h3>
          <p className="whitespace-pre-line wrap-anywhere">{quote.notIncluded}</p>
        </div>
      )}
      <dl className="grid gap-3 border-t border-line pt-5">
        <div className="flex justify-between gap-4"><dt className="text-muted">Added time</dt><dd className="text-right">{quote.addedWorkingDays === 0 ? 'None' : `${quote.addedWorkingDays} working ${quote.addedWorkingDays === 1 ? 'day' : 'days'}`}</dd></div>
        <div className="flex justify-between gap-4"><dt className="text-muted">Work</dt><dd className="text-right">{quote.hourlyRate === null ? hours : `${hours} at ${formatMoney(quote.hourlyRate, quote.currency)}`}</dd></div>
        {quote.total !== null && <div className="flex items-baseline justify-between gap-4"><dt className="font-semibold">Total price</dt><dd className="h1 text-right">{formatMoney(quote.total, quote.currency)}</dd></div>}
      </dl>
      {children}
    </Card>
  )
}
