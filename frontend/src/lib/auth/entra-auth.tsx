import { CacheLookupPolicy, InteractionRequiredAuthError, PublicClientApplication } from '@azure/msal-browser'
import { MsalProvider } from '@azure/msal-react'
import type { AuthClient, SignInConfig } from './auth-client'

const returnKey = 'nodbill.return-to'

/** Microsoft Entra sign-in: authorization code with PKCE. There is no secret in the browser. */
export async function createEntraAuth(config: SignInConfig): Promise<AuthClient> {
  if (!config.clientId || !config.authority || !config.scope) throw new Error('Sign-in is not set up on the server.')
  const scopes = [config.scope]
  const msal = new PublicClientApplication({
    auth: {
      clientId: config.clientId,
      authority: config.authority,
      knownAuthorities: [new URL(config.authority).host],
      redirectUri: `${window.location.origin}/login`,
      postLogoutRedirectUri: `${window.location.origin}/login`,
    },
    // Ends with the tab.
    cache: { cacheLocation: 'sessionStorage' },
  })
  await msal.initialize()
  const result = await msal.handleRedirectPromise({ navigateToLoginRequestUrl: false })
  if (result) {
    msal.setActiveAccount(result.account)
    const returnTo = sessionStorage.getItem(returnKey)
    sessionStorage.removeItem(returnKey)
    if (returnTo) window.history.replaceState(null, '', returnTo)
  } else if (!msal.getActiveAccount()) {
    msal.setActiveAccount(msal.getAllAccounts()[0] ?? null)
  }

  const signIn: AuthClient['signIn'] = async ({ returnTo, otherAccount, newAccount } = {}) => {
    sessionStorage.setItem(returnKey, returnTo ?? '/select-organization')
    await msal.loginRedirect({ scopes, prompt: newAccount ? 'create' : otherAccount ? 'login' : undefined })
  }

  return {
    isSignedIn: () => msal.getActiveAccount() !== null,
    email: () => {
      const claims = msal.getActiveAccount()?.idTokenClaims as { email?: string } | undefined
      return claims?.email ?? msal.getActiveAccount()?.username
    },
    signIn,
    signOut: () => msal.logoutRedirect({ account: msal.getActiveAccount() }),
    token: async () => {
      const account = msal.getActiveAccount()
      if (!account) throw new Error('Not signed in.')
      try {
        return (await msal.acquireTokenSilent({ scopes, account, cacheLookupPolicy: CacheLookupPolicy.AccessTokenAndRefreshToken })).accessToken
      } catch (error) {
        if (!(error instanceof InteractionRequiredAuthError)) throw error
        await signIn({ returnTo: window.location.pathname + window.location.search })
        // The page is leaving. Never settle, so nothing flashes an error first.
        return new Promise<string>(() => undefined)
      }
    },
    wrap: (children) => <MsalProvider instance={msal}>{children}</MsalProvider>,
  }
}
