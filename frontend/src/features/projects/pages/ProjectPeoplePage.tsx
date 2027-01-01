import { useSuspenseQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { PersonAvatar } from '@/components/common/avatar'
import { PeopleTable } from '@/components/common/people-table'
import { Button } from '@/components/ui/button'
import { organizationQuery } from '@/features/organizations'
import { isCustomer, roleNames } from '@/types/role'
import { AddPeopleDialog } from '../components/AddPeopleDialog'
import { RemovePersonDialog } from '../components/RemovePersonDialog'
import { projectPeopleQuery, projectQuery } from '../queries/project.queries'
import type { ProjectPerson } from '../types/project.types'

const nameCell = (person: ProjectPerson) => <span className="flex items-center gap-2.5 font-semibold"><PersonAvatar name={person.name} />{person.name}</span>

export function ProjectPeoplePage({ organizationId, projectId }: { organizationId: string; projectId: string }) {
  const { data: agency } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: project } = useSuspenseQuery(projectQuery(organizationId, projectId))
  const { data } = useSuspenseQuery(projectPeopleQuery(organizationId, projectId))
  const [adding, setAdding] = useState(false)
  const [removing, setRemoving] = useState<ProjectPerson>()
  const staff = data.people.filter((person) => !isCustomer(person.role))
  const customers = data.people.filter((person) => isCustomer(person.role))
  const dialog = { organizationId, agency: agency.name, project }
  const access = (person: ProjectPerson) => {
    if (person.seesAllProjects) return <span className="small text-muted">{roleNames[person.role]}, sees all projects</span>
    return person.canRemove ? <button type="button" className="link py-1" aria-label={`Remove ${person.name}`} onClick={() => setRemoving(person)}>Remove</button> : null
  }

  return (
    <>
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
        <h2 className="h2">{agency.name}</h2>
        {data.canAdd && <Button variant="second" size="small" onClick={() => setAdding(true)}>Add person</Button>}
      </div>
      <PeopleTable label="Organization people" rows={staff} rowKey={(person) => person.membershipId} columns={[
        { title: 'Person', cell: nameCell },
        { title: 'Level', cell: (person) => roleNames[person.role] },
        { title: 'Access', cell: access },
      ]} />
      <h2 className="h2 mt-8 mb-3">Customer</h2>
      {customers.length === 0 ? <p className="text-muted">Nobody from {project.customerName} can open this project yet.</p> : (
        <PeopleTable label="Customer people" rows={customers} rowKey={(person) => person.membershipId} columns={[
          { title: 'Person', cell: nameCell },
          { title: 'What they can do', cell: (person) => (person.role === 'customerApprover' ? 'Asks for work and decides on quotes' : 'Asks for work') },
          { title: 'Access', cell: access },
        ]} />
      )}
      <p className="small mt-8 text-muted">Only these people can open this project or see its name. What each person can do still depends on their level.</p>
      {adding && <AddPeopleDialog {...dialog} onClose={() => setAdding(false)} />}
      {removing && <RemovePersonDialog {...dialog} person={removing} onClose={() => setRemoving(undefined)} />}
    </>
  )
}
