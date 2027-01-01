import { z } from 'zod'
import type { Task, TaskInput } from '../types/task.types'

export const taskSchema = z.object({
  title: z.string().trim().min(1, 'Enter a name for the task.').max(200, 'Use up to 200 characters.'),
  assigneeId: z.string(),
  dueDate: z.string(),
  plannedHours: z.literal('').or(z.string().trim().regex(/^\d{1,5}(\.\d{1,2})?$/, 'Enter hours such as 16.').refine((value) => Number(value) > 0, 'Enter more than 0 hours, or leave it empty.')),
  shared: z.boolean(),
})
export type TaskForm = z.infer<typeof taskSchema>

export const toForm = (task: Task | undefined): TaskForm => ({
  title: task?.title ?? '',
  assigneeId: task?.assigneeId ?? '',
  dueDate: task?.dueDate ?? '',
  plannedHours: task?.plannedHours?.toString() ?? '',
  shared: task?.shared ?? false,
})
export const toInput = (form: TaskForm): TaskInput => ({
  ...form,
  assigneeId: form.assigneeId || null,
  dueDate: form.dueDate || null,
  plannedHours: form.plannedHours === '' ? null : Number(form.plannedHours),
})
