import { api } from '@/lib/api/client'
import type { Task, TaskInput, TaskStatus } from '../types/task.types'

export const getTasks = async (orgId: string, projectId: string | undefined, signal: AbortSignal) => (await api.get<Task[]>(`/orgs/${orgId}/tasks`, { params: { projectId }, signal })).data
export const addTask = (orgId: string, projectId: string, body: TaskInput) => api.post(`/orgs/${orgId}/projects/${projectId}/tasks`, body)
export const changeTask = (orgId: string, taskId: string, body: TaskInput) => api.put(`/orgs/${orgId}/tasks/${taskId}`, body)
export const moveTask = (orgId: string, taskId: string, status: TaskStatus) => api.put(`/orgs/${orgId}/tasks/${taskId}/status`, { status })
export const removeTask = (orgId: string, taskId: string) => api.delete(`/orgs/${orgId}/tasks/${taskId}`)
