import { api } from '@/lib/api/client'
import type { InvitationPreview, Me, MyInvitation, Organization } from '../types/organization.types'

export const getMe = async (signal: AbortSignal) => (await api.get<Me>('/me', { signal })).data
export const getOrganization = async (orgId: string, signal: AbortSignal) => (await api.get<Organization>(`/orgs/${orgId}`, { signal })).data
export const getMyInvitations = async (signal: AbortSignal) => (await api.get<MyInvitation[]>('/me/invitations', { signal })).data
export const acceptMyInvitation = async (id: string) => (await api.post<{ organizationId: string }>(`/me/invitations/${id}/accept`)).data
export const createOrganization = async (name: string) => (await api.post<{ organizationId: string }>('/orgs', { name })).data
export const previewInvitation = async (token: string, signal: AbortSignal) =>
  (await api.post<InvitationPreview>('/invitations/preview', { token }, { signal })).data
export const acceptInvitation = async (token: string) => (await api.post<{ organizationId: string }>('/invitations/accept', { token })).data
