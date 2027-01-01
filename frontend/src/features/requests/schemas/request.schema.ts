import { z } from 'zod'

// The API checks these again and has the last word.
export const allowedFiles = '.pdf,.png,.jpg,.jpeg,.gif,.webp,.txt,.csv,.docx,.xlsx,.pptx'
export const fileHelp = 'PDF, images, text, CSV, Word, Excel or PowerPoint. Up to 10 MB each, 10 files.'
const maxBytes = 10 * 1024 * 1024
const maxFiles = 10

/** What is wrong with these files, in words, or nothing. */
export function fileProblem(files: File[]): string | undefined {
  if (files.length > maxFiles) return 'Choose up to 10 files.'
  for (const { name, size } of files) {
    const ending = /\.[^.]+$/.exec(name.toLowerCase())?.[0]
    if (!ending || !allowedFiles.split(',').includes(ending)) return `${name} is a type of file that is not allowed.`
    if (size === 0) return `${name} is empty.`
    if (size > maxBytes) return `${name} is larger than 10 MB.`
  }
  return undefined
}

export const requestSchema = z.object({
  projectId: z.string().min(1, 'Choose a project.'),
  title: z.string().trim().min(1, 'Enter a short title.').max(200, 'Use up to 200 characters.'),
  details: z.string().trim().max(8000, 'Use up to 8,000 characters.'),
  source: z.enum(['', 'whatsApp', 'email', 'phone', 'other']),
})

export type RequestForm = z.infer<typeof requestSchema>
