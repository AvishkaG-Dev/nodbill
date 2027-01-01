import { useState } from 'react'
import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Dialog } from '@/components/ui/dialog'
import { Checkbox, Field, inputStyle } from '@/components/ui/field'
import type { Organization } from '@/features/organizations'
import { addPeople, removePerson } from '@/features/projects'
import { isCustomer, roleNames, seesAllProjects, type Role } from '@/types/role'
import { changeRole, removeFromAgency } from '../api/team.api'
import { useTeamChange } from '../mutations/useTeamChange'
import type { Person } from '../types/team.types'
import { levelHelp, levelsFor } from './levels'

interface Props {
  agency: Organization
  person: Person
  projects: { id: string; name: string }[]
  onClose: () => void
}

export function ChangePersonDialog({ agency, person, projects, onClose }: Props) {
  const before = person.projects.map((project) => project.id)
  const [role, setRole] = useState<Role>(person.role)
  const [chosen, setChosen] = useState(before)
  const [confirming, setConfirming] = useState(false)
  const levels: Role[] = isCustomer(person.role) ? ['customerApprover', 'customerMember'] : levelsFor(agency.role)

  const save = useTeamChange(agency.id, async () => {
    // Less access first. If something fails halfway, the person has too little access, not too much.
    for (const id of before.filter((id) => !chosen.includes(id))) await removePerson(agency.id, id, person.membershipId)
    if (role !== person.role) await changeRole(agency.id, person.membershipId, role)
    if (!seesAllProjects(role)) for (const id of chosen.filter((id) => !before.includes(id))) await addPeople(agency.id, id, [person.membershipId])
  })
  const remove = useTeamChange(agency.id, () => removeFromAgency(agency.id, person.membershipId))
  const finish = (message: string) => ({ onSuccess: () => { toast.success(message); onClose() } })

  if (confirming) {
    return (
      <Dialog title={`Remove ${person.name}?`} description={`From ${agency.name}`} agency={agency.name} onClose={onClose}>
        <p className="mb-5">Their access ends immediately, even if they are signed in now. Their past work stays.</p>
        <ErrorNote error={remove.error} />
        <div className="mt-5 flex flex-wrap gap-3">
          <Button variant="danger" pending={remove.isPending} onClick={() => remove.mutate(undefined, finish(`${person.name} was removed`))}>Remove from organization</Button>
          <Button variant="second" onClick={() => setConfirming(false)}>Back</Button>
        </div>
      </Dialog>
    )
  }

  return (
    <Dialog title={person.name} description={person.email ?? roleNames[person.role]} agency={agency.name} onClose={onClose}>
      <form className="grid gap-5" onSubmit={(event) => { event.preventDefault(); save.mutate(undefined, finish('Changes saved')) }}>
        <Field label="Level" help={levelHelp[role]}>
          {(props) => (
            <select {...props} className={inputStyle} value={role} onChange={(event) => setRole(event.target.value as Role)}>
              {levels.map((value) => <option key={value} value={value}>{roleNames[value]}</option>)}
            </select>
          )}
        </Field>
        {!seesAllProjects(role) && (
          <fieldset>
            <legend className="mb-1 font-semibold">Projects they can open</legend>
            {projects.map((project) => (
              <Checkbox key={project.id} label={project.name} checked={chosen.includes(project.id)} onChange={(event) => setChosen(event.target.checked ? [...chosen, project.id] : chosen.filter((id) => id !== project.id))} />
            ))}
          </fieldset>
        )}
        <ErrorNote error={save.error} />
        <div className="flex flex-wrap gap-3">
          <Button type="submit" pending={save.isPending}>Save changes</Button>
          <Button variant="danger" onClick={() => setConfirming(true)}>Remove from organization</Button>
        </div>
      </form>
    </Dialog>
  )
}
