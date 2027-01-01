import { api } from '@/lib/api/client'
import type { RequestDetails, RequestInput, WorkRequest } from '../types/request.types'

const base = (orgId: string) => `/orgs/${orgId}/requests`

export const getRequests = async (orgId: string, projectId: string | undefined, signal: AbortSignal) =>
  (await api.get<WorkRequest[]>(base(orgId), { params: { projectId }, signal })).data
export const getRequest = async (orgId: string, id: string, signal: AbortSignal) => (await api.get<RequestDetails>(`${base(orgId)}/${id}`, { signal })).data
export const submitRequest = async (orgId: string, body: RequestInput) => (await api.post<{ id: string }>(base(orgId), body)).data.id

export async function uploadFile(orgId: string, requestId: string, file: File) {
  const form = new FormData()
  form.append('file', file)
  // A slow connection needs more than the normal 30 seconds.
  await api.post(`${base(orgId)}/${requestId}/files`, form, { timeout: 300_000 })
}

/** A normal link cannot carry the access token, so the file is loaded first and then handed to the browser to save. */
export async function downloadFile(orgId: string, requestId: string, file: { id: string; name: string }) {
  const { data } = await api.get<Blob>(`${base(orgId)}/${requestId}/files/${file.id}`, { responseType: 'blob', timeout: 300_000 })
  const url = URL.createObjectURL(data)
  const link = Object.assign(document.createElement('a'), { href: url, download: file.name })
  link.click()
  // Some browsers start the download a moment after the click.
  setTimeout(() => URL.revokeObjectURL(url), 10_000)
}
