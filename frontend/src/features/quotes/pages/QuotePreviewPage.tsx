import { useMutation, useQueryClient, useSuspenseQuery } from '@tanstack/react-query'
import { Link, useNavigate } from '@tanstack/react-router'
import { toast } from 'sonner'
import { EmptyState, ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { requestQuery, requestsKey } from '@/features/requests'
import { toApiError } from '@/lib/api/client'
import { sendQuote } from '../api/quotes.api'
import { QuoteCard } from '../components/QuoteCard'
import { draftQuery } from '../queries/quote.queries'

export function QuotePreviewPage({ organizationId, requestId }: { organizationId: string; requestId: string }) {
  const { data: request } = useSuspenseQuery(requestQuery(organizationId, requestId))
  const { data: draft } = useSuspenseQuery(draftQuery(organizationId, requestId))
  const client = useQueryClient()
  const navigate = useNavigate()
  const params = { organizationId, requestId }
  const send = useMutation({
    mutationFn: () => sendQuote(organizationId, requestId, draft),
    onSuccess: async () => {
      toast.success(`Quote version ${draft.nextVersion} was sent`)
      await navigate({ to: '/$organizationId/requests/$requestId', params })
      await client.invalidateQueries({ queryKey: requestsKey(organizationId) })
    },
    // Something changed. Show the values of now, so the next Send is about what is on the screen.
    onError: (error) => { if (toApiError(error).status === 409) void client.invalidateQueries({ queryKey: requestsKey(organizationId) }) },
  })

  if (draft.revision === null || draft.hours === null)
    return <EmptyState title="There is no draft to send" text="It may have been sent already." action={<Button asChild className="mt-3"><Link to="/$organizationId/requests/$requestId" params={params}>Open the request</Link></Button>} />

  const approvers = draft.approvers.join(', ')
  return (
    <div className="mx-auto max-w-[680px]">
      <Link to="/$organizationId/requests/$requestId/quote" params={params} className="link small">Edit quote</Link>
      <h1 className="h1 mt-2">Check, then send</h1>
      <p className="small mt-1 mb-8 text-muted">This is exactly what {request.customerName} will see.</p>
      <QuoteCard title={request.title} note={`Quote version ${draft.nextVersion}, not sent yet`} quote={{ ...draft, hours: draft.hours }} />
      <div className="mt-6 grid justify-items-start gap-3">
        <p className={approvers ? undefined : 'rounded-xl bg-waitbg px-4 py-3 text-wait'}>
          {approvers ? `${approvers} can decide on this quote.` : `Nobody from ${request.customerName} can approve quotes on this project yet. You can send it now and invite an approver later.`}
        </p>
        <p className="small text-muted">{approvers ? 'They get an email with a link. ' : 'The customer finds it in Nodbill. '}After you send it, this version is locked.</p>
        <ErrorNote error={send.error} />
        <Button pending={send.isPending} onClick={() => send.mutate()}>Send quote</Button>
      </div>
    </div>
  )
}
