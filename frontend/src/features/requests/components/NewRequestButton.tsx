import { useState } from 'react'
import { Button } from '@/components/ui/button'
import type { Organization } from '@/features/organizations'
import { canRequestWork } from '@/types/role'
import { NewRequestDialog } from './NewRequestDialog'

/** Shows nothing to people who cannot ask for work. */
export function NewRequestButton({ organization, projectId }: { organization: Organization; projectId?: string }) {
  const [open, setOpen] = useState(false)
  if (!canRequestWork(organization.role)) return null
  return (
    <>
      <Button onClick={() => setOpen(true)}>New request</Button>
      {open && <NewRequestDialog organization={organization} projectId={projectId} onClose={() => setOpen(false)} />}
    </>
  )
}
