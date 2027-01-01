import { createFileRoute } from '@tanstack/react-router'
import { PageError } from '@/components/common/not-available'
import { ProjectTasksPage } from '@/features/tasks/pages/ProjectTasksPage'

export const Route = createFileRoute('/_authenticated/$organizationId/projects/$projectId/tasks')({
  errorComponent: PageError,
  component: function Page() {
    return <ProjectTasksPage {...Route.useParams()} />
  },
})
