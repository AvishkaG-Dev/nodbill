import { createFileRoute } from '@tanstack/react-router'
import { z } from 'zod'
import { projectsQuery } from '@/features/projects'
import { ProjectsPage } from '@/features/projects/pages/ProjectsPage'
import { seesAllProjects } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/projects/')({
  validateSearch: z.object({ customer: z.string().optional().catch(undefined) }),
  loader: ({ context, params }) => context.queryClient.ensureQueryData({ ...projectsQuery(params.organizationId), revalidateIfStale: true }),
  component: function Projects() {
    const navigate = Route.useNavigate()
    return <ProjectsPage seesAll={seesAllProjects(Route.useRouteContext().organization.role)} organizationId={Route.useParams().organizationId} customer={Route.useSearch().customer} onCustomer={(customer) => void navigate({ search: { customer }, replace: true })} />
  },
})
