import { queryOptions } from '@tanstack/react-query'
import { workKey } from '@/features/time'
import { getTasks } from '../api/tasks.api'

export const tasksQuery = (orgId: string, projectId?: string) =>
  queryOptions({ queryKey: [...workKey(orgId), 'tasks', projectId ?? 'all'], queryFn: ({ signal }) => getTasks(orgId, projectId, signal) })
