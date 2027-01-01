import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Dialog } from '@/components/ui/dialog'
import { Checkbox, Field, inputStyle } from '@/components/ui/field'
import type { Customer } from '@/features/customers'
import type { Organization } from '@/features/organizations'
import { isCustomer, roleNames, seesAllProjects } from '@/types/role'
import { sendInvitation } from '../api/team.api'
import { useTeamChange } from '../mutations/useTeamChange'
import { invitationSchema, type InvitationForm } from '../schemas/invitation.schema'
import { levelHelp, levelsFor } from './levels'

interface Props {
  agency: Organization
  customers: Customer[]
  /** Opens the form for a person of this customer. */
  start?: { customerId: string; email: string }
  onClose: () => void
}

export function InvitePersonDialog({ agency, customers, start, onClose }: Props) {
  const form = useForm<InvitationForm>({ resolver: zodResolver(invitationSchema), defaultValues: { email: start?.email ?? '', role: start ? 'customerApprover' : 'teamMember', customerId: start?.customerId ?? '', projectIds: [] } })
  const [role, customerId] = useWatch({ control: form.control, name: ['role', 'customerId'] })
  const errors = form.formState.errors
  const projects = customers.filter((customer) => !isCustomer(role) || customer.id === customerId).flatMap((customer) => customer.projects)

  const send = useTeamChange(agency.id, (value: InvitationForm) => sendInvitation(agency.id, {
    email: value.email,
    role: value.role,
    customerId: isCustomer(value.role) ? value.customerId : null,
    // Drops choices that were made before the level or customer changed.
    projectIds: seesAllProjects(value.role) ? [] : value.projectIds.filter((id) => projects.some((project) => project.id === id)),
  }))
  const submit = form.handleSubmit((value) => send.mutate(value, { onSuccess: () => { toast.success(`Invitation sent to ${value.email}`); onClose() } }))

  return (
    <Dialog title="Invite a person" agency={agency.name} onClose={onClose}>
      <form onSubmit={(event) => void submit(event)} className="grid gap-5" noValidate>
        <Field label="Email" error={errors.email?.message}>
          {(props) => <input {...props} {...form.register('email')} type="email" autoComplete="off" className={inputStyle} />}
        </Field>
        <Field label="Level" help={levelHelp[role]}>
          {(props) => (
            <select {...props} {...form.register('role')} className={inputStyle}>
              <optgroup label={agency.name}>{levelsFor(agency.role).map((value) => <option key={value} value={value}>{roleNames[value]}</option>)}</optgroup>
              <optgroup label="Customer">
                <option value="customerApprover">Customer, can approve</option>
                <option value="customerMember">Customer, can view and ask for work</option>
              </optgroup>
            </select>
          )}
        </Field>
        {isCustomer(role) && (
          <Field label="Customer" error={errors.customerId?.message}>
            {(props) => (
              <select {...props} {...form.register('customerId')} className={inputStyle}>
                <option value="">Choose a customer</option>
                {customers.map((customer) => <option key={customer.id} value={customer.id}>{customer.name}</option>)}
              </select>
            )}
          </Field>
        )}
        {!seesAllProjects(role) && projects.length > 0 && (
          <fieldset>
            <legend className="mb-1 font-semibold">Projects they can open</legend>
            {projects.map((project) => <Checkbox key={project.id} label={project.name} value={project.id} {...form.register('projectIds')} />)}
            <p className="small mt-2 text-muted">A person with no projects sees nothing until someone adds them.</p>
          </fieldset>
        )}
        <ErrorNote error={send.error} />
        <div className="flex flex-wrap gap-3">
          <Button type="submit" pending={send.isPending}>Send invitation</Button>
          <Button variant="second" onClick={onClose}>Cancel</Button>
        </div>
      </form>
    </Dialog>
  )
}
