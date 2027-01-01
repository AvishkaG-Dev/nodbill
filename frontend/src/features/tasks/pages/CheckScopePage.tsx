import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { organizationQuery } from '@/features/organizations'
import { projectQuery } from '@/features/projects'
import { NewRequestButton } from '@/features/requests'
import { HoursBar } from '@/features/time'
import { tasksQuery } from '../queries/task.queries'

/** A person decides what was extra work. Nodbill never turns an overrun into a price. */
export function CheckScopePage({ organizationId, projectId }: { organizationId: string; projectId: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: project } = useSuspenseQuery(projectQuery(organizationId, projectId))
  const { data: tasks } = useSuspenseQuery(tasksQuery(organizationId, projectId))
  return (
    <div className="max-w-[680px]">
      <h2 className="h2">Was any of this outside the agreed scope?</h2>
      <p className="mt-1">Look at the work so far. If the customer asked for something extra, record a request and send a quote. Time that belongs to the agreed scope cannot be billed as extra work.</p>
      <h3 className="mt-6 mb-2 font-semibold">Agreed scope</h3>
      <Card><p className="whitespace-pre-line wrap-anywhere">{project.agreedScope || 'Nothing written yet.'}</p></Card>
      <h3 className="mt-6 mb-2 font-semibold">Work so far</h3>
      <Card>
        {tasks.length === 0 ? <p className="text-muted">No tasks yet.</p> : (
          <ul className="grid gap-4">
            {tasks.map((task) => (
              <li key={task.id}><HoursBar name={<><span className="font-semibold">{task.title}</span> <span className="small text-muted">{task.assignee}</span></>} used={task.usedHours ?? 0} planned={task.plannedHours} /></li>
            ))}
          </ul>
        )}
      </Card>
      <div className="mt-6 flex flex-wrap gap-3">
        <NewRequestButton organization={organization} projectId={projectId} />
        <Button asChild variant="second"><Link to="/$organizationId/projects/$projectId" params={{ organizationId, projectId }}>All of it was agreed work</Link></Button>
      </div>
    </div>
  )
}
