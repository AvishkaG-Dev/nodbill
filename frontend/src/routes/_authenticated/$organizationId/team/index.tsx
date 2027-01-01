import { createFileRoute, notFound } from '@tanstack/react-router'
import { NotAvailable, PageError } from '@/components/common/not-available'
import { TeamPage } from '@/features/team/pages/TeamPage'
import { seesAllProjects } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/team/')({
  beforeLoad: ({ context }) => {
    if (!seesAllProjects(context.organization.role)) throw notFound()
  },
  notFoundComponent: NotAvailable,
  errorComponent: PageError,
  component: function Team() {
    return <TeamPage organizationId={Route.useParams().organizationId} />
  },
})
