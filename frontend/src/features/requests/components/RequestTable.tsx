import { Link } from '@tanstack/react-router'
import { PeopleTable } from '@/components/common/people-table'
import { StatusLabel } from '@/components/common/status-label'
import { changeNumber, formatDate, formatMoney } from '@/lib/utils'
import type { RequestStatus, WorkRequest } from '../types/request.types'

export const statusNames: Record<RequestStatus, string> = { submitted: 'Submitted', estimating: 'Estimating', awaitingDecision: 'Awaiting decision', approved: 'Approved', declined: 'Declined' }
export const statusTones = { submitted: 'wait', estimating: 'wait', awaitingDecision: 'wait', approved: 'ok', declined: 'quiet' } as const

interface Props {
  organizationId: string
  requests: WorkRequest[]
  /** The column that tells requests apart on this page. A project page needs none. */
  show?: 'customer' | 'project'
}

export function RequestTable({ organizationId, requests, show }: Props) {
  return (
    <PeopleTable label="Requests" rows={requests} rowKey={(request) => request.id} columns={[
      { title: 'Request', cell: (request) => <Link to="/$organizationId/requests/$requestId" params={{ organizationId, requestId: request.id }} className="link py-1 font-semibold wrap-anywhere">{request.number !== null && `${changeNumber(request.number)}, `}{request.title}</Link> },
      ...(show === 'customer' ? [{ title: 'Customer', cell: (request: WorkRequest) => <span className="wrap-anywhere">{request.customerName}, {request.projectName}</span> }] : []),
      ...(show === 'project' ? [{ title: 'Project', cell: (request: WorkRequest) => <span className="wrap-anywhere">{request.projectName}</span> }] : []),
      { title: 'Sent', cell: (request) => formatDate(request.createdAt) },
      { title: 'Status', cell: (request) => <StatusLabel tone={statusTones[request.status]}>{statusNames[request.status]}</StatusLabel> },
      ...(requests.some((request) => request.amount !== null) ? [{ title: 'Amount', cell: (request: WorkRequest) => (request.amount === null ? 'No price yet' : formatMoney(request.amount, request.currency ?? '')) }] : []),
    ]} />
  )
}
