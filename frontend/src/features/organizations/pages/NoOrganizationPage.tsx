import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useState, type FormEvent } from 'react'
import { ErrorNote } from '@/components/common/states'
import { SplitLayout } from '@/components/layouts/split-layout'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { Field, inputStyle } from '@/components/ui/field'
import { createOrganization } from '../api/organizations.api'
import { useSession } from '../hooks/useSession'
import { meQuery } from '../queries/organization.queries'
import { saveInvitationToken, tokenFromLink } from '../utils/invitation-token'

export function NoOrganizationPage({ name, email }: { name: string; email: string | null }) {
  const { signOut } = useSession()
  const [open, setOpen] = useState<'organization' | 'invitation'>()

  return (
    <SplitLayout>
      <div className="grid gap-1.5">
        <h1 className="h1">Welcome to Nodbill</h1>
        <p>Create your organization to get started, or join one that invited you.</p>
      </div>
      <Card className="p-4">
        <p className="small text-muted">Signed in as</p>
        <p className="font-semibold wrap-anywhere">{name}</p>
        {email && email !== name && <p className="small text-muted wrap-anywhere">{email}</p>}
      </Card>
      {open === 'organization' ? <CreateOrganization /> : <Button onClick={() => setOpen('organization')}>Create my organization</Button>}
      {open === 'invitation' ? <OpenInvitation /> : <Button variant="second" onClick={() => setOpen('invitation')}>I have an invitation link</Button>}
      <p className="small text-muted">Are you a customer? The company you work with sends you an invitation. Ask them to use the email address above. It is free for you.</p>
      <Button variant="second" onClick={() => void signOut()}>Sign out</Button>
    </SplitLayout>
  )
}

function CreateOrganization() {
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

function OpenInvitation() {
  const navigate = useNavigate()
  const [error, setError] = useState<string>()

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const token = tokenFromLink(String(new FormData(event.currentTarget).get('link')))
    if (!token) return setError('This is not a full invitation link. Copy the whole link from the email.')
    saveInvitationToken(token)
    void navigate({ to: '/accept-invitation' })
  }

  return (
    <form onSubmit={submit} className="grid gap-4" noValidate>
      <Field label="Invitation link" error={error}>{(props) => <input {...props} name="link" autoComplete="off" className={inputStyle} />}</Field>
      <Button type="submit">Open invitation</Button>
    </form>
  )
}
