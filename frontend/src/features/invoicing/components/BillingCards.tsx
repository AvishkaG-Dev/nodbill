import { useSuspenseQuery } from '@tanstack/react-query'
import { EmptyState } from '@/components/common/states'
import { totalsQuery } from '../queries/invoicing.queries'
import { BillingCard } from './BillingCard'

/** One card for each currency. They are never added together or converted. */
export function BillingCards({ organizationId, projectId }: { organizationId: string; projectId?: string }) {
  const { data: totals } = useSuspenseQuery(totalsQuery(organizationId, projectId))
  if (totals.length === 0) return projectId ? null : <EmptyState title="No approved extra work yet" text="The amounts appear here after a customer approves a quote." />
  return (
    <div className="grid gap-4">
      {totals.map((one) => <BillingCard key={one.currency} organizationId={organizationId} totals={one} linked={!projectId} />)}
      <p className="small text-muted">{totals.length > 1 && 'Each currency has its own amounts. '}The same work can be in more than one amount, so do not add them together.</p>
    </div>
  )
}
