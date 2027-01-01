import { createFileRoute } from '@tanstack/react-router'
import { AcceptInvitationPage } from '@/features/organizations/pages/AcceptInvitationPage'

export const Route = createFileRoute('/_public/accept-invitation')({ component: AcceptInvitationPage })
