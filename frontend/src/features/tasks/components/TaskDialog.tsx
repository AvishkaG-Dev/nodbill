import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQueryClient, useSuspenseQuery } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Dialog } from '@/components/ui/dialog'
import { Checkbox, Field, inputStyle } from '@/components/ui/field'
import type { Organization } from '@/features/organizations'
import { projectPeopleQuery } from '@/features/projects'
import { workKey } from '@/features/time'
import { canDoWork } from '@/types/role'
import { addTask, changeTask, removeTask } from '../api/tasks.api'
import { taskSchema, toForm, toInput, type TaskForm } from '../schemas/task.schema'
import type { Task } from '../types/task.types'

interface Props {
  organization: Organization
  projectId: string
  /** Without one, this adds a task. */
  task?: Task | undefined
  onClose: () => void
}

export function TaskDialog({ organization, projectId, task, onClose }: Props) {
  const client = useQueryClient()
  const { data: people } = useSuspenseQuery(projectPeopleQuery(organization.id, projectId))
  const form = useForm<TaskForm>({ resolver: zodResolver(taskSchema), defaultValues: toForm(task) })
  const errors = form.formState.errors
  const workers = people.people.filter((person) => canDoWork(person.role)).map((person) => ({ id: person.membershipId, name: person.name }))
  // A finished task keeps the name of someone who has left.
  if (task?.assigneeId && !workers.some((person) => person.id === task.assigneeId)) workers.push({ id: task.assigneeId, name: `${task.assignee ?? ''} (left the project)` })
  const finish = async (message: string) => {
    await client.invalidateQueries({ queryKey: workKey(organization.id) })
    toast.success(message)
    onClose()
  }
  const save = useMutation({
    mutationFn: (value: TaskForm) => (task ? changeTask(organization.id, task.id, toInput(value)) : addTask(organization.id, projectId, toInput(value))),
    onSuccess: () => finish(task ? 'The task was changed' : 'The task was added'),
  })
  const remove = useMutation({ mutationFn: (taskId: string) => removeTask(organization.id, taskId), onSuccess: () => finish('The task was removed') })
  return (
    <Dialog title={task ? 'Change task' : 'Add task'} description="A task is part of the agreed price. Extra work needs its own request and quote." agency={organization.name} onClose={onClose}>
      <form onSubmit={(event) => void form.handleSubmit((value) => save.mutate(value))(event)} className="grid gap-5" noValidate>
        <Field label="Task" error={errors.title?.message}>{(props) => <input {...props} {...form.register('title')} autoComplete="off" className={inputStyle} />}</Field>
        <Field label="Person (optional)" help="Only people on this project are in the list.">
          {(props) => (
            <select {...props} {...form.register('assigneeId')} className={inputStyle}>
              <option value="">Nobody yet</option>
              {workers.map((person) => <option key={person.id} value={person.id}>{person.name}</option>)}
            </select>
          )}
        </Field>
        <div className="grid gap-5 sm:grid-cols-2">
          <Field label="Due date (optional)" error={errors.dueDate?.message}>{(props) => <input {...props} {...form.register('dueDate')} type="date" className={inputStyle} />}</Field>
          <Field label="Planned hours (optional)" error={errors.plannedHours?.message}>{(props) => <input {...props} {...form.register('plannedHours')} inputMode="decimal" autoComplete="off" className={inputStyle} />}</Field>
        </div>
        <div>
          <Checkbox label="Share with customer" {...form.register('shared')} />
          <p className="small text-muted">They see the name, due date and status. They never see the person or the hours of a task.</p>
        </div>
        <ErrorNote error={save.error ?? remove.error} />
        <div className="flex flex-wrap gap-3">
          <Button type="submit" pending={save.isPending}>{task ? 'Save changes' : 'Add task'}</Button>
          <Button variant="second" onClick={onClose}>Cancel</Button>
          {task && <Button variant="danger" className="sm:ml-auto" pending={remove.isPending} onClick={() => remove.mutate(task.id)}>Remove task</Button>}
        </div>
      </form>
    </Dialog>
  )
}
