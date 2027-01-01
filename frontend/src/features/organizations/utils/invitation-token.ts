const key = 'nodbill.invitation'

/** Takes the secret out of the address bar and keeps it in this tab while the person signs in. */
export function readInvitationToken() {
  const fromLink = window.location.hash.slice(1)
  if (fromLink) {
    sessionStorage.setItem(key, fromLink)
    window.history.replaceState(window.history.state, '', window.location.pathname)
  }
  return sessionStorage.getItem(key)
}

export const saveInvitationToken = (token: string) => sessionStorage.setItem(key, token)
export const forgetInvitationToken = () => sessionStorage.removeItem(key)

/** The part after '#', if this looks like one of our links. */
export const tokenFromLink = (link: string) => /#([0-9a-f]{32}\.[\w-]{43})\s*$/i.exec(link)?.[1]
