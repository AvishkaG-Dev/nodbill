import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQueryClient, useSuspenseQuery } from '@tanstack/react-query'
import { Link, useNavigate } from '@tanstack/react-router'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { EmptyState, ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Checkbox, Field, inputStyle } from '@/components/ui/field'
import { customersQuery } from '@/features/customers'
import { organizationKey, organizationQuery } from '@/features/organizations'
import { addProject, changeProject } from '../api/projects.api'
import { currencies, projectSchema, toForm, toInput, type ProjectForm } from '../schemas/project.schema'
import type { ProjectDetails } from '../types/project.types'

interface Props {
  organizationId: string
  /** Changes this project. Without it, adds a new one. */
  project?: ProjectDetails
  customerId?: string | undefined
}

export function ProjectFormPage({ organizationId, project, customerId = '' }: Props) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: customers } = useSuspenseQuery(customersQuery(organizationId))
  const client = useQueryClient()
  const navigate = useNavigate()
  const known = customers.some((customer) => customer.id === customerId) ? customerId : ''
  const form = useForm<ProjectForm>({ resolver: zodResolver(projectSchema), defaultValues: toForm(project, known || (customers.length === 1 ? (customers[0]?.id ?? '') : '')) })
  const errors = form.formState.errors
  const save = useMutation({
    mutationFn: async (value: ProjectForm) => {
      if (!project) return addProject(organizationId, toInput(value))
      await changeProject(organizationId, project.id, toInput(value))
      return project.id
    },
    onSuccess: async (projectId, value) => {
      await client.invalidateQueries({ queryKey: organizationKey(organizationId) })
      toast.success(project ? 'Changes saved' : `${value.name} was added`)
      // A new project has nobody on it yet, so that is the next step.
      await navigate({ to: project ? '/$organizationId/projects/$projectId' : '/$organizationId/projects/$projectId/people', params: { organizationId, projectId } })
    },
  })

  if (customers.length === 0)
    return <EmptyState title="Add a customer first" text="Every project belongs to a customer." action={<Button asChild className="mt-3"><Link to="/$organizationId/customers" params={{ organizationId }}>Go to customers</Link></Button>} />

  return (
    <div className="mx-auto max-w-[680px]">
      {!project && (
        <>
          <Link to="/$organizationId/projects" params={{ organizationId }} className="link small">Projects</Link>
          <h1 className="h1 mt-2">Add project</h1>
          <p className="small mt-1 mb-9 text-muted">For a customer of {organization.name}</p>
        </>
      )}
      <form onSubmit={(event) => void form.handleSubmit((value) => save.mutate(value))(event)} className="grid gap-5" noValidate>
        <h2 className="h2">The basics</h2>
        <div className="grid items-start gap-5 sm:grid-cols-2">
          <Field label="Customer" error={errors.customerId?.message} help={project && 'A project cannot move to another customer.'}>
            {(props) => project ? <input {...props} value={project.customerName} readOnly className={`${inputStyle} text-muted`} /> : (
              <select {...props} {...form.register('customerId')} className={inputStyle}>
                <option value="">Choose a customer</option>
                {customers.map((customer) => <option key={customer.id} value={customer.id}>{customer.name}</option>)}
              </select>
            )}
          </Field>
          <Field label="Project name" error={errors.name?.message}>
            {(props) => <input {...props} {...form.register('name')} autoComplete="off" className={inputStyle} />}
          </Field>
          <Field label="Currency">
            {(props) => <select {...props} {...form.register('currency')} className={inputStyle}>{Object.entries(currencies).map(([code, name]) => <option key={code} value={code}>{code}, {name}</option>)}</select>}
          </Field>
          <Field label="Hourly rate" error={errors.hourlyRate?.message} help="Used for new quotes. Customers do not see it here.">
            {(props) => <input {...props} {...form.register('hourlyRate')} inputMode="decimal" autoComplete="off" className={inputStyle} />}
          </Field>
          <Field label="Agreed price (optional)" error={errors.agreedPrice?.message} help="The price at the start, without extra work.">
            {(props) => <input {...props} {...form.register('agreedPrice')} inputMode="decimal" autoComplete="off" className={inputStyle} />}
          </Field>
        </div>
        <Field label="Agreed scope" error={errors.agreedScope?.message} help="What the agreed price covers, and what it does not. You use this to spot extra work.">
          {(props) => <textarea {...props} {...form.register('agreedScope')} rows={4} className={`${inputStyle} py-2.5`} />}
        </Field>
        <h2 className="h2 mt-4">Time</h2>
        <div className="grid items-start gap-5 sm:grid-cols-3">
          <Field label="Start date" error={errors.startDate?.message}>{(props) => <input {...props} {...form.register('startDate')} type="date" className={inputStyle} />}</Field>
          <Field label="Due date" error={errors.dueDate?.message}>{(props) => <input {...props} {...form.register('dueDate')} type="date" className={inputStyle} />}</Field>
          <Field label="Planned hours (optional)" error={errors.plannedHours?.message}>{(props) => <input {...props} {...form.register('plannedHours')} inputMode="decimal" autoComplete="off" className={inputStyle} />}</Field>
        </div>
        <div>
          <Checkbox label="Share hours with customer" {...form.register('shareHours')} />
          <p className="small text-muted">Off: the customer sees the dates, but no hours.</p>
        </div>
        <ErrorNote error={save.error} />
        <div className="mt-2 flex flex-wrap gap-3">
          <Button type="submit" pending={save.isPending}>{project ? 'Save changes' : 'Add project'}</Button>
          <Button asChild variant="second">
            {project ? <Link to="/$organizationId/projects/$projectId" params={{ organizationId, projectId: project.id }}>Cancel</Link> : <Link to="/$organizationId/projects" params={{ organizationId }}>Cancel</Link>}
          </Button>
        </div>
      </form>
    </div>
  )
}
