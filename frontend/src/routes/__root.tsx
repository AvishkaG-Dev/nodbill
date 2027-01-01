import type { QueryClient } from '@tanstack/react-query'
import { createRootRouteWithContext, Outlet } from '@tanstack/react-router'
import { NotAvailableAlone, PageErrorAlone } from '@/components/common/not-available'
import type { AuthClient } from '@/lib/auth/auth-client'

export const Route = createRootRouteWithContext<{ queryClient: QueryClient; auth: AuthClient }>()({
  component: Outlet,
  notFoundComponent: NotAvailableAlone,
  errorComponent: PageErrorAlone,
})
