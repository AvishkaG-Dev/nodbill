import { api } from '@/lib/api/client'
import { saveFile } from '@/lib/api/download'
import type { RequestDetails, RequestInput, WorkRequest, WorkStep } from '../types/request.types'

const base = (orgId: string) => `/orgs/${orgId}/requests`

export const getRequests = async (orgId: string, projectId: string | undefined, signal: AbortSignal) =>
  (await api.get<WorkRequest[]>(base(orgId), { params: { projectId }, signal })).data
export const getRequest = async (orgId: string, id: string, signal: AbortSignal) => (await api.get<RequestDetails>(`${base(orgId)}/${id}`, { signal })).data
export const submitRequest = async (orgId: string, body: RequestInput) => (await api.post<{ id: string }>(base(orgId), body)).data.id
export const takeStep = (orgId: string, requestId: string, step: WorkStep) => api.post(`${base(orgId)}/${requestId}/${step}`)

export async function uploadFile(orgId: string, requestId: string, file: File) {
  const form = new FormData()
  form.append('file', file)
  // A slow connection needs more than the normal 30 seconds.
  await api.post(`${base(orgId)}/${requestId}/files`, form, { timeout: 300_000 })
}

export const downloadFile = (orgId: string, requestId: string, file: { id: string; name: string }) =>
  saveFile(`${base(orgId)}/${requestId}/files/${file.id}`, file.name)
