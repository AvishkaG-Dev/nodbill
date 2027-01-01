import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { LetterTile } from '@/components/common/avatar'
import { EmptyState, PageTitle } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { meQuery, organizationQuery } from '@/features/organizations'
import { projectsQuery } from '@/features/projects'
import { NewRequestButton, RequestTable, requestsQuery } from '@/features/requests'
import { formatDate, formatMoney } from '@/lib/utils'
import { canDecide } from '@/types/role'

export function CustomerHomePage({ organizationId }: { organizationId: string }) {
  const { data: me } = useSuspenseQuery(meQuery)
  const { data: agency } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: projects } = useSuspenseQuery(projectsQuery(organizationId))
  const { data: requests } = useSuspenseQuery(requestsQuery(organizationId))
  const waiting = requests.filter((request) => request.status === 'awaitingDecision')
  return (
    <>
      <PageTitle title={`Hello, ${me.name.split(' ')[0]}`} text={`${agency.customerName}, with ${agency.name}`} action={projects.length > 0 && <NewRequestButton organization={agency} />} />
      {waiting.length > 0 && (
        <section aria-labelledby="waiting" className="mb-10">
          <h2 id="waiting" className="h2 mb-3">{canDecide(agency.role) ? 'Waiting for your decision' : 'Waiting for a decision'}</h2>
          <ul className="grid gap-4">
            {waiting.map((request) => (
              <li key={request.id}>
                <Card className="flex flex-wrap items-center justify-between gap-4 p-5">
                  <div className="min-w-0">
                    <h3 className="font-bold wrap-anywhere">{request.title}</h3>
                    <p className="small text-muted wrap-anywhere">{request.projectName}{request.amount !== null && `, ${formatMoney(request.amount, request.currency ?? '')}`}</p>
                  </div>
                  <Button asChild><Link to="/$organizationId/requests/$requestId" params={{ organizationId, requestId: request.id }} aria-label={`Read the quote for ${request.title}`}>Read the quote</Link></Button>
                </Card>
              </li>
            ))}
          </ul>
        </section>
      )}
      <h2 className="h2 mb-3">Your projects</h2>
      {projects.length === 0 ? (
        <EmptyState title="No projects yet" text={`${agency.name} needs to add you to a project. After that, it appears here.`} />
      ) : (
        <ul className="grid gap-4">
          {projects.map((project) => (
            <li key={project.id}>
              <Card className="flex items-center gap-4 p-5">
                <LetterTile name={project.name} />
                <div>
                  <h3><Link to="/$organizationId/portal/projects/$projectId" params={{ organizationId, projectId: project.id }} className="link font-bold wrap-anywhere">{project.name}</Link></h3>
                  <p className="small text-muted">{project.dueDate ? `Due ${formatDate(project.dueDate)}` : 'No due date'}</p>
                </div>
              </Card>
            </li>
          ))}
        </ul>
      )}
      {requests.length > 0 && (
        <>
          <h2 className="h2 mt-10 mb-3">Recent requests</h2>
          <RequestTable organizationId={organizationId} requests={requests.slice(0, 5)} show="project" />
        </>
      )}
    </>
  )
}
