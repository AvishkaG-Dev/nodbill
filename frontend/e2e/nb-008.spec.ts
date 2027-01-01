import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Page } from '@playwright/test'
import { server } from './server'

const check = async (page: Page) => expect((await new AxeBuilder({ page }).analyze()).violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(' ')}`)).toEqual([])
const shot = (page: Page, name: string) => page.screenshot({ path: `test-results/screens/${name}.png`, fullPage: true })
const signIn = async (page: Page, name: string) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.getByRole('button', { name: new RegExp(`^${name}\\.`) }).click()
}
/** The page fits a phone without moving sideways. */
const phone = async (page: Page, name: string) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await shot(page, name)
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
  await page.setViewportSize({ width: 1440, height: 900 })
}

test('AC9 Dana adds a customer, creates its project and invites the contact', async ({ page, request }) => {
  await signIn(page, 'Dana Cole')
  await page.getByRole('link', { name: 'Customers', exact: true }).click()
  await expect(page.getByRole('link', { name: /Harbor Books.*Alex Morgan/ })).toBeVisible()
  await shot(page, 'customers')
  await check(page)
  await phone(page, 'phone-customers')
  await page.getByLabel('Search customers').fill('zzz')
  await expect(page.getByText('No customer found')).toBeVisible()
  await page.getByLabel('Search customers').fill('')

  await page.getByRole('button', { name: 'Add customer' }).click()
  const dialog = page.getByRole('dialog')
  await dialog.getByRole('button', { name: 'Add customer' }).click()
  await expect(dialog.getByText('Enter the business name.')).toBeVisible()
  await dialog.getByLabel('Business name').fill('Harbor Books')
  await dialog.getByLabel('Contact person').fill('Lena Park')
  await dialog.getByLabel('Email').fill('lena@parkbakery.example')
  await dialog.getByRole('button', { name: 'Add customer' }).click()
  await expect(dialog.getByRole('alert')).toBeVisible()
  await dialog.getByLabel('Business name').fill('Park Bakery')
  await shot(page, 'add-customer')
  await check(page)
  await dialog.getByRole('button', { name: 'Add customer' }).click()
  await expect(page.getByRole('heading', { name: 'Park Bakery' })).toBeVisible()
  await expect(page.getByText('No projects that you can open yet.')).toBeVisible()

  // The invitation starts with the contact of this customer.
  await page.getByRole('button', { name: 'Invite person' }).click()
  await expect(page.getByRole('dialog').getByLabel('Email', { exact: true })).toHaveValue('lena@parkbakery.example')
  await page.keyboard.press('Escape')

  await page.getByRole('link', { name: 'Add project' }).click()
  await expect(page.getByLabel('Customer', { exact: true }).locator('option:checked')).toHaveText('Park Bakery')
  await page.getByRole('button', { name: 'Add project' }).click()
  await expect(page.getByText('Enter the project name.')).toBeVisible()
  await expect(page.getByText('Enter a rate such as 40.00.')).toBeVisible()
  await page.getByLabel('Project name').fill('Online orders')
  await page.getByLabel('Hourly rate').fill('40')
  await page.getByLabel('Agreed price').fill('1500')
  await page.getByLabel('Agreed scope').fill('An order form for cakes. Delivery is not included.')
  await page.getByLabel('Start date').fill('2027-02-01')
  await page.getByLabel('Due date').fill('2027-01-01')
  await page.getByRole('button', { name: 'Add project' }).click()
  await expect(page.getByText('Choose a date after the start date.')).toBeVisible()
  await page.getByLabel('Due date').fill('2027-03-01')
  await shot(page, 'add-project')
  await check(page)
  await phone(page, 'phone-add-project')
  await page.getByRole('button', { name: 'Add project' }).click()

  // Next step: add people. Then the overview shows what was saved.
  await expect(page.getByRole('heading', { name: 'Online orders' })).toBeVisible()
  await expect(page).toHaveURL(/\/people$/)
  await page.getByRole('navigation', { name: 'Project', exact: true }).getByRole('link', { name: 'Overview' }).click()
  await expect(page.getByText('USD 1,500.00')).toBeVisible()
  await expect(page.getByText(/^1 Feb\w* 2027$/)).toBeVisible()
  await shot(page, 'project-overview')
  await check(page)
  await phone(page, 'phone-project-overview')
  await page.getByRole('link', { name: 'Change details' }).click()
  await page.getByLabel('Agreed price').fill('1800')
  await page.getByRole('button', { name: 'Save changes' }).click()
  await expect(page.getByText('USD 1,800.00')).toBeVisible()

  await page.getByRole('link', { name: 'Customers', exact: true }).click()
  await page.getByRole('link', { name: /Park Bakery.*1 active project/ }).click()
  await expect(page.getByRole('link', { name: 'Online orders' })).toBeVisible()
  await shot(page, 'customer')
  await check(page)
  await phone(page, 'phone-customer')

  await page.getByRole('button', { name: 'Invite person' }).click()
  await page.getByRole('dialog').getByLabel('Online orders').check()
  await page.getByRole('dialog').getByRole('button', { name: 'Send invitation' }).click()
  await expect(page.getByRole('dialog')).toHaveCount(0)
  const inbox = (await (await request.get(`${server}/api/test/inbox`)).json()) as { to: string }[]
  expect(inbox.map((email) => email.to)).toContain('lena@parkbakery.example')
})

test('AC5 and AC7 Sam sees the project without prices and has no customers page', async ({ page }) => {
  await signIn(page, 'Sam Lee')
  await page.getByRole('link', { name: 'Open Northpine Agency' }).click({ timeout: 5000 }).catch(() => undefined)
  await expect(page.getByRole('link', { name: 'Customers', exact: true })).toHaveCount(0)
  await page.getByRole('link', { name: 'Projects', exact: true }).click()
  await page.getByRole('link', { name: /Store refresh/ }).first().click()
  await expect(page.getByText('80 hours')).toBeVisible()
  await expect(page.getByText('Hourly rate')).toHaveCount(0)
  await expect(page.getByText(/USD/)).toHaveCount(0)
  await expect(page.getByRole('link', { name: 'Change details' })).toHaveCount(0)
  await page.goto(page.url().replace(/\/projects\/.*/, '/customers'))
  await expect(page.getByRole('heading', { name: 'This page is not available' })).toBeVisible()
  await expect(page.getByText('Harbor Books')).toHaveCount(0)
  await shot(page, 'customers-not-available')
})
