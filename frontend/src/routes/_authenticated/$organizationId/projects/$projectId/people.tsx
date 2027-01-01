import { createFileRoute } from '@tanstack/react-router'
import { projectPeopleQuery } from '@/features/projects'
import { ProjectPeoplePage } from '@/features/projects/pages/ProjectPeoplePage'

export const Route = createFileRoute('/_authenticated/$organizationId/projects/$projectId/people')({
  loader: ({ context, params }) => context.queryClient.fetchQuery(projectPeopleQuery(params.organizationId, params.projectId)),
  component: function People() {
    return <ProjectPeoplePage {...Route.useParams()} />
  },
})
