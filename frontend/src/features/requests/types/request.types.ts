export type RequestStatus = 'submitted'
export type RequestSource = 'whatsApp' | 'email' | 'phone' | 'other'

export interface WorkRequest {
  id: string
  title: string
  status: RequestStatus
  projectId: string
  projectName: string
  customerName: string
  createdBy: string
  createdAt: string
}

export interface RequestFile {
  id: string
  name: string
  size: number
  customerCanSee: boolean
  addedBy: string
  addedAt: string
}

export interface RequestDetails extends WorkRequest {
  details: string
  source: RequestSource | null
  files: RequestFile[]
  canAddFiles: boolean
}

export interface RequestInput {
  projectId: string
  title: string
  details: string
  source: RequestSource | null
}
