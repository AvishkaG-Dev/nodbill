import type { Role } from '@/types/role'

export interface Project {
  id: string
  name: string
  customerName: string
  dueDate: string | null
}

/** Money and hours are empty when this person may not see them. */
export interface ProjectDetails extends Project {
  customerId: string
  startDate: string | null
  agreedScope: string
  currency: string
  hourlyRate: number | null
  agreedPrice: number | null
  plannedHours: number | null
  shareHours: boolean
  canChange: boolean
  /** The total of all approved extra work. */
  approvedExtras: number | null
}

export interface ProjectInput {
  customerId: string
  name: string
  startDate: string | null
  dueDate: string | null
  agreedScope: string
  currency: string
  hourlyRate: number
  agreedPrice: number | null
  plannedHours: number | null
  shareHours: boolean
}

export interface ProjectPerson {
  membershipId: string
  name: string
  role: Role
  seesAllProjects: boolean
  canRemove: boolean
}

export interface Candidate {
  membershipId: string
  name: string
  role: Role
}
