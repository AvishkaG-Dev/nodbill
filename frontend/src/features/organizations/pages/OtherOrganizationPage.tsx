import { Link } from '@tanstack/react-router'
import { SplitLayout } from '@/components/layouts/split-layout'
import { Button } from '@/components/ui/button'
import type { MyOrganization } from '../types/organization.types'

export const OtherOrganizationPage = ({ here, there, path }: { here: MyOrganization; there: MyOrganization; path: string | undefined }) => (
  <SplitLayout>
    <div className="grid gap-1.5">
      <h1 className="h1">This link belongs to {there.name}</h1>
      <p>You are now in {here.name}. Switch to {there.name} to open it.</p>
    </div>
    <Button asChild><Link to="/open-organization" search={{ to: there.id, path }}>Switch to {there.name}</Link></Button>
    <Button asChild variant="second"><Link to="/$organizationId" params={{ organizationId: here.id }}>Stay here</Link></Button>
  </SplitLayout>
)
