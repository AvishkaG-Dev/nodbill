import { useMutation, useQueryClient, useSuspenseQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { Field, inputStyle } from '@/components/ui/field'
import { meQuery, organizationKey, type Organization } from '@/features/organizations'
import { toApiError } from '@/lib/api/client'
import { formatMoney } from '@/lib/utils'
import { decide } from '../api/quotes.api'
import type { Quote } from '../types/quote.types'

/** The comment box replaces the button that opened it, so the keyboard continues there. */
const focus = (box: HTMLTextAreaElement | null) => box?.focus()

/** Approve or decline the newest quote. Only an approver of the customer gets this form. */
export function DecisionForm({ organization, requestId, quote }: { organization: Organization; requestId: string; quote: Quote }) {
  const { data: me } = useSuspenseQuery(meQuery)
  const client = useQueryClient()
  const [declining, setDeclining] = useState(false)
  const [comment, setComment] = useState('')
  // A decision also changes the request, the due date and the totals of the project.
  const reload = () => client.invalidateQueries({ queryKey: organizationKey(organization.id) })
  const save = useMutation({
    mutationFn: (approve: boolean) => decide(organization.id, requestId, { quoteId: quote.id, approve, comment: approve ? '' : comment.trim() }),
    onSuccess: async (decision) => {
      await reload()
      toast.success(decision.outcome === 'approved' ? 'Your approval is saved' : 'You declined this quote')
    },
    onError: async (error) => {
      if (toApiError(error).status !== 409) return
      // There is a newer version, or somebody else decided. This form may disappear, so the message must not depend on it.
      toast.error(toApiError(error).message)
      setDeclining(false)
      await reload()
    },
  })

  if (declining) {
    return (
      <Card className="mt-4">
        <form className="grid gap-4" onSubmit={(event) => { event.preventDefault(); save.mutate(false) }}>
          <Field label="What should change? (optional)" help={`${organization.name} will read this.`}>
            {(props) => <textarea {...props} ref={focus} rows={4} maxLength={2000} className={`${inputStyle} py-3`} value={comment} onChange={(event) => setComment(event.target.value)} />}
          </Field>
          <ErrorNote error={save.error} />
          <div className="flex flex-wrap gap-3">
            <Button type="submit" variant="danger" pending={save.isPending}>Decline this quote</Button>
            <Button variant="second" disabled={save.isPending} onClick={() => setDeclining(false)}>Go back</Button>
          </div>
        </form>
      </Card>
    )
  }
  return (
    <Card className="mt-4 grid gap-4">
      <p>You are deciding as <strong>{me.name}</strong>. Work starts only after you approve. You do not pay on this page.</p>
      <ErrorNote error={save.error} />
      <div className="flex flex-wrap gap-3">
        <Button pending={save.isPending} onClick={() => save.mutate(true)}>Approve {formatMoney(quote.total ?? 0, quote.currency)}</Button>
        <Button variant="second" disabled={save.isPending} onClick={() => { save.reset(); setDeclining(true) }}>Decline</Button>
      </div>
    </Card>
  )
}
