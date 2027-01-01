/** The rate and total are empty for people who may not see prices. */
export interface Quote {
  id: string
  version: number
  title: string
  included: string
  notIncluded: string
  hours: number
  hourlyRate: number | null
  currency: string
  total: number | null
  addedWorkingDays: number
  sentBy: string
  sentAt: string
}

export interface QuoteDraft {
  hours: number | null
  addedWorkingDays: number
  included: string
  notIncluded: string
  /** Empty until the draft is saved. */
  revision: string | null
  hourlyRate: number
  currency: string
  total: number | null
  nextVersion: number
  approvers: string[]
}

export interface QuoteDraftInput {
  hours: number
  addedWorkingDays: number
  included: string
  notIncluded: string
}
