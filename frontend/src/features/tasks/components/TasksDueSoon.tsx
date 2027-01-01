import { useSuspenseQuery } from '@tanstack/react-query'
import { addDays, format } from 'date-fns'
import type { Organization } from '@/features/organizations'
import { tasksQuery } from '../queries/task.queries'
import { TaskTable } from './TaskTable'

/** Open tasks of the next two weeks, and late ones. */
export function TasksDueSoon({ organization }: { organization: Organization }) {
  const { data: tasks } = useSuspenseQuery(tasksQuery(organization.id))
  const last = format(addDays(new Date(), 14), 'yyyy-MM-dd')
  const soon = tasks.filter((task) => task.status !== 'done' && task.dueDate !== null && task.dueDate <= last)
  if (soon.length === 0) return null
  return (
    <section aria-labelledby="due-soon" className="mt-10">
      <div className="mb-3 flex flex-wrap items-baseline justify-between gap-3">
        <h2 id="due-soon" className="h2">Tasks due soon</h2>
        <span className="small text-muted">Late, or in the next two weeks</span>
      </div>
      <TaskTable organization={organization} tasks={soon.slice(0, 8)} showProject />
      {soon.length > 8 && <p className="small mt-3 text-muted">And {soon.length - 8} more in the projects.</p>}
    </section>
  )
}
