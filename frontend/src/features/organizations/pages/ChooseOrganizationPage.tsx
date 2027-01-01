import { Link } from '@tanstack/react-router'
import { AgencyTile } from '@/components/common/avatar'
import { SplitLayout } from '@/components/layouts/split-layout'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { roleNames } from '@/types/role'
import { MyInvitations } from '../components/MyInvitations'
import type { MyOrganization } from '../types/organization.types'

export const ChooseOrganizationPage = ({ organizations }: { organizations: MyOrganization[] }) => (
  <SplitLayout>
    <div className="grid gap-1.5">
      <h1 className="h1">Choose an organization</h1>
      <p>One login. Each organization sees only its own work with you.</p>
    </div>
    <MyInvitations />
    <Card className="p-0">
      <ul>
        {organizations.map((organization) => (
          <li key={organization.id} className="flex items-center gap-3.5 border-line p-4 not-first:border-t sm:px-6">
            <AgencyTile id={organization.id} name={organization.name} />
            <div className="min-w-0 flex-1">
              <p className="font-bold wrap-anywhere">{organization.name}</p>
              <p className="small text-muted">{roleNames[organization.role]}</p>
            </div>
            <Button asChild variant="second" size="small">
              <Link to="/open-organization" search={{ to: organization.id }} aria-label={`Open ${organization.name}`}>Open</Link>
            </Button>
          </li>
        ))}
      </ul>
    </Card>
    <p className="small text-muted">You can switch at any time from the menu.</p>
  </SplitLayout>
)
