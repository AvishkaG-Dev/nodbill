import { QueryClient } from '@tanstack/react-query'
import { beforeEach, expect, test } from 'vitest'
import { readInvitationToken, tokenFromLink } from '../utils/invitation-token'
import { currentWorkspace, enterWorkspace, forgetWorkspace } from '../utils/workspace'

beforeEach(() => {
  sessionStorage.clear()
  localStorage.clear()
})

test('switching agency cancels and removes the previous agency only', async () => {
  const client = new QueryClient()
  await enterWorkspace(client, 'a')
  client.setQueryData(['me'], 1)
  client.setQueryData(['org', 'a', 'projects'], ['Store refresh'])
  let cancelled = false
  const slow = client.fetchQuery({ queryKey: ['org', 'a', 'people'], queryFn: ({ signal }) => new Promise((_, reject) => signal.addEventListener('abort', () => { cancelled = true; reject(new Error('stopped')) })) }).catch(() => undefined)
  await enterWorkspace(client, 'b')
  await slow
  expect(cancelled).toBe(true)
  expect(client.getQueryCache().findAll({ queryKey: ['org', 'a'] })).toHaveLength(0)
  expect(client.getQueryData(['me'])).toBe(1)
  expect(currentWorkspace()).toBe('b')
  forgetWorkspace(client)
  expect(client.getQueryCache().getAll()).toHaveLength(0)
  expect(currentWorkspace()).toBeNull()
})

test('the invitation secret leaves the address bar at once', () => {
  const token = `${'0'.repeat(32)}.${'A'.repeat(43)}`
  window.history.replaceState(null, '', `/accept-invitation#${token}`)
  expect(readInvitationToken()).toBe(token)
  expect(window.location.href).not.toContain('#')
  expect(readInvitationToken()).toBe(token)
  expect(tokenFromLink(` https://app.example/accept-invitation#${token} `)).toBe(token)
  expect(tokenFromLink('https://app.example/accept-invitation')).toBeUndefined()
})
