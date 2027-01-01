import axios from 'axios'
import type { AuthClient } from '@/lib/auth/auth-client'

interface TestPerson {
  key: string
  name: string
  email: string
  about: string
}

const personKey = 'nodbill.test-person'
const read = (): TestPerson | null => JSON.parse(sessionStorage.getItem(personKey) ?? 'null') as TestPerson | null

/** Stands in for the Microsoft page during tests. Works only with Nodbill.TestHost and is never in a normal build. */
export function createTestAuth(): AuthClient {
  let token: Promise<string> | undefined
  return {
    isSignedIn: () => read() !== null,
    email: () => read()?.email,
    signIn: async ({ returnTo } = {}) => {
      const { data } = await axios.get<TestPerson[]>('/api/test/people')
      const page = document.createElement('main')
      page.style.cssText = 'max-width:440px;margin:48px auto;padding:16px;display:grid;gap:8px'
      page.innerHTML = '<h1 class="h2">Test sign-in</h1><p>For tests only. Microsoft sign-in replaces this page.</p>'
      for (const person of data) {
        const button = document.createElement('button')
        button.textContent = `${person.name}. ${person.about}`
        button.style.cssText = 'text-align:left;padding:12px;border:1px solid var(--edge);border-radius:12px'
        button.onclick = () => {
          sessionStorage.setItem(personKey, JSON.stringify(person))
          window.location.assign(returnTo ?? '/select-organization')
        }
        page.append(button)
      }
      document.body.replaceChildren(page)
    },
    signOut: async () => {
      sessionStorage.removeItem(personKey)
      window.location.assign('/login')
    },
    token: () => (token ??= axios.post<{ token: string }>(`/api/test/token/${read()?.key}`).then((response) => response.data.token)),
    wrap: (children) => children,
  }
}
