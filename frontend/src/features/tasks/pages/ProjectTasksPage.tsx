import { useSuspenseQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Button } from '@/components/ui/button'
import { organizationQuery, type Organization } from '@/features/organizations'
import { EntryTable, projectEntriesQuery } from '@/features/time'
import { canDoWork, canManageProjects, seesAllHours } from '@/types/role'
import { TaskDialog } from '../components/TaskDialog'
import { TaskTable } from '../components/TaskTable'
import { tasksQuery } from '../queries/task.queries'

/** The Tasks tab of a project, with the hours that this person may see. */
export function ProjectTasksPage({ organizationId, projectId }: { organizationId: string; projectId: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: tasks } = useSuspenseQuery(tasksQuery(organizationId, projectId))
  const [adding, setAdding] = useState(false)
  return (
    <>
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
        <h2 className="h2">Tasks</h2>
        {canManageProjects(organization.role) && <Button onClick={() => setAdding(true)}>Add task</Button>}
      </div>
      {tasks.length === 0 ? <p className="text-muted">No tasks yet.</p> : <TaskTable organization={organization} tasks={tasks} />}
      <p className="small mt-3 text-muted">Tasks are part of the agreed price. Extra work needs its own quote.</p>
      {canDoWork(organization.role) && <Hours organization={organization} projectId={projectId} />}
      {adding && <TaskDialog organization={organization} projectId={projectId} onClose={() => setAdding(false)} />}
    </>
  )
}

function Hours({ organization, projectId }: { organization: Organization; projectId: string }) {
  const { data: entries } = useSuspenseQuery(projectEntriesQuery(organization.id, projectId))
  const all = seesAllHours(organization.role)
  const title = all ? 'Hours' : 'My hours'
  return (
    <section aria-label={title} className="mt-10">
      <h2 className="h2 mb-3">{title}</h2>
      {entries.length === 0 ? <p className="text-muted">No hours yet.</p> : <EntryTable organizationId={organization.id} label={title} entries={entries} {...(all ? { show: 'person' as const } : {})} />}
    </section>
  )
}
