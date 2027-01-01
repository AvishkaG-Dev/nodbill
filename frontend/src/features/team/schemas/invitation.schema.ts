import { z } from 'zod'
import { isCustomer, roles } from '@/types/role'

export const invitationSchema = z
  .object({
    email: z.string().trim().pipe(z.email('Enter an email address, such as name@example.com.')),
    role: z.enum(roles),
    customerId: z.string(),
    projectIds: z.array(z.string()),
  })
  .refine((value) => !isCustomer(value.role) || value.customerId !== '', { path: ['customerId'], message: 'Choose a customer.' })

export type InvitationForm = z.infer<typeof invitationSchema>
