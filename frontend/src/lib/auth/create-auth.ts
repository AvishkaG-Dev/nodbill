import axios from 'axios'
import type { AuthClient, SignInConfig } from './auth-client'

/** The API says how to sign in, so one build works in every environment. */
export async function createAuth(): Promise<AuthClient> {
  const { data } = await axios.get<SignInConfig>('/api/v1/sign-in-config', { timeout: 30_000 })
  // Test people exist only in "vite --mode e2e". A normal build drops this branch and the file it loads.
  if (import.meta.env.MODE === 'e2e' && data.mode === 'test') {
    const { createTestAuth } = await import('../../../e2e/test-auth')
    return createTestAuth()
  }
  const { createEntraAuth } = await import('./entra-auth')
  return createEntraAuth(data)
}
