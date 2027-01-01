import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test, vi } from 'vitest'
import type { Role } from '@/types/role'
import { sendInvitation } from '../api/team.api'
import { InvitePersonDialog } from '../components/InvitePersonDialog'

vi.mock('../api/team.api', () => ({ sendInvitation: vi.fn(() => Promise.resolve()) }))
beforeEach(() => vi.clearAllMocks())

const customers = [
  { id: 'harbor', name: 'Harbor Books', contactName: null, contactEmail: null, projects: [{ id: 'store', name: 'Store refresh' }] },
  { id: 'fern', name: 'Green Fern Cafe', contactName: null, contactEmail: null, projects: [{ id: 'booking', name: 'Booking site' }] },
]
const show = (role: Role = 'owner') =>
  render(
    <QueryClientProvider client={new QueryClient()}>
      <InvitePersonDialog agency={{ id: 'np', name: 'Northpine Agency', role, customerName: null, projectCount: 2 }} customers={customers} onClose={vi.fn()} />
    </QueryClientProvider>,
  )

test('explains what is missing and sends nothing', async () => {
  show()
  await userEvent.click(screen.getByRole('button', { name: 'Send invitation' }))
  expect(await screen.findByRole('alert')).toHaveTextContent('Enter an email address')
  expect(sendInvitation).not.toHaveBeenCalled()
})

test('a customer gets only projects of that customer, even if others were ticked before', async () => {
  show()
  await userEvent.type(screen.getByLabelText('Email'), 'alex@example.com')
  await userEvent.click(screen.getByLabelText('Booking site'))
  await userEvent.selectOptions(screen.getByLabelText('Level'), 'customerApprover')
  await userEvent.selectOptions(screen.getByLabelText('Customer'), 'harbor')
  expect(screen.queryByLabelText('Booking site')).not.toBeInTheDocument()
  await userEvent.click(screen.getByLabelText('Store refresh'))
  await userEvent.click(screen.getByRole('button', { name: 'Send invitation' }))
  await waitFor(() => expect(sendInvitation).toHaveBeenCalledWith('np', { email: 'alex@example.com', role: 'customerApprover', customerId: 'harbor', projectIds: ['store'] }))
})

test('an admin cannot offer the owner level', () => {
  show('admin')
  expect(screen.queryByRole('option', { name: 'Owner' })).not.toBeInTheDocument()
})
