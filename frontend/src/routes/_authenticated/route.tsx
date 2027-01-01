import { createFileRoute, redirect } from '@tanstack/react-router'
import { meQuery } from '@/features/organizations'

export const Route = createFileRoute('/_authenticated')({
  beforeLoad: async ({ context, location }) => {
    if (!context.auth.isSignedIn()) throw redirect({ to: '/login', search: { returnTo: location.href } })
    return { me: await context.queryClient.fetchQuery(meQuery) }
  },
})
