import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { SplitLayout } from '@/components/layouts/split-layout'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { CreateOrganization } from '../components/CreateOrganization'
import { MyInvitations } from '../components/MyInvitations'
import { useSession } from '../hooks/useSession'
import { myInvitationsQuery } from '../queries/organization.queries'

export function NoOrganizationPage({ name, email }: { name: string; email: string | null }) {
  const { signOut } = useSession()
  const invitations = useQuery(myInvitationsQuery)
  // "Not now" keeps an unwanted invitation from standing in someone's way.
  const [skipped, setSkipped] = useState(false)
  const invited = !skipped && (invitations.data?.length ?? 0) > 0
  const [open, setOpen] = useState(false)

  return (
    <SplitLayout>
      <div className="grid gap-1.5">
        <h1 className="h1">Welcome to Nodbill</h1>
        <p>{invited ? 'You are invited. Join to get started.' : 'Create your organization to get started.'}</p>
      </div>
      <Card className="p-4">
        <p className="small text-muted">Signed in as</p>
        <p className="font-semibold wrap-anywhere">{name}</p>
        {email && email !== name && <p className="small text-muted wrap-anywhere">{email}</p>}
      </Card>
      {invited ? (
        <>
          <MyInvitations />
          <Button variant="second" onClick={() => setSkipped(true)}>Not now</Button>
        </>
      ) : open ? <CreateOrganization /> : <Button onClick={() => setOpen(true)}>Create my organization</Button>}
      {!email ? (
        <p role="alert" className="small text-bad">We did not receive your email address, so we cannot look for invitations. Sign out and sign in again.</p>
      ) : !invited && (
        <p className="small text-muted">
          Joining a team, or are you a customer? Ask them to invite the email address above. The invitation then appears here.{' '}
          <button type="button" className="font-semibold text-ink underline" onClick={() => { setSkipped(false); void invitations.refetch() }}>Check again</button>
        </p>
      )}
      <Button variant="second" onClick={() => void signOut()}>Sign out</Button>
    </SplitLayout>
  )
}
