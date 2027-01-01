import { api } from '@/lib/api/client'
import type { Role } from '@/types/role'
import type { Customer, Invitation, Person } from '../types/team.types'

const get = async <T>(path: string, signal: AbortSignal) => (await api.get<T>(path, { signal })).data

export const getPeople = (orgId: string, signal: AbortSignal) => get<Person[]>(`/orgs/${orgId}/people`, signal)
export const getCustomers = (orgId: string, signal: AbortSignal) => get<Customer[]>(`/orgs/${orgId}/customers`, signal)
export const getInvitations = (orgId: string, signal: AbortSignal) => get<Invitation[]>(`/orgs/${orgId}/invitations`, signal)
export const changeRole = (orgId: string, membershipId: string, role: Role) => api.patch(`/orgs/${orgId}/people/${membershipId}`, { role })
export const removeFromAgency = (orgId: string, membershipId: string) => api.delete(`/orgs/${orgId}/people/${membershipId}`)
export const sendInvitation = (orgId: string, body: { email: string; role: Role; customerId: string | null; projectIds: string[] }) => api.post(`/orgs/${orgId}/invitations`, body)
export const cancelInvitation = (orgId: string, id: string) => api.delete(`/orgs/${orgId}/invitations/${id}`)
