import { useMutation } from '@tanstack/react-query'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { changeNumber, formatDate } from '@/lib/utils'
import { downloadReceipt } from '../api/quotes.api'
import type { Decision } from '../types/quote.types'

interface Props {
  organizationId: string
  organizationName: string
  requestId: string
  decision: Decision
  fromCustomer: boolean
  /** The receipt shows the price, so only people who see prices can open it. */
  hasReceipt: boolean
}

/** What was decided about the newest quote, by whom and what it changed. */
export function DecisionNote({ organizationId, organizationName, requestId, decision, fromCustomer, hasReceipt }: Props) {
  const receipt = useMutation({ mutationFn: (number: number) => downloadReceipt(organizationId, requestId, number) })
  const { number } = decision
  if (number === null) {
    return (
      <Card className="mt-4 grid gap-2">
        <h3 className="font-semibold">Declined by {decision.decidedBy}, {formatDate(decision.decidedAt)}</h3>
        <p>No work will start. {fromCustomer ? `${organizationName} can send you a new version.` : 'You can send a new version.'}</p>
        {decision.comment && <p className="whitespace-pre-line wrap-anywhere"><span className="text-muted">Comment: </span>{decision.comment}</p>}
      </Card>
    )
  }
  const moved = decision.dueDateAfter !== decision.dueDateBefore
  const facts = [
    ['Number', changeNumber(number)],
    ['Approved by', decision.decidedBy],
    ['Date', formatDate(decision.decidedAt)],
    [moved ? 'New due date' : 'Due date', decision.dueDateAfter ? formatDate(decision.dueDateAfter) : 'Not set yet'],
  ]
  return (
    <Card className="mt-4 grid gap-5">
      <div>
        <h3 className="h2">This work is approved</h3>
        <p>{fromCustomer ? `${organizationName} can now start the work.` : 'The work can start.'}</p>
      </div>
      <dl className="grid gap-4 sm:grid-cols-4">
        {facts.map(([name, value]) => <div key={name}><dt className="small text-muted">{name}</dt><dd className="font-semibold wrap-anywhere">{value}</dd></div>)}
      </dl>
      {decision.comment && <p className="whitespace-pre-line wrap-anywhere"><span className="text-muted">Comment: </span>{decision.comment}</p>}
      <ErrorNote error={receipt.error} />
      {hasReceipt && <div><Button variant="second" pending={receipt.isPending} onClick={() => receipt.mutate(number)}>Download receipt (PDF)</Button></div>}
    </Card>
  )
}
