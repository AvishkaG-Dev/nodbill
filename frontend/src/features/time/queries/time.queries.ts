import { queryOptions } from '@tanstack/react-query'
import { projectKeys } from '@/features/projects'
import { getEntries, getProjectHours, getProjectTime } from '../api/time.api'

/** Tasks and hours. Under the projects key, because a change of agreed hours or people changes them too. */
export const workKey = (orgId: string) => [...projectKeys.all(orgId), 'work'] as const

export const projectTimeQuery = (orgId: string, projectId: string) =>
  queryOptions({ queryKey: [...workKey(orgId), 'time', projectId], queryFn: ({ signal }) => getProjectTime(orgId, projectId, signal) })
export const projectHoursQuery = (orgId: string) => queryOptions({ queryKey: [...workKey(orgId), 'hours'], queryFn: ({ signal }) => getProjectHours(orgId, signal) })
export const projectEntriesQuery = (orgId: string, projectId: string) =>
  queryOptions({ queryKey: [...workKey(orgId), 'entries', projectId], queryFn: ({ signal }) => getEntries(orgId, { projectId }, signal) })
export const myEntriesQuery = (orgId: string) =>
  queryOptions({ queryKey: [...workKey(orgId), 'entries', 'mine'], queryFn: ({ signal }) => getEntries(orgId, { mine: true }, signal) })
