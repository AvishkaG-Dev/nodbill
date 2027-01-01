import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Lock } from 'lucide-react'
import { useId, useState } from 'react'
import { toast } from 'sonner'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { fileInputStyle } from '@/components/ui/field'
import { formatDate, formatSize } from '@/lib/utils'
import { downloadFile, uploadFile } from '../api/requests.api'
import { requestsKey } from '../queries/request.queries'
import { allowedFiles, fileHelp, fileProblem } from '../schemas/request.schema'
import type { RequestDetails } from '../types/request.types'

export function RequestFiles({ organizationId, request, fromCustomer }: { organizationId: string; request: RequestDetails; fromCustomer: boolean }) {
  const client = useQueryClient()
  const inputId = useId()
  const [wrong, setWrong] = useState<string>()
  const upload = useMutation({
    mutationFn: async (files: File[]) => {
      for (const file of files) await uploadFile(organizationId, request.id, file)
    },
    onSuccess: () => toast.success('Files added'),
    // Some files may be saved even when a later one fails.
    onSettled: () => client.invalidateQueries({ queryKey: requestsKey(organizationId) }),
  })
  const download = useMutation({ mutationFn: (file: { id: string; name: string }) => downloadFile(organizationId, request.id, file) })

  return (
    <>
      <h2 className="h2 mt-8 mb-3">Files</h2>
      <Card className="grid gap-4">
        {request.files.length === 0 && <p className="text-muted">No files yet.</p>}
        {request.files.length > 0 && (
          <ul aria-label="Files" className="grid gap-4">
            {request.files.map((file) => (
              <li key={file.id} className="flex flex-wrap items-center justify-between gap-3">
                <div className="min-w-0">
                  <p className="font-semibold wrap-anywhere">{file.name}</p>
                  <p className="small text-muted">{formatSize(file.size)}. Added by {file.addedBy}, {formatDate(file.addedAt)}</p>
                  {!file.customerCanSee && <p className="small mt-1 inline-flex items-center gap-1.5 rounded-lg border border-dashed border-edge px-2 font-semibold"><Lock aria-hidden="true" size={14} />Team only</p>}
                </div>
                <Button variant="second" size="small" aria-label={`Download ${file.name}`} pending={download.isPending && download.variables.id === file.id} onClick={() => download.mutate(file)}>Download</Button>
              </li>
            ))}
          </ul>
        )}
        <ErrorNote error={download.error} />
        {request.canAddFiles && (
          <div className="grid gap-1.5 border-t border-line pt-4">
            <label htmlFor={inputId} className="font-semibold">Add files</label>
            <input
              id={inputId}
              type="file"
              multiple
              accept={allowedFiles}
              disabled={upload.isPending}
              aria-describedby={`${inputId}-note`}
              className={fileInputStyle}
              onChange={(event) => {
                const files = [...(event.target.files ?? [])]
                event.target.value = '' // So the same file can be chosen again after a problem.
                const problem = fileProblem(files)
                setWrong(problem)
                if (!problem && files.length > 0) upload.mutate(files)
              }}
            />
            <p id={`${inputId}-note`} className="small text-muted">{fileHelp} {!fromCustomer && `${request.customerName} does not see files that you add.`}</p>
            {upload.isPending && <p role="status" className="small">Uploading…</p>}
            {wrong && <p role="alert" className="small text-bad">{wrong}</p>}
            <ErrorNote error={upload.error} />
          </div>
        )}
      </Card>
    </>
  )
}
