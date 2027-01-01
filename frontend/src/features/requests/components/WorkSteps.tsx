import { useMutation, useQueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { organizationKey, type Organization } from '@/features/organizations'
import { AddHoursButton } from '@/features/time'
import { formatDate } from '@/lib/utils'
import { canDoWork, canManageProjects } from '@/types/role'
import { takeStep } from '../api/requests.api'
import type { RequestDetails, WorkStep } from '../types/request.types'

const messages: Record<WorkStep, string> = { start: 'The work has started', complete: 'The work is done', reopen: 'The work is open again' }

/** Start and finish approved work. Shows nothing before the approval. */
export function WorkSteps({ organization, request }: { organization: Organization; request: RequestDetails }) {
  const client = useQueryClient()
  const step = useMutation({
    mutationFn: (next: WorkStep) => takeStep(organization.id, request.id, next),
    onSuccess: (_, next) => toast.success(messages[next]),
    // Also after a refusal: somebody else may have taken the step.
    onSettled: () => client.invalidateQueries({ queryKey: organizationKey(organization.id) }),
  })
  const mayWork = canDoWork(organization.role)
  const button = (next: WorkStep, label: string, variant: 'main' | 'second' = 'main') => <Button variant={variant} pending={step.isPending} onClick={() => step.mutate(next)}>{label}</Button>

  if (request.status !== 'approved' && request.status !== 'inProgress' && request.status !== 'done') return null
  return (
    <section aria-labelledby="work" className="mt-8">
      <h2 id="work" className="h2 mb-3">Work</h2>
      <Card className="grid gap-4">
        <div className="flex flex-wrap items-center justify-between gap-4">
          {request.status === 'approved' && <p>Approved. The work has not started yet.</p>}
          {request.status === 'inProgress' && <p>The work is in progress.</p>}
          {request.status === 'done' && request.doneAt && <p>Done on {formatDate(request.doneAt)} by {request.doneBy}.</p>}
          <div className="flex flex-wrap items-center gap-3 empty:hidden">
            {request.status !== 'approved' && <AddHoursButton organization={organization} work={{ requestId: request.id, title: request.title }} />}
            {mayWork && request.status === 'approved' && button('start', 'Start work')}
            {mayWork && request.status === 'inProgress' && button('complete', 'Mark as done')}
            {canManageProjects(organization.role) && request.status === 'done' && request.billing !== 'invoiced' && button('reopen', 'Open again', 'second')}
          </div>
        </div>
        <ErrorNote error={step.error} />
      </Card>
    </section>
  )
}
