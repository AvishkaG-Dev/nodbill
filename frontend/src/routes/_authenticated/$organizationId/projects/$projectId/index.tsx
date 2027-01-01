import { createFileRoute } from '@tanstack/react-router'
import { ProjectOverviewPage } from '@/features/projects/pages/ProjectOverviewPage'

export const Route = createFileRoute('/_authenticated/$organizationId/projects/$projectId/')({
  component: function Overview() {
    return <ProjectOverviewPage {...Route.useParams()} />
  },
})
