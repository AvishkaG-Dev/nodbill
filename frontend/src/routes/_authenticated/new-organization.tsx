import { createFileRoute } from '@tanstack/react-router'
import { NewOrganizationPage } from '@/features/organizations/pages/NewOrganizationPage'

export const Route = createFileRoute('/_authenticated/new-organization')({ component: NewOrganizationPage })
