import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { LetterTile } from '@/components/common/avatar'
import { EmptyState, PageTitle } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Field, inputStyle } from '@/components/ui/field'
import { formatDate } from '@/lib/utils'
import { projectsQuery } from '../queries/project.queries'

interface Props {
  /** Owners and admins. Nobody adds them to projects, so an empty list means the organization has none. */
  seesAll: boolean
  canAdd: boolean
  organizationId: string
  customer: string | undefined
  onCustomer: (customer: string | undefined) => void
}

export function ProjectsPage({ seesAll, canAdd, organizationId, customer, onCustomer }: Props) {
  const { data: projects } = useSuspenseQuery(projectsQuery(organizationId))
  const customers = [...new Set(projects.map((project) => project.customerName))].sort()
  const shown = customer ? projects.filter((project) => project.customerName === customer) : projects

  const add = <Button asChild><Link to="/$organizationId/projects/new" params={{ organizationId }}>Add project</Link></Button>

  return (
    <>
      <PageTitle title="Projects" text={`Projects you can open: ${projects.length}`} action={canAdd && projects.length > 0 && add} />
      {projects.length === 0 ? (
        <EmptyState title="You have no projects yet" text={seesAll ? 'Your organization is ready. Add a customer, then create a project for it.' : canAdd ? 'Create a project, or ask to be added to one.' : 'A manager needs to add you to a project. After that, it appears here.'} action={canAdd && <div className="mt-3">{add}</div>} />
      ) : (
        <>
          <div className="mb-8 max-w-[260px]">
            <Field label="Customer">
              {(props) => (
                <select {...props} className={inputStyle} value={customer ?? ''} onChange={(event) => onCustomer(event.target.value || undefined)}>
                  <option value="">All customers</option>
                  {customers.map((name) => <option key={name}>{name}</option>)}
                </select>
              )}
            </Field>
          </div>
          <ul className="grid grid-cols-[repeat(auto-fill,minmax(min(100%,300px),1fr))] gap-5">
            {shown.map((project) => (
              <li key={project.id}>
                <Link to="/$organizationId/projects/$projectId" params={{ organizationId, projectId: project.id }} className="grid h-full gap-4 rounded-[18px] border border-line bg-surface p-6 hover:border-act">
                  <LetterTile name={project.name} />
                  <span>
                    <span className="h2 block">{project.name}</span>
                    <span className="small block text-muted">{project.customerName}</span>
                  </span>
                  <span className="small text-muted">{project.dueDate ? `Due ${formatDate(project.dueDate)}` : 'No due date'}</span>
                </Link>
              </li>
            ))}
          </ul>
          {shown.length === 0 && <EmptyState title="No projects for this customer" text="Choose another customer to see more." />}
        </>
      )}
    </>
  )
}
