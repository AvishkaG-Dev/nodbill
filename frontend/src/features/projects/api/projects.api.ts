import { api } from '@/lib/api/client'
import type { Candidate, Project, ProjectDetails, ProjectInput, ProjectPerson } from '../types/project.types'

const base = (orgId: string, projectId?: string) => `/orgs/${orgId}/projects${projectId ? `/${projectId}` : ''}`

export const getProjects = async (orgId: string, signal: AbortSignal) => (await api.get<Project[]>(base(orgId), { signal })).data
export const getProject = async (orgId: string, projectId: string, signal: AbortSignal) => (await api.get<ProjectDetails>(base(orgId, projectId), { signal })).data
export const addProject = async (orgId: string, body: ProjectInput) => (await api.post<{ id: string }>(base(orgId), body)).data.id
export const changeProject = (orgId: string, projectId: string, body: ProjectInput) => api.put(base(orgId, projectId), body)
export const getPeople = async (orgId: string, projectId: string, signal: AbortSignal) =>
  (await api.get<{ people: ProjectPerson[]; canAdd: boolean }>(`${base(orgId, projectId)}/people`, { signal })).data
export const getCandidates = async (orgId: string, projectId: string, signal: AbortSignal) =>
  (await api.get<Candidate[]>(`${base(orgId, projectId)}/candidates`, { signal })).data
export const addPeople = (orgId: string, projectId: string, membershipIds: string[]) => api.post(`${base(orgId, projectId)}/people`, { membershipIds })
export const removePerson = (orgId: string, projectId: string, membershipId: string) => api.delete(`${base(orgId, projectId)}/people/${membershipId}`)
