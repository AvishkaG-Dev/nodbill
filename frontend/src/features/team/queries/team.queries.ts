import { queryOptions } from '@tanstack/react-query'
import { organizationKey } from '@/features/organizations'
import { getCustomers, getInvitations, getPeople } from '../api/team.api'

export const peopleQuery = (orgId: string) => queryOptions({ queryKey: [...organizationKey(orgId), 'people'], queryFn: ({ signal }) => getPeople(orgId, signal) })
export const customersQuery = (orgId: string) => queryOptions({ queryKey: [...organizationKey(orgId), 'customers'], queryFn: ({ signal }) => getCustomers(orgId, signal) })
export const invitationsQuery = (orgId: string) => queryOptions({ queryKey: [...organizationKey(orgId), 'invitations'], queryFn: ({ signal }) => getInvitations(orgId, signal) })
