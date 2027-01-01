import { createFileRoute } from '@tanstack/react-router'
import { z } from 'zod'
import { AcceptInvitationPage } from '@/features/organizations/pages/AcceptInvitationPage'

export const Route = createFileRoute('/_public/accept-invitation')({
  validateSearch: z.object({ join: z.boolean().optional().catch(undefined) }),
  component: function AcceptInvitation() {
    return <AcceptInvitationPage join={Route.useSearch().join ?? false} />
  },
})
