import { createFileRoute, notFound } from '@tanstack/react-router'
import { NotAvailable, PageError } from '@/components/common/not-available'
import { MyWorkPage } from '@/features/tasks/pages/MyWorkPage'
import { canDoWork } from '@/types/role'

export const Route = createFileRoute('/_authenticated/$organizationId/my-work/')({
  beforeLoad: ({ context }) => {
    if (!canDoWork(context.organization.role)) throw notFound()
  },
  notFoundComponent: NotAvailable,
  errorComponent: PageError,
  component: function Page() {
    return <MyWorkPage {...Route.useParams()} />
  },
})
