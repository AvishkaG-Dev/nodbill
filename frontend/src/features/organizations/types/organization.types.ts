import type { Role } from '@/types/role'

export interface MyOrganization {
  id: string
  name: string
  role: Role
}

export interface Me {
  id: string
  name: string
  email: string | null
  organizations: MyOrganization[]
}

export interface Organization extends MyOrganization {
  customerName: string | null
  projectCount: number
}

export interface MyInvitation {
  id: string
  organizationName: string
  invitedBy: string
  role: Role
  customerName: string | null
  expiresAt: string
}

export interface InvitationPreview {
  organizationName: string
  invitedBy: string
  email: string
  role: Role
  customerName: string | null
  expiresAt: string
}
