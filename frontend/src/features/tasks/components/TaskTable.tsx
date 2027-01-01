import { useState } from 'react'
import { PeopleTable } from '@/components/common/people-table'
import { StatusLabel } from '@/components/common/status-label'
import type { Organization } from '@/features/organizations'
import { AddHoursButton } from '@/features/time'
import { formatDate, formatHours } from '@/lib/utils'
import { canDoWork, canManageProjects, isCustomer, seesAllHours } from '@/types/role'
import { taskStatusNames, type Task } from '../types/task.types'
import { TaskDialog } from './TaskDialog'
import { TaskStatusSelect } from './TaskStatusSelect'

const tones = { toDo: 'quiet', inProgress: 'info', done: 'ok' } as const
const hoursOf = ({ usedHours, plannedHours }: Task) =>
  usedHours === null ? (plannedHours === null ? 'Not planned' : `${formatHours(plannedHours)} planned`) : plannedHours === null ? formatHours(usedHours) : `${usedHours} of ${plannedHours}`

/** Shows each level only what it may see and do. */
export function TaskTable({ organization, tasks, showProject = false }: { organization: Organization; tasks: Task[]; showProject?: boolean }) {
  const [changing, setChanging] = useState<Task>()
  const { role } = organization
  const [fromCustomer, manages, works] = [isCustomer(role), canManageProjects(role), canDoWork(role)]
  return (
    <>
      <PeopleTable label="Tasks" rows={tasks} rowKey={(task) => task.id} columns={[
        { title: 'Task', cell: (task) => (
          <span className="wrap-anywhere">
            {manages ? <button type="button" aria-label={`Change ${task.title}`} className="link text-left font-semibold" onClick={() => setChanging(task)}>{task.title}</button> : <span className="font-semibold">{task.title}</span>}
            {showProject && <span className="small block text-muted">{task.projectName}</span>}
          </span>
        ) },
        ...(fromCustomer || showProject ? [] : [{ title: 'Person', cell: (task: Task) => <span className="wrap-anywhere">{task.assignee ?? 'Nobody yet'}</span> }]),
        { title: 'Due', cell: (task) => (task.dueDate ? formatDate(task.dueDate) : 'Not set') },
        { title: 'Status', cell: (task) => (works ? <TaskStatusSelect organizationId={organization.id} task={task} /> : <StatusLabel tone={tones[task.status]}>{taskStatusNames[task.status]}</StatusLabel>) },
        ...(fromCustomer ? [] : [{ title: seesAllHours(role) ? 'Hours used' : works ? 'My hours' : 'Hours', cell: hoursOf }]),
        ...(fromCustomer || showProject ? [] : [{ title: 'Who can see it', cell: (task: Task) => <span className="small">{task.shared ? 'Shared with customer' : 'Team only'}</span> }]),
        ...(works ? [{ title: 'Add hours', hiddenTitle: true, cell: (task: Task) => <AddHoursButton organization={organization} work={{ taskId: task.id, title: task.title }} /> }] : []),
      ]} />
      {changing && <TaskDialog organization={organization} projectId={changing.projectId} task={changing} onClose={() => setChanging(undefined)} />}
    </>
  )
}
