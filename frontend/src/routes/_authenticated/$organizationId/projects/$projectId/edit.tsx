import { useSuspenseQuery } from '@tanstack/react-query'
import { createFileRoute, notFound } from '@tanstack/react-router'
import { NotAvailable } from '@/components/common/not-available'
import { projectQuery } from '@/features/projects'
import { ProjectFormPage } from '@/features/projects/pages/ProjectFormPage'
import { canManageProjects } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/projects/$projectId/edit')({
  beforeLoad: ({ context }) => {
    if (!canManageProjects(context.organization.role)) throw notFound()
  },
  notFoundComponent: NotAvailable,
  component: function EditProject() {
    const { organizationId, projectId } = Route.useParams()
    const { data: project } = useSuspenseQuery(projectQuery(organizationId, projectId))
    return <ProjectFormPage organizationId={organizationId} project={project} />
  },
})
