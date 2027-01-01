import { Link, useRouter, type ErrorComponentProps } from '@tanstack/react-router'
import type { ReactNode } from 'react'
import { Button } from '@/components/ui/button'
import { toApiError } from '@/lib/api/client'
import { LoadError } from './states'

/** The same page whether something is hidden or does not exist. */
export const NotAvailable = () => (
  <div className="grid max-w-[560px] justify-items-start gap-4">
    <h1 className="h1">This page is not available</h1>
    <p className="text-muted">The link may be wrong, or you may not have access. If you think you should, ask your manager.</p>
    <Button asChild><Link to="/">Go to my home page</Link></Button>
  </div>
)

/** For pages outside the menu and top bar, which already have a main area. */
export const Alone = ({ children }: { children: ReactNode }) => <main className="mx-auto max-w-[560px] px-4 py-16">{children}</main>
export const NotAvailableAlone = () => <Alone><NotAvailable /></Alone>

export function PageError({ error }: ErrorComponentProps) {
  const router = useRouter()
  const { status } = toApiError(error)
  return status === 404 || status === 403 ? <NotAvailable /> : <LoadError error={error} onRetry={() => void router.invalidate()} />
}
export const PageErrorAlone = (props: ErrorComponentProps) => <Alone><PageError {...props} /></Alone>
