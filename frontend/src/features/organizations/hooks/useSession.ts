import { useQueryClient } from '@tanstack/react-query'
import { getRouteApi } from '@tanstack/react-router'
import { forgetInvitationToken } from '../utils/invitation-token'
import { forgetWorkspace } from '../utils/workspace'

const root = getRouteApi('__root__')

export function useSession() {
  const { auth } = root.useRouteContext()
  const client = useQueryClient()
  return {
    auth,
    signOut: () => {
      forgetWorkspace(client)
      forgetInvitationToken()
      return auth.signOut()
    },
    /** Keeps the invitation, because the person wants to open it with another account. */
    signInAsAnother: (returnTo: string) => {
      forgetWorkspace(client)
      return auth.signIn({ returnTo, otherAccount: true })
    },
  }
}
