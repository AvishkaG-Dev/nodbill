import { queryOptions } from '@tanstack/react-query'
import { getMe, getMyInvitations, getOrganization, previewInvitation } from '../api/organizations.api'

export const meQuery = queryOptions({ queryKey: ['me'], queryFn: ({ signal }) => getMe(signal) })

/** Invitations sent to the email of the person who is signed in. */
export const myInvitationsQuery = queryOptions({ queryKey: ['me', 'invitations'], queryFn: ({ signal }) => getMyInvitations(signal), staleTime: 0 })

/** Every key that belongs to an agency starts with this, so one call can remove all of it. */
export const organizationKey = (orgId: string) => ['org', orgId] as const

export const organizationQuery = (orgId: string) =>
  queryOptions({ queryKey: [...organizationKey(orgId), 'home'], queryFn: ({ signal }) => getOrganization(orgId, signal) })

export const invitationQuery = (token: string) =>
  queryOptions({ queryKey: ['invitation', token], queryFn: ({ signal }) => previewInvitation(token, signal) })
