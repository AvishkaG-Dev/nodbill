import { z } from 'zod'

export const customerSchema = z.object({
  name: z.string().trim().min(1, 'Enter the business name.').max(200, 'Use up to 200 characters.'),
  contactName: z.string().trim().max(200, 'Use up to 200 characters.'),
  contactEmail: z.string().trim().refine((value) => value === '' || z.email().safeParse(value).success, 'Enter an email address, such as name@example.com.'),
})
