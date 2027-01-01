import { createFileRoute, redirect } from '@tanstack/react-router'
import { z } from 'zod'
import { LoginPage } from '@/features/auth/pages/LoginPage'
import { safePath } from '@/lib/utils'

export const Route = createFileRoute('/_public/login')({
  validateSearch: z.object({ returnTo: z.string().optional().catch(undefined) }),
  beforeLoad: ({ context, search }) => {
    if (context.auth.isSignedIn()) throw redirect({ href: safePath(search.returnTo) ?? '/select-organization' })
  },
  component: function Login() {
    return <LoginPage returnTo={safePath(Route.useSearch().returnTo)} />
  },
})
