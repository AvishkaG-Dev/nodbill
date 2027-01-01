import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { startOfWeek } from 'date-fns'
import { PageTitle } from '@/components/common/states'
import { Card } from '@/components/ui/card'
import { organizationQuery } from '@/features/organizations'
import { RequestStatusLabel, requestsQuery } from '@/features/requests'
import { AddHoursButton, EntryTable, myEntriesQuery } from '@/features/time'
import { changeNumber, formatHours } from '@/lib/utils'
import { TaskTable } from '../components/TaskTable'
import { tasksQuery } from '../queries/task.queries'

/** What one person has to do now, in all of their projects. */
export function MyWorkPage({ organizationId }: { organizationId: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: tasks } = useSuspenseQuery(tasksQuery(organizationId))
  const { data: requests } = useSuspenseQuery(requestsQuery(organizationId))
  const { data: entries } = useSuspenseQuery(myEntriesQuery(organizationId))
  const mine = tasks.filter((task) => task.mine && task.status !== 'done')
  const extra = requests.filter((request) => request.status === 'approved' || request.status === 'inProgress')
  const monday = startOfWeek(new Date(), { weekStartsOn: 1 })
  // The time makes the browser read it as a day here, not in UTC.
  const thisWeek = entries.filter((entry) => new Date(`${entry.date}T00:00`) >= monday).reduce((sum, entry) => sum + entry.hours, 0)
  return (
    <>
      <PageTitle title="My work" text={`${formatHours(Math.round(thisWeek * 100) / 100)} this week`} />
      <h2 className="h2 mb-3">My open tasks</h2>
      {mine.length === 0 ? <p className="text-muted">You have no open tasks.</p> : <TaskTable organization={organization} tasks={mine} showProject />}
      <h2 className="h2 mt-10 mb-3">Extra work to do</h2>
      {extra.length === 0 ? <p className="text-muted">Work appears here when a customer approves it.</p> : (
        <ul className="grid gap-4">
          {extra.map((request) => (
            <li key={request.id}>
              <Card className="flex flex-wrap items-center justify-between gap-4 p-5">
                <div className="min-w-0">
                  <Link to="/$organizationId/requests/$requestId" params={{ organizationId, requestId: request.id }} className="link font-semibold wrap-anywhere">{request.number !== null && `${changeNumber(request.number)}, `}{request.title}</Link>
                  <p className="small text-muted wrap-anywhere">{request.customerName}, {request.projectName}</p>
                </div>
                <div className="flex flex-wrap items-center gap-4">
                  <RequestStatusLabel request={request} />
                  {request.status === 'inProgress' && <AddHoursButton organization={organization} work={{ requestId: request.id, title: request.title }} />}
                </div>
              </Card>
            </li>
          ))}
        </ul>
      )}
      <h2 className="h2 mt-10 mb-3">My hours</h2>
      {entries.length === 0 ? <p className="text-muted">You have not added hours yet.</p> : <EntryTable organizationId={organizationId} label="My hours" entries={entries} show="project" />}
    </>
  )
}
