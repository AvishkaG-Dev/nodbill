import type { Role } from '@/types/role'

export interface Person {
  membershipId: string
  name: string
  email: string | null
  role: Role
  customerName: string | null
  projects: { id: string; name: string }[]
  canChange: boolean
}

export interface Invitation {
  id: string
  email: string
  role: Role
  customerName: string | null
  expiresAt: string
}
