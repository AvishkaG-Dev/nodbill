import { AxiosError, AxiosHeaders } from 'axios'
import { expect, test } from 'vitest'
import { toApiError } from '../api/client'
import { formatDate, initials, safePath } from '../utils'

test('safePath only allows pages in this app', () => {
  expect(safePath('/abc/projects?customer=x')).toBe('/abc/projects?customer=x')
  for (const bad of ['https://evil.example', '//evil.example', '/\\evil.example', 'javascript:alert(1)', '', undefined]) expect(safePath(bad)).toBeUndefined()
})

test('names and dates are short', () => {
  expect(initials('Dana  Cole Smith')).toBe('DC')
  expect(formatDate('2027-02-26')).toBe('26 Feb 2027')
})

test('only our own error messages are shown to people', () => {
  const failed = (status: number, data: unknown) =>
    new AxiosError('x', undefined, undefined, undefined, { status, data, statusText: '', headers: {}, config: { headers: new AxiosHeaders() } })
  expect(toApiError(failed(409, { type: 'conflict', title: 'This person is already in your organization.' })).message).toBe('This person is already in your organization.')
  expect(toApiError(failed(500, { type: 'https://tools.ietf.org/x', title: 'Internal detail' })).message).toBe('Something went wrong. Please try again.')
  expect(toApiError(new AxiosError('Network Error')).message).toContain('could not be reached')
})
