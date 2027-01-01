import { createFileRoute, notFound } from '@tanstack/react-router'
import { z } from 'zod'
import { NotAvailable } from '@/components/common/not-available'
import { ProjectFormPage } from '@/features/projects/pages/ProjectFormPage'
import { canManageProjects } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/projects/new')({
  validateSearch: z.object({ customerId: z.string().optional().catch(undefined) }),
  beforeLoad: ({ context }) => {
    if (!canManageProjects(context.organization.role)) throw notFound()
  },
  notFoundComponent: NotAvailable,
  component: function NewProject() {
    return <ProjectFormPage organizationId={Route.useParams().organizationId} customerId={Route.useSearch().customerId} />
  },
})
