import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { formatDate } from '@/lib/utils'
import { projectQuery } from '../queries/project.queries'

export function ProjectHeader({ organizationId, projectId }: { organizationId: string; projectId: string }) {
  const { data: project } = useSuspenseQuery(projectQuery(organizationId, projectId))
  return (
    <>
      <Link to="/$organizationId/projects" params={{ organizationId }} className="link small">Projects</Link>
      <h1 className="h1 mt-2 wrap-anywhere">{project.name}</h1>
      <p className="small mt-1 text-muted">{project.customerName}{project.dueDate && `, due ${formatDate(project.dueDate)}`}</p>
      <nav aria-label="Project" className="mt-7 mb-8 flex gap-6 overflow-x-auto whitespace-nowrap border-b border-line">
        <Link to="/$organizationId/projects/$projectId" params={{ organizationId, projectId }} activeOptions={{ exact: true }} className="border-b-[3px] border-transparent py-2.5 font-semibold aria-[current=page]:border-act">Overview</Link>
        <Link to="/$organizationId/projects/$projectId/tasks" params={{ organizationId, projectId }} className="border-b-[3px] border-transparent py-2.5 font-semibold aria-[current=page]:border-act">Tasks</Link>
        <Link to="/$organizationId/projects/$projectId/extra-work" params={{ organizationId, projectId }} className="border-b-[3px] border-transparent py-2.5 font-semibold aria-[current=page]:border-act">Extra work</Link>
        <Link to="/$organizationId/projects/$projectId/people" params={{ organizationId, projectId }} className="border-b-[3px] border-transparent py-2.5 font-semibold aria-[current=page]:border-act">People</Link>
      </nav>
    </>
  )
}
