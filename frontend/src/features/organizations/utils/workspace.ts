import type { QueryClient } from '@tanstack/react-query'

const key = 'nodbill.workspace'

/** The agency this tab is in. A new tab starts from the last one used, so a link in an email can ask before switching. */
export const currentWorkspace = () => sessionStorage.getItem(key) ?? localStorage.getItem(key)

/** Stops requests for the previous agency and removes everything it loaded. */
export async function enterWorkspace(client: QueryClient, orgId: string) {
  if (sessionStorage.getItem(key) === orgId) return
  const others = { predicate: ({ queryKey }: { queryKey: readonly unknown[] }) => queryKey[0] === 'org' && queryKey[1] !== orgId }
  await client.cancelQueries(others)
  client.removeQueries(others)
  sessionStorage.setItem(key, orgId)
  localStorage.setItem(key, orgId)
}

export function forgetWorkspace(client: QueryClient) {
  sessionStorage.removeItem(key)
  localStorage.removeItem(key)
  client.clear()
}
