import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { formatDate, formatMoney } from '@/lib/utils'
import { ProjectTimeSection } from '../components/ProjectTimeSection'
import { projectQuery } from '../queries/project.queries'

export function ProjectOverviewPage({ organizationId, projectId }: { organizationId: string; projectId: string }) {
  const { data: project } = useSuspenseQuery(projectQuery(organizationId, projectId))
  const facts: [string, string][] = [
    ['Start date', project.startDate ? formatDate(project.startDate) : 'Not set'],
    ['Due date', project.dueDate ? formatDate(project.dueDate) : 'Not set'],
    ['Planned hours', project.plannedHours === null ? 'Not set' : `${project.plannedHours} hours`],
  ]
  // Only people who may see prices receive a rate.
  if (project.hourlyRate !== null) {
    facts.push(['Agreed price', project.agreedPrice === null ? 'Not set' : formatMoney(project.agreedPrice, project.currency)])
    const extras = project.approvedExtras ?? 0
    facts.push(['Approved extra work', formatMoney(extras, project.currency)])
    if (project.agreedPrice !== null && extras > 0) facts.push(['Agreed price and extra work', formatMoney(project.agreedPrice + extras, project.currency)])
    facts.push(['Hourly rate', formatMoney(project.hourlyRate, project.currency)])
    facts.push(['Hours shared with customer', project.shareHours ? 'Yes' : 'No'])
  }
  return (
    <>
      <ProjectTimeSection organizationId={organizationId} projectId={projectId} />
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
        <h2 className="h2">Details</h2>
        {project.canChange && <Button asChild variant="second" size="small"><Link to="/$organizationId/projects/$projectId/edit" params={{ organizationId, projectId }}>Change details</Link></Button>}
      </div>
      <Card>
        <dl className="grid gap-5 sm:grid-cols-3">
          {facts.map(([name, value]) => <div key={name}><dt className="small text-muted">{name}</dt><dd className="font-semibold">{value}</dd></div>)}
        </dl>
      </Card>
      <h2 className="h2 mt-8 mb-3">Agreed scope</h2>
      <Card><p className="whitespace-pre-line wrap-anywhere">{project.agreedScope || 'Nothing written yet.'}</p></Card>
    </>
  )
}
