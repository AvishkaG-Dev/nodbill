import type { ReactNode } from 'react'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { toApiError } from '@/lib/api/client'

export const EmptyState = ({ title, text, action }: { title: string; text: string; action?: ReactNode }) => (
  <Card className="grid justify-items-start gap-2">
    <h2 className="h2">{title}</h2>
    <p className="text-muted">{text}</p>
    {action}
  </Card>
)

export const LoadError = ({ error, onRetry }: { error: unknown; onRetry: () => void }) => (
  <Card role="alert" className="grid justify-items-start gap-3">
    <h2 className="h2">This did not load</h2>
    <p className="text-muted">{toApiError(error).message}</p>
    <Button variant="second" onClick={onRetry}>Try again</Button>
  </Card>
)

export const Loading = () => <p role="status" className="py-6 text-muted">Loading…</p>

export const ErrorNote = ({ error }: { error: unknown }) =>
  error ? <p role="alert" className="rounded-xl bg-badbg px-4 py-3 text-bad">{toApiError(error).message}</p> : null

export const PageTitle = ({ title, text, action }: { title: string; text?: string | undefined; action?: ReactNode }) => (
  <div className="mb-8 flex flex-wrap items-center justify-between gap-4">
    <div>
      <h1 className="h1">{title}</h1>
      {text && <p className="small mt-1 text-muted">{text}</p>}
    </div>
    {action}
  </div>
)
