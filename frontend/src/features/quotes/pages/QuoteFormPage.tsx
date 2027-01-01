import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQueryClient, useSuspenseQuery } from '@tanstack/react-query'
import { Link, useNavigate } from '@tanstack/react-router'
import { useForm, useWatch } from 'react-hook-form'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Field, inputStyle } from '@/components/ui/field'
import { requestQuery, requestsKey } from '@/features/requests'
import { formatMoney } from '@/lib/utils'
import { saveDraft } from '../api/quotes.api'
import { draftQuery } from '../queries/quote.queries'
import { quoteSchema, type QuoteForm } from '../schemas/quote.schema'

export function QuoteFormPage({ organizationId, requestId }: { organizationId: string; requestId: string }) {
  const { data: request } = useSuspenseQuery(requestQuery(organizationId, requestId))
  const { data: draft } = useSuspenseQuery(draftQuery(organizationId, requestId))
  const client = useQueryClient()
  const navigate = useNavigate()
  const form = useForm<QuoteForm>({
    resolver: zodResolver(quoteSchema),
    defaultValues: { hours: draft.hours?.toString() ?? '', addedWorkingDays: draft.addedWorkingDays.toString(), included: draft.included, notIncluded: draft.notIncluded },
  })
  const errors = form.formState.errors
  const typedHours = useWatch({ control: form.control, name: 'hours' })
  const hours = quoteSchema.shape.hours.safeParse(typedHours).success ? Number(typedHours) : null
  const save = useMutation({
    mutationFn: (value: QuoteForm) => saveDraft(organizationId, requestId, { ...value, hours: Number(value.hours), addedWorkingDays: Number(value.addedWorkingDays) }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: requestsKey(organizationId) })
      await navigate({ to: '/$organizationId/requests/$requestId/preview', params: { organizationId, requestId } })
    },
  })

  return (
    <div className="mx-auto max-w-[680px]">
      <Link to="/$organizationId/requests/$requestId" params={{ organizationId, requestId }} className="link small">Back to request</Link>
      <h1 className="h1 mt-2">{draft.nextVersion === 1 ? 'Write quote' : `Write quote version ${draft.nextVersion}`}</h1>
      <p className="small mt-1 mb-9 text-muted wrap-anywhere">{request.title}, for {request.customerName}</p>
      {draft.hourlyRate === 0 && (
        <p role="alert" className="mb-6 rounded-xl bg-waitbg px-4 py-3 text-wait">
          This project has no hourly rate yet. <Link to="/$organizationId/projects/$projectId/edit" params={{ organizationId, projectId: request.projectId }} className="font-semibold underline">Set it in the project details</Link>
        </p>
      )}
      <form onSubmit={(event) => void form.handleSubmit((value) => save.mutate(value))(event)} className="grid gap-5" noValidate>
        <div className="grid items-start gap-5 sm:grid-cols-2">
          <Field label="Hours" error={errors.hours?.message}>{(props) => <input {...props} {...form.register('hours')} inputMode="decimal" autoComplete="off" className={inputStyle} />}</Field>
          <Field label="Added working days" error={errors.addedWorkingDays?.message} help="How much later the project will be ready.">{(props) => <input {...props} {...form.register('addedWorkingDays')} inputMode="numeric" autoComplete="off" className={inputStyle} />}</Field>
        </div>
        <p role="status" className="rounded-xl bg-quiet px-4 py-3">
          {hours === null ? `Enter the hours to see the price. The rate is ${formatMoney(draft.hourlyRate, draft.currency)} per hour.` : <>{hours} hours × {formatMoney(draft.hourlyRate, draft.currency)} = <strong>{formatMoney(Math.round(hours * draft.hourlyRate * 100) / 100, draft.currency)}</strong></>}
        </p>
        <Field label="What is included" error={errors.included?.message}>{(props) => <textarea {...props} {...form.register('included')} rows={4} className={`${inputStyle} py-2.5`} />}</Field>
        <Field label="What is not included (optional)" error={errors.notIncluded?.message}>{(props) => <textarea {...props} {...form.register('notIncluded')} rows={3} className={`${inputStyle} py-2.5`} />}</Field>
        <ErrorNote error={save.error} />
        <div><Button type="submit" pending={save.isPending}>Save and preview</Button></div>
      </form>
    </div>
  )
}
