import { api } from '@/lib/api/client'
import type { ProjectHours, ProjectTime, TimeEntry, TimeInput } from '../types/time.types'

export const getProjectTime = async (orgId: string, projectId: string, signal: AbortSignal) => (await api.get<ProjectTime>(`/orgs/${orgId}/projects/${projectId}/time`, { signal })).data
export const getProjectHours = async (orgId: string, signal: AbortSignal) => (await api.get<ProjectHours[]>(`/orgs/${orgId}/time/projects`, { signal })).data
export const getEntries = async (orgId: string, params: { projectId?: string; mine?: boolean }, signal: AbortSignal) =>
  (await api.get<TimeEntry[]>(`/orgs/${orgId}/time/entries`, { params, signal })).data
export const addTime = (orgId: string, body: TimeInput) => api.post(`/orgs/${orgId}/time/entries`, body)
export const removeTime = (orgId: string, entryId: string) => api.delete(`/orgs/${orgId}/time/entries/${entryId}`)
