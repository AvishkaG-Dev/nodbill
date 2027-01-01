import { organizationKey } from '@/features/organizations'

export const projectKeys = {
  all: (orgId: string) => [...organizationKey(orgId), 'projects'] as const,
  one: (orgId: string, projectId: string) => [...projectKeys.all(orgId), projectId] as const,
  people: (orgId: string, projectId: string) => [...projectKeys.one(orgId, projectId), 'people'] as const,
  candidates: (orgId: string, projectId: string) => [...projectKeys.one(orgId, projectId), 'candidates'] as const,
}
