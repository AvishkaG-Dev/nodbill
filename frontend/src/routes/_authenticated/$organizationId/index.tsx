import { createFileRoute, redirect } from '@tanstack/react-router'
import { isCustomer } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/')({
  beforeLoad: ({ context, params }) => {
    throw redirect({ to: isCustomer(context.organization.role) ? '/$organizationId/portal' : '/$organizationId/projects', params })
  },
})
