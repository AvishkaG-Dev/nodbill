import { createFileRoute, notFound } from '@tanstack/react-router'
import { NotAvailable, PageError } from '@/components/common/not-available'
import { canManageProjects } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/customers')({
  beforeLoad: ({ context }) => {
    if (!canManageProjects(context.organization.role)) throw notFound()
  },
  notFoundComponent: NotAvailable,
  errorComponent: PageError,
})
