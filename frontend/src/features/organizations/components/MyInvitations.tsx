import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { roleNames } from '@/types/role'
import { acceptMyInvitation } from '../api/organizations.api'
import { meQuery, myInvitationsQuery } from '../queries/organization.queries'

/** Invitations found by the signed-in email, so nobody has to look for the link. */
export function MyInvitations() {
  const client = useQueryClient()
  const navigate = useNavigate()
  const { data: invitations = [] } = useQuery(myInvitationsQuery)
  const accept = useMutation({
    mutationFn: acceptMyInvitation,
    onSuccess: async ({ organizationId }) => {
      await client.fetchQuery({ ...meQuery, staleTime: 0 })
      await navigate({ to: '/open-organization', search: { to: organizationId } })
    },
    onError: () => client.invalidateQueries(myInvitationsQuery),
  })
  if (invitations.length === 0 && !accept.error) return null

  return (
    <section aria-label="Your invitations" className="grid gap-4">
      {invitations.map(({ id, organizationName, invitedBy, role, customerName }) => (
        <Card key={id} className="grid gap-4 p-4">
          <p>
            {invitedBy} invited you to <strong className="wrap-anywhere">{organizationName}</strong> as {roleNames[role].toLowerCase()}
            {customerName && ` for ${customerName}`}.
          </p>
          <Button pending={accept.isPending} onClick={() => accept.mutate(id)}>Join {organizationName}</Button>
        </Card>
      ))}
      <ErrorNote error={accept.error} />
    </section>
  )
}
