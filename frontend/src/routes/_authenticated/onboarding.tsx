import { createFileRoute, redirect } from '@tanstack/react-router'
import { joinOnlyInvitation } from '@/features/organizations'
import { NoOrganizationPage } from '@/features/organizations/pages/NoOrganizationPage'

export const Route = createFileRoute('/_authenticated/onboarding')({
  beforeLoad: async ({ context, cause }) => {
    if (context.me.organizations.length > 0) throw redirect({ to: '/select-organization' })
    // A new person with one invitation goes straight in. With several, or if joining fails, the page shows them.
    if (cause === 'preload') return
    const organizationId = await joinOnlyInvitation(context.queryClient)
    if (organizationId) throw redirect({ to: '/open-organization', search: { to: organizationId } })
  },
  component: function Onboarding() {
    const { name, email } = Route.useRouteContext().me
    return <NoOrganizationPage name={name} email={email} />
  },
})
