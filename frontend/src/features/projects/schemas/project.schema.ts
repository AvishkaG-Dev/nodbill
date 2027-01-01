import { z } from 'zod'
import type { ProjectDetails, ProjectInput } from '../types/project.types'

// The API checks these again and has the last word.
export const currencies = { USD: 'US dollar', EUR: 'Euro', GBP: 'British pound', AUD: 'Australian dollar', CAD: 'Canadian dollar', NZD: 'New Zealand dollar', SGD: 'Singapore dollar', INR: 'Indian rupee', LKR: 'Sri Lankan rupee', AED: 'UAE dirham' }

const number = (message: string) => z.string().trim().regex(/^\d{1,8}(\.\d{1,2})?$/, message)

export const projectSchema = z
  .object({
    customerId: z.string().min(1, 'Choose a customer.'),
    name: z.string().trim().min(1, 'Enter the project name.').max(200, 'Use up to 200 characters.'),
    currency: z.string(),
    hourlyRate: number('Enter a rate such as 40.00.'),
    agreedPrice: z.literal('').or(number('Enter a price such as 3200.00.')),
    agreedScope: z.string().trim().max(4000, 'Use up to 4,000 characters.'),
    startDate: z.string(),
    dueDate: z.string(),
    plannedHours: z.literal('').or(number('Enter hours such as 80.')),
    shareHours: z.boolean(),
  })
  .refine((value) => !value.startDate || !value.dueDate || value.dueDate >= value.startDate, { path: ['dueDate'], message: 'Choose a date after the start date.' })

export type ProjectForm = z.infer<typeof projectSchema>

const money = (value: number | null | undefined) => (value == null ? '' : value.toFixed(2))

export const toForm = (project: ProjectDetails | undefined, customerId: string): ProjectForm => ({
  customerId: project?.customerId ?? customerId,
  name: project?.name ?? '',
  currency: project?.currency ?? 'USD',
  hourlyRate: money(project?.hourlyRate),
  agreedPrice: money(project?.agreedPrice),
  agreedScope: project?.agreedScope ?? '',
  startDate: project?.startDate ?? '',
  dueDate: project?.dueDate ?? '',
  plannedHours: project?.plannedHours?.toString() ?? '',
  shareHours: project?.shareHours ?? false,
})

export const toInput = (form: ProjectForm): ProjectInput => ({
  ...form,
  hourlyRate: Number(form.hourlyRate),
  agreedPrice: form.agreedPrice === '' ? null : Number(form.agreedPrice),
  plannedHours: form.plannedHours === '' ? null : Number(form.plannedHours),
  startDate: form.startDate || null,
  dueDate: form.dueDate || null,
})
