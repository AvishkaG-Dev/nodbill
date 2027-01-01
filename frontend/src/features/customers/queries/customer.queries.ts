import { queryOptions } from '@tanstack/react-query'
import { organizationKey } from '@/features/organizations'
import { getCustomer, getCustomers } from '../api/customers.api'

const key = (orgId: string) => [...organizationKey(orgId), 'customers'] as const

export const customersQuery = (orgId: string) => queryOptions({ queryKey: key(orgId), queryFn: ({ signal }) => getCustomers(orgId, signal) })
export const customerQuery = (orgId: string, id: string) => queryOptions({ queryKey: [...key(orgId), id], queryFn: ({ signal }) => getCustomer(orgId, id, signal) })
