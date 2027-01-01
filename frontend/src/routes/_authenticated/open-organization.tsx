import { createFileRoute, notFound, redirect } from '@tanstack/react-router'
import { z } from 'zod'
import { enterWorkspace } from '@/features/organizations'

/** The only way into another agency. It clears the previous one first. */
export const Route = createFileRoute('/_authenticated/open-organization')({
  validateSearch: z.object({ to: z.string(), path: z.string().optional() }),
  beforeLoad: async ({ context, search }) => {
    if (!context.me.organizations.some((organization) => organization.id === search.to)) throw notFound()
    await enterWorkspace(context.queryClient, search.to)
    throw redirect({ href: search.path?.startsWith(`/${search.to}/`) ? search.path : `/${search.to}` })
  },
})
