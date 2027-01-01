export type HoursLevel = 'ok' | 'low' | 'full' | 'over'

/** Hours are empty for people who may not see the total, and without agreed hours. */
export interface ProjectTime {
  plannedHours: number | null
  usedHours: number | null
  hoursLeft: number | null
  hoursOver: number | null
  level: HoursLevel | null
  dueDate: string | null
  workingDaysLeft: number | null
  extraWork: ExtraWorkTime[]
}

export interface ExtraWorkTime {
  requestId: string
  number: number
  title: string
  plannedHours: number
  usedHours: number
}

export interface ProjectHours {
  projectId: string
  projectName: string
  customerName: string
  plannedHours: number
  usedHours: number
  hoursLeft: number
  hoursOver: number
  level: HoursLevel
}

export interface TimeEntry {
  id: string
  projectId: string
  projectName: string
  work: string
  person: string
  hours: number
  date: string
  note: string
  canRemove: boolean
}

/** An entry belongs to exactly one of these. */
export type Work = { taskId: string; requestId?: never; title: string } | { requestId: string; taskId?: never; title: string }

export interface TimeInput {
  taskId: string | null
  requestId: string | null
  hours: number
  date: string
  note: string
}
