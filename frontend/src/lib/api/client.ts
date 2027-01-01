import axios, { AxiosError } from 'axios'
import type { AuthClient } from '@/lib/auth/auth-client'

export const api = axios.create({ baseURL: '/api/v1', timeout: 30_000 })

/** Adds the access token to every request, except the few that are public. */
export function connectAuth(auth: AuthClient) {
  api.interceptors.request.use(async (config) => {
    if (auth.isSignedIn()) config.headers.Authorization = `Bearer ${await auth.token()}`
    return config
  })
}

export interface ApiError {
  status: number | undefined
  type: string | undefined
  message: string
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof AxiosError) {
    const body = error.response?.data as { type?: string; title?: string; traceId?: string } | undefined
    // Only messages with one of our own types are written for people.
    const isOurs = body?.type !== undefined && !body.type.startsWith('http')
    const status = error.response?.status
    if (isOurs && body.title) {
      // Unexpected errors carry an ID that finds them in the server log.
      const message = body.traceId ? `${body.title} Reference: ${body.traceId}` : body.title
      return { status, type: body.type, message }
    }
    if (status === 429) return { status, type: undefined, message: 'Too many tries. Wait a minute, then try again.' }
    if (status === undefined) return { status, type: undefined, message: 'Nodbill could not be reached. Check your connection and try again.' }
    return { status, type: undefined, message: 'Something went wrong. Please try again.' }
  }
  return { status: undefined, type: undefined, message: 'Something went wrong. Please try again.' }
}
