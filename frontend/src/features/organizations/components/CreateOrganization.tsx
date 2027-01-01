import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useState, type FormEvent } from 'react'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Field, inputStyle } from '@/components/ui/field'
import { createOrganization } from '../api/organizations.api'
import { meQuery } from '../queries/organization.queries'

export function CreateOrganization() {
  const client = useQueryClient()
  const navigate = useNavigate()
  const [error, setError] = useState<string>()
  const create = useMutation({
    mutationFn: createOrganization,
    onSuccess: async ({ organizationId }) => {
      await client.fetchQuery({ ...meQuery, staleTime: 0 })
      await navigate({ to: '/open-organization', search: { to: organizationId } })
    },
  })

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const name = String(new FormData(event.currentTarget).get('name')).trim()
    setError(name ? undefined : 'Enter the name of your organization.')
    if (name) create.mutate(name)
  }

  return (
    <form onSubmit={submit} className="grid gap-4" noValidate>
      <Field label="Organization name" help="Your customers see this name." error={error}>
        {(props) => <input {...props} name="name" maxLength={200} autoComplete="organization" className={inputStyle} />}
      </Field>
      <ErrorNote error={create.error} />
      <Button type="submit" pending={create.isPending}>Create organization</Button>
    </form>
  )
}
