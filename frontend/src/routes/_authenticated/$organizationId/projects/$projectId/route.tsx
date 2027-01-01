import { createFileRoute, Outlet } from '@tanstack/react-router'
import { PageError } from '@/components/common/not-available'
import { projectQuery } from '@/features/projects'
import { ProjectHeader } from '@/features/projects/components/ProjectHeader'

export const Route = createFileRoute('/_authenticated/$organizationId/projects/$projectId')({
  loader: ({ context, params }) => context.queryClient.fetchQuery(projectQuery(params.organizationId, params.projectId)),
  errorComponent: PageError,
  component: function Project() {
    return <><ProjectHeader {...Route.useParams()} /><Outlet /></>
  },
})
