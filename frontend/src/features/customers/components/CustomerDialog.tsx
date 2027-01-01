import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Dialog } from '@/components/ui/dialog'
import { Field, inputStyle } from '@/components/ui/field'
import { organizationKey, type Organization } from '@/features/organizations'
import { addCustomer, changeCustomer } from '../api/customers.api'
import { customerSchema } from '../schemas/customer.schema'
import type { CustomerDetails, CustomerInput } from '../types/customer.types'

interface Props {
  organization: Organization
  /** Changes this customer. Without it, adds a new one. */
  customer?: CustomerDetails
  onClose: () => void
  onAdded?: (id: string) => void
}

export function CustomerDialog({ organization, customer, onClose, onAdded }: Props) {
  const client = useQueryClient()
  const form = useForm<CustomerInput>({
    resolver: zodResolver(customerSchema),
    defaultValues: { name: customer?.name ?? '', contactName: customer?.contactName ?? '', contactEmail: customer?.contactEmail ?? '' },
  })
  const save = useMutation({
    mutationFn: async (value: CustomerInput) => {
      if (!customer) return addCustomer(organization.id, value)
      await changeCustomer(organization.id, customer.id, value)
      return customer.id
    },
    onSuccess: async (id, value) => {
      await client.invalidateQueries({ queryKey: organizationKey(organization.id) })
      toast.success(customer ? 'Changes saved' : `${value.name} was added`)
      onClose()
      if (!customer) onAdded?.(id)
    },
  })
  const errors = form.formState.errors

  return (
    <Dialog title={customer ? 'Change customer' : 'Add customer'} agency={organization.name} onClose={onClose}>
      <form onSubmit={(event) => void form.handleSubmit((value) => save.mutate(value))(event)} className="grid gap-5" noValidate>
        <Field label="Business name" error={errors.name?.message}>
          {(props) => <input {...props} {...form.register('name')} autoComplete="off" className={inputStyle} />}
        </Field>
        <div className="grid items-start gap-5 sm:grid-cols-2">
          <Field label="Contact person (optional)" error={errors.contactName?.message}>
            {(props) => <input {...props} {...form.register('contactName')} autoComplete="off" className={inputStyle} />}
          </Field>
          <Field label="Email (optional)" error={errors.contactEmail?.message}>
            {(props) => <input {...props} {...form.register('contactEmail')} type="email" autoComplete="off" className={inputStyle} />}
          </Field>
        </div>
        <p className="small text-muted">No email is sent now. The contact can open projects only after an owner or admin invites them. Customers are always free.</p>
        <ErrorNote error={save.error} />
        <div className="flex flex-wrap gap-3">
          <Button type="submit" pending={save.isPending}>{customer ? 'Save changes' : 'Add customer'}</Button>
          <Button variant="second" onClick={onClose}>Cancel</Button>
        </div>
      </form>
    </Dialog>
  )
}
