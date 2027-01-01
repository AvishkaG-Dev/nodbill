import type { Role } from '@/types/role'

export interface ProjectRef {
  id: string
  name: string
}

export interface Customer {
  id: string
  name: string
  contactName: string | null
  contactEmail: string | null
  projects: ProjectRef[]
}

export interface CustomerDetails extends Omit<Customer, 'projects'> {
  projects: (ProjectRef & { dueDate: string | null })[]
  people: { membershipId: string; name: string; email: string | null; role: Role; projects: ProjectRef[] }[]
}

export interface CustomerInput {
  name: string
  contactName: string
  contactEmail: string
}
