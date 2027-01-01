import { createFileRoute, redirect } from '@tanstack/react-router'
import { z } from 'zod'
import { currentWorkspace, myInvitationsQuery } from '@/features/organizations'
import { ChooseOrganizationPage } from '@/features/organizations/pages/ChooseOrganizationPage'

export const Route = createFileRoute('/_authenticated/select-organization')({
  // "home" goes back to the agency already open, instead of asking again.
  validateSearch: z.object({ home: z.boolean().optional().catch(undefined) }),
  beforeLoad: async ({ context, search }) => {
    const { organizations } = context.me
    if (organizations.length === 0) throw redirect({ to: '/onboarding' })
    // Just signed in: show a waiting invitation before opening the usual organization.
    const justArrived = !search.home || !currentWorkspace()
    if (justArrived && (await context.queryClient.fetchQuery(myInvitationsQuery).catch(() => [])).length > 0) return
    const open = organizations.length === 1 ? organizations[0] : search.home ? organizations.find((organization) => organization.id === currentWorkspace()) : undefined
    if (open) throw redirect({ to: '/open-organization', search: { to: open.id } })
  },
  component: function SelectOrganization() {
    return <ChooseOrganizationPage organizations={Route.useRouteContext().me.organizations} />
  },
})
