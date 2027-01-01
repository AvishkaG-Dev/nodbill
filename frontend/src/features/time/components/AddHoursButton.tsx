import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { format } from 'date-fns'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Dialog } from '@/components/ui/dialog'
import { Field, inputStyle } from '@/components/ui/field'
import type { Organization } from '@/features/organizations'
import { canDoWork } from '@/types/role'
import { addTime } from '../api/time.api'
import { workKey } from '../queries/time.queries'
import { timeSchema, type TimeForm } from '../schemas/time.schema'
import type { Work } from '../types/time.types'

/** Shows nothing to people who do not do the work. */
export function AddHoursButton({ organization, work }: { organization: Organization; work: Work }) {
  const [open, setOpen] = useState(false)
  if (!canDoWork(organization.role)) return null
  return (
    <>
      <Button variant="second" size="small" aria-label={`Add hours to ${work.title}`} onClick={() => setOpen(true)}>Add hours</Button>
      {open && <AddHoursDialog organization={organization} work={work} onClose={() => setOpen(false)} />}
    </>
  )
}

function AddHoursDialog({ organization, work, onClose }: { organization: Organization; work: Work; onClose: () => void }) {
  const client = useQueryClient()
  const form = useForm<TimeForm>({ resolver: zodResolver(timeSchema), defaultValues: { hours: '', date: format(new Date(), 'yyyy-MM-dd'), note: '' } })
  const errors = form.formState.errors
  const save = useMutation({
    mutationFn: (value: TimeForm) => addTime(organization.id, { taskId: work.taskId ?? null, requestId: work.requestId ?? null, ...value, hours: Number(value.hours) }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: workKey(organization.id) })
      toast.success('Your hours are saved')
      onClose()
    },
  })
  return (
    <Dialog title="Add hours" description={work.title} agency={organization.name} onClose={onClose}>
      <form onSubmit={(event) => void form.handleSubmit((value) => save.mutate(value))(event)} className="grid gap-5" noValidate>
        <div className="grid gap-5 sm:grid-cols-2">
          <Field label="Hours" error={errors.hours?.message}>{(props) => <input {...props} {...form.register('hours')} inputMode="decimal" autoComplete="off" className={inputStyle} />}</Field>
          <Field label="Date" error={errors.date?.message}>{(props) => <input {...props} {...form.register('date')} type="date" className={inputStyle} />}</Field>
        </div>
        <Field label="Note (optional)" error={errors.note?.message}>{(props) => <input {...props} {...form.register('note')} autoComplete="off" className={inputStyle} />}</Field>
        <p className="small text-muted">Managers of the project, admins and owners can see your hours. The customer never sees hours by person.</p>
        <ErrorNote error={save.error} />
        <div className="flex flex-wrap gap-3">
          <Button type="submit" pending={save.isPending}>Save hours</Button>
          <Button variant="second" onClick={onClose}>Cancel</Button>
        </div>
      </form>
    </Dialog>
  )
}
