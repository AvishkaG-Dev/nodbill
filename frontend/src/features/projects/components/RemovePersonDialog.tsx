import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Dialog } from '@/components/ui/dialog'
import { useRemovePerson } from '../mutations/useProjectPeople'
import type { ProjectPerson } from '../types/project.types'

interface Props {
  organizationId: string
  agency: string
  project: { id: string; name: string }
  person: ProjectPerson
  onClose: () => void
}

export function RemovePersonDialog({ organizationId, agency, project, person, onClose }: Props) {
  const remove = useRemovePerson(organizationId, project.id)
  return (
    <Dialog title={`Remove ${person.name}?`} description={`From ${project.name}`} agency={agency} onClose={onClose}>
      <p className="font-semibold">They lose access immediately</p>
      <p className="mb-5 text-muted">The project disappears from their list. Their past work stays.</p>
      <ErrorNote error={remove.error} />
      <div className="mt-5 flex flex-wrap gap-3">
        <Button variant="danger" pending={remove.isPending} onClick={() => remove.mutate(person.membershipId, { onSuccess: () => { toast.success(`${person.name} was removed`); onClose() } })}>
          Remove from project
        </Button>
        <Button variant="second" onClick={onClose}>Cancel</Button>
      </div>
    </Dialog>
  )
}
