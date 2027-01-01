import { useSuspenseQuery } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { useState } from 'react'
import { toast } from 'sonner'
import { PersonAvatar } from '@/components/common/avatar'
import { PeopleTable } from '@/components/common/people-table'
import { ErrorNote, PageTitle } from '@/components/common/states'
import { StatusLabel } from '@/components/common/status-label'
import { Button } from '@/components/ui/button'
import { customersQuery } from '@/features/customers'
import { organizationQuery } from '@/features/organizations'
import { formatDate } from '@/lib/utils'
import { isCustomer, roleNames, seesAllProjects } from '@/types/role'
import { cancelInvitation } from '../api/team.api'
import { ChangePersonDialog } from '../components/ChangePersonDialog'
import { InvitePersonDialog } from '../components/InvitePersonDialog'
import { useTeamChange } from '../mutations/useTeamChange'
import { invitationsQuery, peopleQuery } from '../queries/team.queries'
import type { Person } from '../types/team.types'

const nameCell = (person: Person) => <span className="flex items-center gap-2.5 font-semibold"><PersonAvatar name={person.name} />{person.name}</span>
const projectsCell = (person: Person) => (seesAllProjects(person.role) ? 'All projects' : person.projects.map((project) => project.name).join(', ') || 'No projects yet')

export function TeamPage({ organizationId }: { organizationId: string }) {
  const { data: agency } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: people } = useSuspenseQuery(peopleQuery(organizationId))
  const { data: customers } = useSuspenseQuery(customersQuery(organizationId))
  const { data: invitations } = useSuspenseQuery(invitationsQuery(organizationId))
  const [inviting, setInviting] = useState(false)
  const [changing, setChanging] = useState<Person>()
  const cancel = useTeamChange(organizationId, (id: string) => cancelInvitation(organizationId, id))

  const staff = people.filter((person) => !isCustomer(person.role))
  const contacts = people.filter((person) => isCustomer(person.role))
  const changeCell = (person: Person) =>
    person.canChange ? <button type="button" className="link py-1" aria-label={`Change ${person.name}`} onClick={() => setChanging(person)}>Change</button> : null
  const projectsFor = (person: Person) => customers.filter((customer) => !person.customerName || customer.name === person.customerName).flatMap((customer) => customer.projects)

  return (
    <>
      <PageTitle title="Team" text={`People at ${agency.name}`} action={<Button onClick={() => setInviting(true)}><Plus aria-hidden="true" size={18} />Invite person</Button>} />
      <PeopleTable label="Team" rows={staff} rowKey={(person) => person.membershipId} columns={[
        { title: 'Person', cell: nameCell },
        { title: 'Level', cell: (person) => roleNames[person.role] },
        { title: 'Projects', cell: projectsCell },
        { title: 'Change', hiddenTitle: true, cell: changeCell },
      ]} />
      <p className="small mt-4 text-muted">Joining the organization does not open any project. People see only the projects they are added to. If you remove someone, their past work stays.</p>

      {invitations.length > 0 && (
        <>
          <h2 className="h2 mt-10 mb-3">Waiting to join</h2>
          <ErrorNote error={cancel.error} />
          <PeopleTable label="Waiting to join" rows={invitations} rowKey={(invitation) => invitation.id} columns={[
            { title: 'Email', cell: (invitation) => <span className="font-semibold wrap-anywhere">{invitation.email}</span> },
            { title: 'Level', cell: (invitation) => (invitation.customerName ? `${roleNames[invitation.role]}, ${invitation.customerName}` : roleNames[invitation.role]) },
            { title: 'Ends', cell: (invitation) => formatDate(invitation.expiresAt) },
            { title: 'Cancel', hiddenTitle: true, cell: (invitation) => (
              <button type="button" className="link py-1" disabled={cancel.isPending} aria-label={`Cancel the invitation for ${invitation.email}`} onClick={() => cancel.mutate(invitation.id, { onSuccess: () => toast.success('Invitation cancelled') })}>Cancel</button>
            ) },
          ]} />
        </>
      )}

      <div className="mt-10 mb-3 flex flex-wrap items-baseline justify-between gap-2">
        <h2 className="h2">Customer people</h2>
        <p className="small text-muted">Free, and set for each project</p>
      </div>
      {contacts.length === 0 ? <p className="text-muted">No customer has joined yet.</p> : (
        <PeopleTable label="Customer people" rows={contacts} rowKey={(person) => person.membershipId} columns={[
          { title: 'Person', cell: nameCell },
          { title: 'Customer', cell: (person) => person.customerName },
          { title: 'Projects', cell: projectsCell },
          { title: 'What they can do', cell: (person) => (person.role === 'customerApprover' ? <StatusLabel tone="ok">Can approve</StatusLabel> : <StatusLabel tone="quiet">Can view and ask for work</StatusLabel>) },
          { title: 'Change', hiddenTitle: true, cell: changeCell },
        ]} />
      )}
      {inviting && <InvitePersonDialog agency={agency} customers={customers} onClose={() => setInviting(false)} />}
      {changing && <ChangePersonDialog agency={agency} person={changing} projects={projectsFor(changing)} onClose={() => setChanging(undefined)} />}
    </>
  )
}
