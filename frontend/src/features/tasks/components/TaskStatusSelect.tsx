import { useMutation, useQueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'
import { inputStyle } from '@/components/ui/field'
import { workKey } from '@/features/time'
import { toApiError } from '@/lib/api/client'
import { moveTask } from '../api/tasks.api'
import { taskStatusNames, type Task, type TaskStatus } from '../types/task.types'

export function TaskStatusSelect({ organizationId, task }: { organizationId: string; task: Task }) {
  const client = useQueryClient()
  const move = useMutation({
    mutationFn: (status: TaskStatus) => moveTask(organizationId, task.id, status),
    onError: (error) => toast.error(toApiError(error).message),
    onSettled: () => client.invalidateQueries({ queryKey: workKey(organizationId) }),
  })
  return (
    <select aria-label={`Status of ${task.title}`} className={`${inputStyle} min-h-11 max-w-[150px]`} disabled={move.isPending} value={move.isPending ? move.variables : task.status}
      onChange={(event) => move.mutate(event.target.value as TaskStatus)}>
      {Object.entries(taskStatusNames).map(([status, name]) => <option key={status} value={status}>{name}</option>)}
    </select>
  )
}
