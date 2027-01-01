import type { QueryClient } from '@tanstack/react-query'
import { createRouter } from '@tanstack/react-router'
import { Loading } from '@/components/common/states'
import type { AuthClient } from '@/lib/auth/auth-client'
import { routeTree } from './routeTree.gen'

export const createAppRouter = (context: { queryClient: QueryClient; auth: AuthClient }) =>
  // TanStack Query owns the cache, so the router keeps none of its own.
  createRouter({ routeTree, context, defaultPreloadStaleTime: 0, defaultPendingComponent: Loading, scrollRestoration: true })

declare module '@tanstack/react-router' {
  interface Register {
    router: ReturnType<typeof createAppRouter>
  }
}
