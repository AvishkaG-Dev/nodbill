import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQueryClient, useSuspenseQuery } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Dialog } from '@/components/ui/dialog'
import { Field, fileInputStyle, inputStyle } from '@/components/ui/field'
import type { Organization } from '@/features/organizations'
import { projectsQuery } from '@/features/projects'
import { isCustomer } from '@/types/role'
import { submitRequest, uploadFile } from '../api/requests.api'
import { requestsKey } from '../queries/request.queries'
import { allowedFiles, fileHelp, fileProblem, requestSchema, type RequestForm } from '../schemas/request.schema'

interface Props {
  organization: Organization
  /** Starts with this project. */
  projectId?: string | undefined
  onClose: () => void
}

export function NewRequestDialog({ organization, projectId, onClose }: Props) {
  const { data: projects } = useSuspenseQuery(projectsQuery(organization.id))
  const client = useQueryClient()
  const navigate = useNavigate()
  const fromCustomer = isCustomer(organization.role)
  const [files, setFiles] = useState<File[]>([])
  const wrongFile = fileProblem(files)
  const form = useForm<RequestForm>({
    resolver: zodResolver(requestSchema),
    defaultValues: { projectId: projectId ?? (projects.length === 1 ? (projects[0]?.id ?? '') : ''), title: '', details: '', source: '' },
  })
  const errors = form.formState.errors
  const send = useMutation({
    mutationFn: async (value: RequestForm) => {
      const requestId = await submitRequest(organization.id, { ...value, source: value.source || null })
      // The request is saved now. A file that fails must not make the person send it twice.
      const failed: string[] = []
      for (const file of files) await uploadFile(organization.id, requestId, file).catch(() => failed.push(file.name))
      return { requestId, failed }
    },
    onSuccess: async ({ requestId, failed }) => {
      await client.invalidateQueries({ queryKey: requestsKey(organization.id) })
      toast.success(fromCustomer ? 'Your request was sent' : 'The request was saved')
      if (failed.length > 0) toast.error(`Not uploaded: ${failed.join(', ')}. You can add them again here.`, { duration: 15_000 })
      onClose()
      await navigate({ to: '/$organizationId/requests/$requestId', params: { organizationId: organization.id, requestId } })
    },
  })

  return (
    <Dialog
      title="New request"
      description={fromCustomer ? `${organization.name} will reply with a price before any work starts.` : 'Save what the customer asked for. The customer can see this.'}
      agency={organization.name}
      onClose={onClose}
    >
      <form onSubmit={(event) => void form.handleSubmit((value) => { if (!wrongFile) send.mutate(value) })(event)} className="grid gap-5" noValidate>
        <Field label="Project" error={errors.projectId?.message}>
          {(props) => (
            <select {...props} {...form.register('projectId')} className={inputStyle}>
              <option value="">Choose a project</option>
              {projects.map((project) => <option key={project.id} value={project.id}>{fromCustomer ? project.name : `${project.name}, ${project.customerName}`}</option>)}
            </select>
          )}
        </Field>
        <Field label={fromCustomer ? 'What do you need?' : 'Request title'} error={errors.title?.message}>
          {(props) => <input {...props} {...form.register('title')} autoComplete="off" className={inputStyle} />}
        </Field>
        <Field label={fromCustomer ? 'Tell us more (optional)' : 'What did they ask for? (optional)'} error={errors.details?.message} help={fromCustomer ? undefined : 'Paste the chat or email as it is.'}>
          {(props) => <textarea {...props} {...form.register('details')} rows={4} className={`${inputStyle} py-2.5`} />}
        </Field>
        <Field label="Files (optional)" error={wrongFile} help={fromCustomer ? fileHelp : `${fileHelp} Only your team sees files that you add.`}>
          {(props) => <input {...props} type="file" multiple accept={allowedFiles} onChange={(event) => setFiles([...(event.target.files ?? [])])} className={fileInputStyle} />}
        </Field>
        {!fromCustomer && (
          <Field label="Where did this request come from? (optional)">
            {(props) => (
              <select {...props} {...form.register('source')} className={inputStyle}>
                <option value="">Not set</option>
                <option value="whatsApp">WhatsApp</option>
                <option value="email">Email</option>
                <option value="phone">Phone</option>
                <option value="other">Other</option>
              </select>
            )}
          </Field>
        )}
        <ErrorNote error={send.error} />
        <div className="flex flex-wrap gap-3">
          <Button type="submit" pending={send.isPending}>{fromCustomer ? 'Send request' : 'Save request'}</Button>
          <Button variant="second" onClick={onClose}>Cancel</Button>
        </div>
      </form>
    </Dialog>
  )
}
