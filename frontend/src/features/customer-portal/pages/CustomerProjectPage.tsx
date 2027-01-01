import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { PageTitle } from '@/components/common/states'
import { Card } from '@/components/ui/card'
import { organizationQuery } from '@/features/organizations'
import { projectQuery } from '@/features/projects'
import { NewRequestButton, RequestTable, requestsQuery } from '@/features/requests'
import { TaskTable, tasksQuery } from '@/features/tasks'
import { projectTimeQuery, TimeCards } from '@/features/time'
import { formatMoney } from '@/lib/utils'

/** A project as its customer sees it: progress, cost and what was shared. */
export function CustomerProjectPage({ organizationId, projectId }: { organizationId: string; projectId: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: project } = useSuspenseQuery(projectQuery(organizationId, projectId))
  const { data: time } = useSuspenseQuery(projectTimeQuery(organizationId, projectId))
  const { data: tasks } = useSuspenseQuery(tasksQuery(organizationId, projectId))
  const { data: requests } = useSuspenseQuery(requestsQuery(organizationId, projectId))
  const extras = project.approvedExtras ?? 0
  const costs: [string, number][] = [['Agreed price', project.agreedPrice ?? 0], ['Approved extra work', extras]]
  return (
    <>
      <Link to="/$organizationId/portal" params={{ organizationId }} className="link small">Home</Link>
      <div className="mt-2"><PageTitle title={project.name} text={`With ${organization.name}`} action={<NewRequestButton organization={organization} projectId={projectId} />} /></div>
      {(time.workingDaysLeft !== null || time.hoursLeft !== null) && <h2 className="h2 mb-3">Where are we now?</h2>}
      <TimeCards time={time} />
      {project.agreedPrice !== null && (
        <section aria-labelledby="cost" className="mt-8">
          <h2 id="cost" className="h2 mb-3">What is the full cost?</h2>
          <Card>
            <dl className="grid gap-3">
              {costs.map(([name, amount]) => <div key={name} className="flex justify-between gap-4"><dt className="text-muted">{name}</dt><dd>{formatMoney(amount, project.currency)}</dd></div>)}
              <div className="flex items-baseline justify-between gap-4 border-t border-line pt-3"><dt className="font-semibold">Full cost</dt><dd className="h2">{formatMoney(project.agreedPrice + extras, project.currency)}</dd></div>
            </dl>
            <p className="small mt-3 text-muted">A quote counts only after you approve it.</p>
          </Card>
        </section>
      )}
      <h2 className="h2 mt-8 mb-3">Tasks</h2>
      {tasks.length === 0 ? <p className="text-muted">{organization.name} has not shared tasks yet.</p> : (
        <>
          <p className="small mb-3 text-muted">{tasks.filter((task) => task.status === 'done').length} of {tasks.length} done. Included in the agreed price.</p>
          <TaskTable organization={organization} tasks={tasks} />
        </>
      )}
      <h2 className="h2 mt-8 mb-3">Extra work</h2>
      {requests.length === 0 ? <p className="text-muted">You have not asked for extra work on this project.</p> : <RequestTable organizationId={organizationId} requests={requests} />}
      {project.agreedScope && <><h2 className="h2 mt-8 mb-3">Agreed scope</h2><Card><p className="whitespace-pre-line wrap-anywhere">{project.agreedScope}</p></Card></>}
    </>
  )
}
