import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { organizationQuery } from '@/features/organizations'
import { tasksQuery } from '@/features/tasks'
import { HoursBar, projectTimeQuery, TimeCards } from '@/features/time'
import { changeNumber, formatHours } from '@/lib/utils'
import { seesAllHours } from '@/types/role'

/** What is left of the time, a warning when it runs out, and where it went. */
export function ProjectTimeSection({ organizationId, projectId }: { organizationId: string; projectId: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: time } = useSuspenseQuery(projectTimeQuery(organizationId, projectId))
  const { data: tasks } = useSuspenseQuery(tasksQuery(organizationId, projectId))
  const seesHours = seesAllHours(organization.role)
  const warning = time.level === 'over' ? `${formatHours(time.hoursOver ?? 0)} more than agreed are used.` : time.level === 'full' ? 'All agreed hours are used.' : time.level === 'low' ? `${formatHours(time.hoursLeft ?? 0)} of ${time.plannedHours} are left.` : undefined
  return (
    <div className="mb-8 grid gap-6 empty:hidden">
      {warning && (
        <section aria-label="Time warning" className="flex flex-wrap items-center justify-between gap-4 rounded-[18px] bg-waitbg p-6 text-wait">
          <div>
            <h2 className="font-bold">{time.level === 'low' ? 'This project is running low on hours' : 'This project has no agreed hours left'}</h2>
            <p>{warning} Check if some of the work was outside the agreed scope.</p>
          </div>
          <Button asChild variant="second"><Link to="/$organizationId/projects/$projectId/check-scope" params={{ organizationId, projectId }}>Check for extra work</Link></Button>
        </section>
      )}
      <TimeCards time={time} />
      {seesHours && (tasks.length > 0 || time.extraWork.length > 0) && (
        <section aria-labelledby="time-used">
          <h2 id="time-used" className="h2 mb-3">Where did the time go?</h2>
          <Card className="grid gap-6">
            {tasks.length > 0 && (
              <div className="grid gap-4">
                <h3 className="font-semibold">Agreed work</h3>
                {tasks.map((task) => <HoursBar key={task.id} name={task.title} used={task.usedHours ?? 0} planned={task.plannedHours} />)}
              </div>
            )}
            {time.extraWork.length > 0 && (
              <div className="grid gap-4">
                <h3 className="font-semibold">Extra work, counted separately</h3>
                {time.extraWork.map((work) => (
                  <HoursBar key={work.requestId} used={work.usedHours} planned={work.plannedHours}
                    name={<Link to="/$organizationId/requests/$requestId" params={{ organizationId, requestId: work.requestId }} className="link">{changeNumber(work.number)}, {work.title}</Link>} />
                ))}
              </div>
            )}
          </Card>
        </section>
      )}
    </div>
  )
}
