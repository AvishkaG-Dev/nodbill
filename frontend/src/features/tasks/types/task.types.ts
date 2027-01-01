export type TaskStatus = 'toDo' | 'inProgress' | 'done'
export const taskStatusNames: Record<TaskStatus, string> = { toDo: 'To do', inProgress: 'In progress', done: 'Done' }

/** A customer gets no person and no hours. Team members get their own used hours. */
export interface Task {
  id: string
  projectId: string
  projectName: string
  title: string
  status: TaskStatus
  dueDate: string | null
  shared: boolean
  assigneeId: string | null
  assignee: string | null
  plannedHours: number | null
  usedHours: number | null
  mine: boolean
}

export interface TaskInput {
  title: string
  assigneeId: string | null
  dueDate: string | null
  plannedHours: number | null
  shared: boolean
}
