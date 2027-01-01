import { useMutation, useQueryClient } from '@tanstack/react-query'
import { organizationKey } from '@/features/organizations'
import { addPeople, removePerson } from '../api/projects.api'

/** Access affects lists, counts and the team page, so everything in this agency reloads. */
function useAccessChange<T>(orgId: string, change: (input: T) => Promise<unknown>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: change, onSuccess: () => client.invalidateQueries({ queryKey: organizationKey(orgId) }) })
}

export const useAddPeople = (orgId: string, projectId: string) => useAccessChange(orgId, (ids: string[]) => addPeople(orgId, projectId, ids))
export const useRemovePerson = (orgId: string, projectId: string) => useAccessChange(orgId, (id: string) => removePerson(orgId, projectId, id))
