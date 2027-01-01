import { createFileRoute, redirect } from '@tanstack/react-router'
import { NoOrganizationPage } from '@/features/organizations/pages/NoOrganizationPage'

export const Route = createFileRoute('/_authenticated/onboarding')({
  beforeLoad: ({ context }) => {
    if (context.me.organizations.length > 0) throw redirect({ to: '/select-organization' })
  },
  component: function Onboarding() {
    const { name, email } = Route.useRouteContext().me
    return <NoOrganizationPage name={name} email={email} />
  },
})
