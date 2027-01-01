import { useSuspenseQuery } from '@tanstack/react-query'
import { Link, useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { LetterTile } from '@/components/common/avatar'
import { EmptyState, PageTitle } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Field, inputStyle } from '@/components/ui/field'
import { organizationQuery } from '@/features/organizations'
import { CustomerDialog } from '../components/CustomerDialog'
import { customersQuery } from '../queries/customer.queries'

export function CustomersPage({ organizationId }: { organizationId: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { data: customers } = useSuspenseQuery(customersQuery(organizationId))
  const navigate = useNavigate()
  const [search, setSearch] = useState('')
  const [adding, setAdding] = useState(false)
  const words = search.trim().toLowerCase()
  const shown = customers.filter((customer) => `${customer.name} ${customer.contactName ?? ''}`.toLowerCase().includes(words))
  const add = <Button variant={customers.length === 0 ? 'main' : 'second'} onClick={() => setAdding(true)}>Add customer</Button>

  return (
    <>
      <PageTitle title="Customers" text="Open a customer to see its projects and people." action={customers.length > 0 && add} />
      {customers.length === 0 ? (
        <EmptyState title="Add your first customer" text="A customer is a business you work for. After that, you can create a project for it." action={<div className="mt-3">{add}</div>} />
      ) : (
        <>
          <div className="mb-8 max-w-[420px]">
            <Field label="Search customers">
              {(props) => <input {...props} type="search" value={search} onChange={(event) => setSearch(event.target.value)} className={inputStyle} />}
            </Field>
          </div>
          <ul className="grid grid-cols-[repeat(auto-fill,minmax(min(100%,300px),1fr))] gap-5">
            {shown.map((customer) => (
              <li key={customer.id}>
                <Link to="/$organizationId/customers/$customerId" params={{ organizationId, customerId: customer.id }} className="grid h-full content-start gap-4 rounded-[18px] border border-line bg-surface p-6 hover:border-act">
                  <LetterTile name={customer.name} />
                  <span>
                    <span className="h2 block wrap-anywhere">{customer.name}</span>
                    <span className="small block text-muted">{customer.contactName ? `Contact: ${customer.contactName}` : 'No contact yet'}</span>
                  </span>
                  <span className="rounded-xl bg-bg px-5 py-3 font-semibold">{customer.projects.length} active {customer.projects.length === 1 ? 'project' : 'projects'}</span>
                </Link>
              </li>
            ))}
          </ul>
          {shown.length === 0 && <EmptyState title="No customer found" text="Check the spelling, or search for the contact person." />}
        </>
      )}
      {adding && <CustomerDialog organization={organization} onClose={() => setAdding(false)} onAdded={(customerId) => void navigate({ to: '/$organizationId/customers/$customerId', params: { organizationId, customerId } })} />}
    </>
  )
}
