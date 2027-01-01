import { createFileRoute, redirect } from '@tanstack/react-router'

/** Becomes the project overview once there is something to show on it. */
export const Route = createFileRoute('/_authenticated/$organizationId/projects/$projectId/')({
  beforeLoad: ({ params }) => {
    throw redirect({ to: '/$organizationId/projects/$projectId/people', params, replace: true })
  },
})
