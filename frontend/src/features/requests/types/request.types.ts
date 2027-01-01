export type RequestStatus = 'submitted' | 'estimating' | 'awaitingDecision' | 'approved' | 'declined'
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
  /** The total of the newest quote. Empty without one, or for people who may not see prices. */
  amount: number | null
  currency: string | null
  /** Empty until the work is approved. */
  number: number | null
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
