import { queryOptions } from '@tanstack/react-query'
import { organizationKey } from '@/features/organizations'
import { getRequest, getRequests } from '../api/requests.api'

export const requestsKey = (orgId: string) => [...organizationKey(orgId), 'requests'] as const

export const requestsQuery = (orgId: string, projectId?: string) =>
  queryOptions({ queryKey: [...requestsKey(orgId), 'list', projectId ?? 'all'], queryFn: ({ signal }) => getRequests(orgId, projectId, signal) })
export const requestQuery = (orgId: string, id: string) =>
  queryOptions({ queryKey: [...requestsKey(orgId), id], queryFn: ({ signal }) => getRequest(orgId, id, signal) })
