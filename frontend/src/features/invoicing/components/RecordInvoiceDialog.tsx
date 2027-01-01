import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { format } from 'date-fns'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Dialog } from '@/components/ui/dialog'
import { Field, inputStyle } from '@/components/ui/field'
import type { Organization } from '@/features/organizations'
import { requestsKey, type WorkRequest } from '@/features/requests'
import { formatMoney } from '@/lib/utils'
import { recordInvoice } from '../api/invoicing.api'
import { invoiceSchema, type InvoiceForm } from '../schemas/invoice.schema'

interface Props {
  organization: Organization
  request: WorkRequest
  onClose: () => void
}

export function RecordInvoiceDialog({ organization, request, onClose }: Props) {
  const client = useQueryClient()
  const form = useForm<InvoiceForm>({ resolver: zodResolver(invoiceSchema), defaultValues: { number: '', date: format(new Date(), 'yyyy-MM-dd') } })
  const errors = form.formState.errors
  const save = useMutation({
    mutationFn: (value: InvoiceForm) => recordInvoice(organization.id, request.id, value),
    onSuccess: async (_, { number }) => {
      await client.invalidateQueries({ queryKey: requestsKey(organization.id) })
      toast.success(`Invoice ${number} is saved`)
      onClose()
    },
  })
  return (
    <Dialog title="Record an invoice" description="Use this after you made the invoice in another program. Nodbill does not send it." agency={organization.name} onClose={onClose}>
      <form onSubmit={(event) => void form.handleSubmit((value) => save.mutate(value))(event)} className="grid gap-5" noValidate>
        <div className="flex flex-wrap items-baseline justify-between gap-3 border-y border-line py-4">
          <p className="min-w-0"><strong className="block wrap-anywhere">{request.title}</strong><span className="small text-muted">{request.customerName}, {request.projectName}</span></p>
          <p className="h2">{formatMoney(request.amount ?? 0, request.currency ?? '')}</p>
        </div>
        <Field label="Invoice number" error={errors.number?.message}>{(props) => <input {...props} {...form.register('number')} autoComplete="off" className={inputStyle} />}</Field>
        <Field label="Invoice date" error={errors.date?.message}>{(props) => <input {...props} {...form.register('date')} type="date" className={inputStyle} />}</Field>
        <ErrorNote error={save.error} />
        <div className="flex flex-wrap gap-3">
          <Button type="submit" pending={save.isPending}>Record invoice</Button>
          <Button variant="second" onClick={onClose}>Cancel</Button>
        </div>
      </form>
    </Dialog>
  )
}
