export type RequestStatus = 'submitted' | 'estimating' | 'awaitingDecision' | 'approved' | 'declined' | 'inProgress' | 'done'
export type WorkStep = 'start' | 'complete' | 'reopen'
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
  doneAt: string | null
  doneBy: string | null
  /** Empty for work that is not done, and for people who may not see invoices. */
  billing: 'ready' | 'invoiced' | null
  invoiceNumber: string | null
  invoiceDate: string | null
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
