import type { Role } from '@/types/role'

export interface Project {
  id: string
  name: string
  customerName: string
  dueDate: string | null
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
