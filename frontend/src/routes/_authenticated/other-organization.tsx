import { createFileRoute, redirect } from '@tanstack/react-router'
import { z } from 'zod'
import { currentWorkspace } from '@/features/organizations'
import { OtherOrganizationPage } from '@/features/organizations/pages/OtherOrganizationPage'

export const Route = createFileRoute('/_authenticated/other-organization')({
  validateSearch: z.object({ to: z.string(), path: z.string().optional() }),
  beforeLoad: ({ context, search }) => {
    const here = context.me.organizations.find((organization) => organization.id === currentWorkspace())
    const there = context.me.organizations.find((organization) => organization.id === search.to)
    if (!here || !there || here === there) throw redirect({ to: '/select-organization' })
    return { here, there }
  },
  component: function OtherOrganization() {
    const { here, there } = Route.useRouteContext()
    return <OtherOrganizationPage here={here} there={there} path={Route.useSearch().path} />
  },
})
