import { createFileRoute, redirect } from '@tanstack/react-router'
import { myInvitationsQuery } from '@/features/organizations'
import { NoOrganizationPage } from '@/features/organizations/pages/NoOrganizationPage'

export const Route = createFileRoute('/_authenticated/onboarding')({
  beforeLoad: ({ context }) => {
    if (context.me.organizations.length > 0) throw redirect({ to: '/select-organization' })
  },
  // If this fails, the page still works and can check again.
  loader: ({ context }) => context.queryClient.prefetchQuery(myInvitationsQuery),
  component: function Onboarding() {
    const { name, email } = Route.useRouteContext().me
    return <NoOrganizationPage name={name} email={email} />
  },
})
