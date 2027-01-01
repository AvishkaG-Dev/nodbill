import { useNavigate } from '@tanstack/react-router'
import { useState, type FormEvent } from 'react'
import { SplitLayout } from '@/components/layouts/split-layout'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { Field, inputStyle } from '@/components/ui/field'
import { useSession } from '../hooks/useSession'
import { saveInvitationToken, tokenFromLink } from '../utils/invitation-token'

export function NoOrganizationPage({ email }: { email: string | null }) {
  const { signOut } = useSession()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const [error, setError] = useState<string>()

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const token = tokenFromLink(String(new FormData(event.currentTarget).get('link')))
    if (!token) return setError('This is not a full invitation link. Copy the whole link from the email.')
    saveInvitationToken(token)
    void navigate({ to: '/accept-invitation' })
  }

  return (
    <SplitLayout>
      <div className="grid gap-1.5">
        <h1 className="h1">You are signed in, but not in a workspace yet</h1>
        <p>Your agency or supplier needs to invite you first. Open the link in their invitation email.</p>
      </div>
      {email && (
        <Card className="p-4">
          <p className="small text-muted">Signed in as</p>
          <p className="font-semibold wrap-anywhere">{email}</p>
        </Card>
      )}
      {open ? (
        <form onSubmit={submit} className="grid gap-4" noValidate>
          <Field label="Invitation link" error={error}>{(props) => <input {...props} name="link" autoComplete="off" className={inputStyle} />}</Field>
          <Button type="submit">Open invitation</Button>
        </form>
      ) : (
        <Button onClick={() => setOpen(true)}>I have an invitation link</Button>
      )}
      <Button variant="second" onClick={() => void signOut()}>Sign out</Button>
    </SplitLayout>
  )
}
