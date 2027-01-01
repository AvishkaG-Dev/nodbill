import type { Role } from '@/types/role'

export interface ProjectRef {
  id: string
  name: string
}

export interface Person {
  membershipId: string
  name: string
  email: string | null
  role: Role
  customerName: string | null
  projects: ProjectRef[]
  canChange: boolean
}

export interface Customer {
  id: string
  name: string
  projects: ProjectRef[]
}

export interface Invitation {
  id: string
  email: string
  role: Role
  customerName: string | null
  expiresAt: string
}
