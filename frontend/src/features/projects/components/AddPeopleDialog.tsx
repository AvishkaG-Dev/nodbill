import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { toast } from 'sonner'
import { ErrorNote, LoadError, Loading } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Dialog } from '@/components/ui/dialog'
import { Checkbox } from '@/components/ui/field'
import { roleNames } from '@/types/role'
import { useAddPeople } from '../mutations/useProjectPeople'
import { candidatesQuery } from '../queries/project.queries'

interface Props {
  organizationId: string
  agency: string
  project: { id: string; name: string }
  onClose: () => void
}

export function AddPeopleDialog({ organizationId, agency, project, onClose }: Props) {
  const candidates = useQuery(candidatesQuery(organizationId, project.id))
  const add = useAddPeople(organizationId, project.id)
  const [chosen, setChosen] = useState<string[]>([])
  const toggle = (id: string) => setChosen((now) => (now.includes(id) ? now.filter((other) => other !== id) : [...now, id]))

  return (
    <Dialog title="Add people" description={`To ${project.name}`} agency={agency} onClose={onClose}>
      {candidates.isPending && <Loading />}
      {candidates.isError && <LoadError error={candidates.error} onRetry={() => void candidates.refetch()} />}
      {candidates.data?.length === 0 && <p className="mb-5">Everyone who can be added is already here. An owner or admin can invite more people on the Team page.</p>}
      {candidates.data && candidates.data.length > 0 && (
        <fieldset className="mb-5">
          <legend className="mb-1 font-semibold">People at {agency}</legend>
          {candidates.data.map((person) => (
            <Checkbox key={person.membershipId} label={`${person.name}, ${roleNames[person.role].toLowerCase()}`} checked={chosen.includes(person.membershipId)} onChange={() => toggle(person.membershipId)} />
          ))}
          <p className="small mt-2 text-muted">They will see this project and its name. What each person can do still depends on their level.</p>
        </fieldset>
      )}
      <ErrorNote error={add.error} />
      <div className="mt-5 flex flex-wrap gap-3">
        <Button
          disabled={chosen.length === 0}
          pending={add.isPending}
          onClick={() => add.mutate(chosen, { onSuccess: () => { toast.success(`Added to ${project.name}`); onClose() } })}
        >
          Add to project
        </Button>
        <Button variant="second" onClick={onClose}>Cancel</Button>
      </div>
    </Dialog>
  )
}
