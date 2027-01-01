import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Card } from '@/components/ui/card'
import { projectHoursQuery } from '../queries/time.queries'
import { HoursBar, LevelLabel } from './HoursBar'

/** The fullest projects first. Only for people who see all hours. */
export function HoursByProject({ organizationId }: { organizationId: string }) {
  const { data: projects } = useSuspenseQuery(projectHoursQuery(organizationId))
  if (projects.length === 0) return null
  return (
    <section aria-labelledby="hours-by-project" className="mt-10">
      <div className="mb-3 flex flex-wrap items-baseline justify-between gap-3">
        <h2 id="hours-by-project" className="h2">Which projects are running out of time?</h2>
        <span className="small text-muted">Agreed hours only</span>
      </div>
      <Card>
        <ul className="grid gap-5">
          {projects.slice(0, 8).map((project) => (
            <li key={project.projectId}>
              <HoursBar used={project.usedHours} planned={project.plannedHours} name={
                <><Link to="/$organizationId/projects/$projectId" params={{ organizationId, projectId: project.projectId }} className="link font-semibold">{project.projectName}</Link> <span className="small text-muted">{project.customerName}</span></>
              }>
                <div className="mt-1.5 empty:hidden"><LevelLabel level={project.level} /></div>
              </HoursBar>
            </li>
          ))}
        </ul>
        {projects.length > 8 && <p className="small mt-4 text-muted">And {projects.length - 8} more projects with fewer hours used.</p>}
      </Card>
    </section>
  )
}
