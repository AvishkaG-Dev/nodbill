import type { QueryClient } from '@tanstack/react-query'
import { acceptMyInvitation } from '../api/organizations.api'
import { meQuery, myInvitationsQuery } from '../queries/organization.queries'

/** Joins when exactly one invitation waits for this person. Returns the organization, or nothing if the person has to choose or try again. */
export async function joinOnlyInvitation(client: QueryClient) {
  try {
    const [invitation, ...others] = await client.fetchQuery(myInvitationsQuery)
    if (!invitation || others.length > 0) return undefined
    const { organizationId } = await acceptMyInvitation(invitation.id)
    await client.fetchQuery({ ...meQuery, staleTime: 0 })
    return organizationId
  } catch {
    return undefined
  }
}
