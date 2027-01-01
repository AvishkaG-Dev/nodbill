import { useMutation, useQueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Dialog } from '@/components/ui/dialog'
import type { Organization } from '@/features/organizations'
import { requestsKey, type WorkRequest } from '@/features/requests'
import { removeInvoice } from '../api/invoicing.api'

export function RemoveInvoiceDialog({ organization, request, onClose }: { organization: Organization; request: WorkRequest; onClose: () => void }) {
  const client = useQueryClient()
  const remove = useMutation({
    mutationFn: () => removeInvoice(organization.id, request.id),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: requestsKey(organization.id) })
      toast.success('The record was removed')
      onClose()
    },
  })
  return (
    <Dialog title={`Remove ${request.invoiceNumber}?`} description="Use this for a mistake. The work is ready to invoice again. Your invoice in the other program does not change." agency={organization.name} onClose={onClose}>
      <div className="grid gap-4">
        <ErrorNote error={remove.error} />
        <div className="flex flex-wrap gap-3">
          <Button variant="danger" pending={remove.isPending} onClick={() => remove.mutate()}>Remove the record</Button>
          <Button variant="second" onClick={onClose}>Keep it</Button>
        </div>
      </div>
    </Dialog>
  )
}
