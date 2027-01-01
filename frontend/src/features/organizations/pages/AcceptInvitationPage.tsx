import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate } from '@tanstack/react-router'
import { useEffect, useState } from 'react'
import { ErrorNote, LoadError, Loading } from '@/components/common/states'
import { SplitLayout } from '@/components/layouts/split-layout'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { toApiError } from '@/lib/api/client'
import { formatDate } from '@/lib/utils'
import { isCustomer, roleNames } from '@/types/role'
import { acceptInvitation } from '../api/organizations.api'
import { useSession } from '../hooks/useSession'
import { invitationQuery, meQuery } from '../queries/organization.queries'
import { forgetInvitationToken, readInvitationToken } from '../utils/invitation-token'

const path = '/accept-invitation'

/** join: the person already chose to continue, then signed in. Do not ask again. */
export function AcceptInvitationPage({ join }: { join: boolean }) {
  const [token] = useState(readInvitationToken)
  return <SplitLayout>{token ? <Invitation token={token} join={join} /> : <Ended />}</SplitLayout>
}

function Invitation({ token, join }: { token: string; join: boolean }) {
  const { auth, signInAsAnother } = useSession()
  const client = useQueryClient()
  const navigate = useNavigate()
  const preview = useQuery(invitationQuery(token))
  const accept = useMutation({
    mutationFn: () => acceptInvitation(token),
    onSuccess: async ({ organizationId }) => {
      forgetInvitationToken()
      await client.fetchQuery({ ...meQuery, staleTime: 0 })
      await navigate({ to: '/open-organization', search: { to: organizationId } })
    },
  })

  const { mutate } = accept
  const joinNow = join && auth.isSignedIn()
  // Accepting twice is safe, so it does not matter if this runs again.
  useEffect(() => { if (joinNow) mutate() }, [joinNow, mutate])

  if (preview.isPending || (joinNow && !accept.isError)) return <Loading />
  if (preview.isError) {
    return toApiError(preview.error).type === 'invitation-ended' ? <Ended /> : <LoadError error={preview.error} onRetry={() => void preview.refetch()} />
  }
  if (toApiError(accept.error).type === 'invitation-ended') return <Ended />
  if (toApiError(accept.error).type === 'invitation-wrong-person') {
    return (
      <>
        <div className="grid gap-1.5">
          <h1 className="h1">This invitation is for another person</h1>
          <p>You are signed in as {auth.email() ?? 'someone else'}. The invitation was sent to a different email address, so nothing was added to your account.</p>
        </div>
        <Button onClick={() => void signInAsAnother(`${path}?join=true`)}>Sign in with another account</Button>
        <Button asChild variant="second"><Link to="/select-organization">Go to my projects</Link></Button>
      </>
    )
  }

  const { organizationName, invitedBy, email, role, customerName, expiresAt } = preview.data
  return (
    <>
      <div className="grid gap-1.5">
        <h1 className="h1">Join {organizationName}</h1>
        <p>
          {invitedBy} invited you as {roleNames[role].toLowerCase()}
          {customerName && ` for ${customerName}`}.{isCustomer(role) && ' It is free for you.'}
        </p>
      </div>
      <Card className="p-4">
        <p className="small text-muted">This invitation is for</p>
        <p className="font-semibold wrap-anywhere">{email}</p>
      </Card>
      <ErrorNote error={accept.error} />
      {auth.isSignedIn() ? (
        <Button pending={accept.isPending} onClick={() => accept.mutate()}>Join {organizationName}</Button>
      ) : (
        <Button onClick={() => void auth.signIn({ returnTo: `${path}?join=true` })}>Continue to sign in</Button>
      )}
      <p className="small text-muted">Sign in with this email address. The invitation works once and ends on {formatDate(expiresAt)}.</p>
    </>
  )
}

const Ended = () => (
  <>
    <div className="grid gap-1.5">
      <h1 className="h1">This invitation no longer works</h1>
      <p>It was already used, or it has ended. Ask the person who invited you to send a new one.</p>
    </div>
    <Button asChild><Link to="/login">Go to sign in</Link></Button>
  </>
)
