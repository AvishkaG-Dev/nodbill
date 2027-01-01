import type { ReactNode } from 'react'

export interface SignInConfig {
  mode: 'entra' | 'test'
  clientId: string | null
  authority: string | null
  scope: string | null
}

export interface AuthClient {
  isSignedIn: () => boolean
  email: () => string | undefined
  /** Leaves the app. The person comes back to returnTo. */
  signIn: (options?: { returnTo?: string; otherAccount?: boolean; newAccount?: boolean }) => Promise<void>
  signOut: () => Promise<void>
  token: () => Promise<string>
  wrap: (children: ReactNode) => ReactNode
}
