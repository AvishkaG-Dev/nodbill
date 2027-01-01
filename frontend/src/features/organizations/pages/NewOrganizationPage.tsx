import { Link } from '@tanstack/react-router'
import { SplitLayout } from '@/components/layouts/split-layout'
import { Button } from '@/components/ui/button'
import { CreateOrganization } from '../components/CreateOrganization'

/** For someone who already works in, or is a customer of, another organization. */
export const NewOrganizationPage = () => (
  <SplitLayout>
    <div className="grid gap-1.5">
      <h1 className="h1">Create your organization</h1>
      <p>It is separate from the organizations you already belong to. You can switch between them from the menu.</p>
    </div>
    <CreateOrganization />
    <Button asChild variant="second"><Link to="/select-organization" search={{ home: true }}>Go back</Link></Button>
  </SplitLayout>
)
