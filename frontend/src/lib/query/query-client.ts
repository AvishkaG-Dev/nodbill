import { QueryClient } from '@tanstack/react-query'
import { toApiError } from '@/lib/api/client'

export const createQueryClient = () =>
  new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 15_000,
        // Asking again does not help when the answer is "no".
        retry: (count, error) => {
          const { status } = toApiError(error)
          return count < 2 && (status === undefined || status >= 500)
        },
      },
    },
  })
