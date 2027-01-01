import { useSuspenseQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { PersonAvatar } from '@/components/common/avatar'
import { PeopleTable } from '@/components/common/people-table'
import { StatusLabel } from '@/components/common/status-label'
import { Button } from '@/components/ui/button'
import { organizationQuery } from '@/features/organizations'
import { InvitePersonDialog } from '@/features/team'
import { formatDate } from '@/lib/utils'
import { seesAllProjects } from '@/types/role'
import { CustomerDialog } from '../components/CustomerDialog'
import { customerQuery, customersQuery } from '../queries/customer.queries'

export function CustomerPage({ organizationId, customerId }: { organizationId: string; customerId: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: customers } = useSuspenseQuery(customersQuery(organizationId))
  const { data: customer } = useSuspenseQuery(customerQuery(organizationId, customerId))
  const [changing, setChanging] = useState(false)
  const [inviting, setInviting] = useState(false)
  const canInvite = seesAllProjects(organization.role)
  // The contact is the first person to invite, until someone with that email has joined.
  const contact = customer.contactEmail && !customer.people.some((person) => person.email === customer.contactEmail) ? customer.contactEmail : ''

  return (
    <>
      <Link to="/$organizationId/customers" params={{ organizationId }} className="link small">Customers</Link>
      <div className="mt-2 mb-9 flex flex-wrap items-center justify-between gap-4">
        <div className="min-w-0">
          <h1 className="h1 wrap-anywhere">{customer.name}</h1>
          <p className="small mt-1 text-muted wrap-anywhere">{[customer.contactName, customer.contactEmail].filter(Boolean).join(', ') || `Customer of ${organization.name}`}</p>
        </div>
        <div className="flex flex-wrap gap-2.5">
          <Button variant="second" onClick={() => setChanging(true)}>Change details</Button>
          <Button asChild><Link to="/$organizationId/projects/new" params={{ organizationId }} search={{ customerId }}>Add project</Link></Button>
        </div>
      </div>

      <h2 className="h2 mb-3">Projects</h2>
      {customer.projects.length === 0 ? <p className="text-muted">No projects that you can open yet.</p> : (
        <PeopleTable label="Projects" rows={customer.projects} rowKey={(project) => project.id} columns={[
          { title: 'Project', cell: (project) => <Link to="/$organizationId/projects/$projectId" params={{ organizationId, projectId: project.id }} className="link py-1 font-semibold wrap-anywhere">{project.name}</Link> },
          { title: 'Due date', cell: (project) => (project.dueDate ? formatDate(project.dueDate) : 'No due date') },
        ]} />
      )}

      <div className="mt-10 mb-3 flex flex-wrap items-center justify-between gap-3">
        <h2 className="h2">People</h2>
        {canInvite && <Button variant="second" size="small" onClick={() => setInviting(true)}>Invite person</Button>}
      </div>
      {customer.people.length === 0 ? <p className="text-muted">Nobody from {customer.name} has joined yet.{!canInvite && ' An owner or admin can invite them.'}</p> : (
        <PeopleTable label="People" rows={customer.people} rowKey={(person) => person.membershipId} columns={[
          { title: 'Name', cell: (person) => <span className="flex items-center gap-2.5 font-semibold"><PersonAvatar name={person.name} />{person.name}</span> },
          { title: 'Email', cell: (person) => <span className="wrap-anywhere">{person.email}</span> },
          { title: 'What they can do', cell: (person) => (person.role === 'customerApprover' ? <StatusLabel tone="ok">Approver</StatusLabel> : <StatusLabel tone="quiet">Member</StatusLabel>) },
          { title: 'Projects', cell: (person) => person.projects.map((project) => project.name).join(', ') || 'No projects yet' },
        ]} />
      )}
      <p className="small mt-4 text-muted">Approvers can approve or decline a quote. Members can ask for work and see shared items. Each person sees only the projects they are added to.</p>
      {changing && <CustomerDialog organization={organization} customer={customer} onClose={() => setChanging(false)} />}
      {inviting && <InvitePersonDialog agency={organization} customers={customers} start={{ customerId, email: contact }} onClose={() => setInviting(false)} />}
    </>
  )
}
