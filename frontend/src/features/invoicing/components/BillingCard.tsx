import { Link } from '@tanstack/react-router'
import { formatMoney } from '@/lib/utils'
import type { BillingList, BillingTotals } from '../types/invoicing.types'

interface Props {
  organizationId: string
  totals: BillingTotals
  /** Each amount opens its list. A project page shows the list below the card already. */
  linked?: boolean
}

/** The four amounts of one currency. */
export function BillingCard({ organizationId, totals, linked = false }: Props) {
  const { currency } = totals
  const name = (show: BillingList, label: string) => linked
    ? <Link to="/$organizationId/invoicing" params={{ organizationId }} search={{ show, currency }} className="underline underline-offset-4 outline-white">{label}</Link> : label
  const others: [BillingList, string, number][] = [['approved', 'Approved', totals.approved], ['done', 'Done', totals.done], ['invoiced', 'Invoiced', totals.invoiced]]
  return (
    <section aria-label={`Extra work in ${currency}`} className="overflow-hidden rounded-[18px] bg-hero text-white">
      <dl className="p-7 max-sm:p-5">
        <dt className="text-[18px]">{name('ready', 'Ready to invoice')}</dt>
        <dd className="text-[40px] leading-[52px] font-extrabold tracking-tight max-sm:text-[32px]">{formatMoney(totals.readyToInvoice, currency)}</dd>
        <dd>{totals.readyCount === 0 ? 'Finished extra work that has no invoice yet appears here.' : `${totals.readyCount} finished ${totals.readyCount === 1 ? 'change has' : 'changes have'} no invoice yet.`}</dd>
      </dl>
      <dl className="grid bg-black/20 sm:grid-cols-3">
        {others.map(([show, label, amount]) => (
          <div key={show} className="border-white/20 px-7 py-4 max-sm:flex max-sm:items-center max-sm:justify-between max-sm:border-t max-sm:px-5 max-sm:py-3 sm:border-l sm:first:border-l-0">
            <dt className="small">{name(show, label)}</dt>
            <dd className="h2">{formatMoney(amount, currency)}</dd>
          </div>
        ))}
      </dl>
    </section>
  )
}
