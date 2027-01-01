import { createFileRoute, redirect } from '@tanstack/react-router'
import { PageError } from '@/components/common/not-available'
import { isCustomer } from '@/types/role'

/** Agency side. Customers have their own pages under /portal. */
export const Route = createFileRoute('/_authenticated/$organizationId/projects')({
  errorComponent: PageError,
  beforeLoad: ({ context, params }) => {
    if (isCustomer(context.organization.role)) throw redirect({ to: '/$organizationId/portal', params })
  },
})
