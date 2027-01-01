import { useMutation, useQueryClient } from '@tanstack/react-query'
import { organizationKey } from '@/features/organizations'

/** Reloads the agency even after an error, because part of a change may have been saved. */
export function useTeamChange<T>(orgId: string, change: (input: T) => Promise<unknown>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: change, onSettled: () => client.invalidateQueries({ queryKey: organizationKey(orgId) }) })
}
