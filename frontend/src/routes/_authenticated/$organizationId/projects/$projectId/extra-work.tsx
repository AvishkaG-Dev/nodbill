import { createFileRoute } from '@tanstack/react-router'
import { ProjectRequestsPage } from '@/features/requests/pages/ProjectRequestsPage'

export const Route = createFileRoute('/_authenticated/$organizationId/projects/$projectId/extra-work')({
  component: function ExtraWork() {
    return <ProjectRequestsPage {...Route.useParams()} />
  },
})
