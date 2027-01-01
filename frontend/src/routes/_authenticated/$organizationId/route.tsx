import { createFileRoute, notFound, Outlet, redirect } from '@tanstack/react-router'
import { Suspense } from 'react'
import { NotAvailableAlone, PageErrorAlone } from '@/components/common/not-available'
import { Loading } from '@/components/common/states'
import { currentWorkspace, enterWorkspace, organizationQuery, WorkspaceShell } from '@/features/organizations'

export const Route = createFileRoute('/_authenticated/$organizationId')({
  beforeLoad: async ({ context, params, location }) => {
    const { organizations } = context.me
    if (!organizations.some((organization) => organization.id === params.organizationId)) throw notFound()
    const current = currentWorkspace()
    // A link from an email or a bookmark must not change the agency silently.
    if (current && current !== params.organizationId && organizations.some((organization) => organization.id === current)) {
      throw redirect({ to: '/other-organization', search: { to: params.organizationId, path: location.href } })
    }
    await enterWorkspace(context.queryClient, params.organizationId)
    return { organization: await context.queryClient.fetchQuery(organizationQuery(params.organizationId)) }
  },
  notFoundComponent: NotAvailableAlone,
  errorComponent: PageErrorAlone,
  component: function Workspace() {
    return (
      <WorkspaceShell organizationId={Route.useParams().organizationId}>
        <Suspense fallback={<Loading />}><Outlet /></Suspense>
      </WorkspaceShell>
    )
  },
})
