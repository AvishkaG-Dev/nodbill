import { api } from '@/lib/api/client'
import type { Customer, CustomerDetails, CustomerInput } from '../types/customer.types'

const base = (orgId: string) => `/orgs/${orgId}/customers`

export const getCustomers = async (orgId: string, signal: AbortSignal) => (await api.get<Customer[]>(base(orgId), { signal })).data
export const getCustomer = async (orgId: string, id: string, signal: AbortSignal) => (await api.get<CustomerDetails>(`${base(orgId)}/${id}`, { signal })).data
export const addCustomer = async (orgId: string, body: CustomerInput) => (await api.post<{ id: string }>(base(orgId), body)).data.id
export const changeCustomer = (orgId: string, id: string, body: CustomerInput) => api.put(`${base(orgId)}/${id}`, body)
