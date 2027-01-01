import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Page } from '@playwright/test'
import { server } from './server'

const check = async (page: Page) => expect((await new AxeBuilder({ page }).analyze()).violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(' ')}`)).toEqual([])
const shot = (page: Page, name: string) => page.screenshot({ path: `test-results/screens/${name}.png`, fullPage: true })

test('AC1 to AC4 Pat registers, creates an organization and owns it', async ({ page }) => {
  await page.goto('/')
  await expect(page.getByRole('button', { name: 'Sign in' })).toBeVisible()
  await page.getByRole('button', { name: 'Create an account' }).click()
  await page.getByRole('button', { name: /^Pat Quinn\./ }).click()
  await expect(page.getByRole('heading', { name: 'Welcome to Nodbill' })).toBeVisible()
  await expect(page.getByText('pat@example.com')).toBeVisible()

  await page.getByRole('button', { name: 'Create my organization' }).click()
  await page.getByRole('button', { name: 'Create organization' }).click()
  await expect(page.getByRole('alert')).toHaveText('Enter the name of your organization.')
  await page.getByLabel('Organization name').fill('Quinn Studio')
  await shot(page, 'create-organization')
  await check(page)
  await page.setViewportSize({ width: 390, height: 844 })
  await shot(page, 'phone-create-organization')
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
  await page.setViewportSize({ width: 1440, height: 900 })
  await page.getByRole('button', { name: 'Create organization' }).click()

  await expect(page.getByRole('heading', { name: 'You have no projects yet' })).toBeVisible()
  await shot(page, 'new-organization')
  await check(page)
  // A new owner is led to the first step: a customer, then a project (NB-008).
  await page.getByRole('link', { name: 'Add project' }).click()
  await expect(page.getByRole('heading', { name: 'Add a customer first' })).toBeVisible()
  await page.getByRole('link', { name: 'Go to customers' }).click()
  await expect(page.getByRole('heading', { name: 'Add your first customer' })).toBeVisible()
  await check(page)
  await page.getByRole('link', { name: 'Team' }).click()
  await expect(page.getByRole('row', { name: /Pat Quinn.*Owner/ })).toBeVisible()

  // Coming back opens the organization. The welcome page is only for people without one.
  await page.goto('/onboarding')
  await expect(page.getByRole('heading', { name: 'Projects', exact: true })).toBeVisible()
})

test('AC8 a team member creates their own organization from the menu', async ({ page }) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.getByRole('button', { name: /^Sam Lee\./ }).click()
  await page.getByRole('link', { name: 'Create my organization' }).click()
  await expect(page.getByRole('heading', { name: 'Create your organization' })).toBeVisible()
  await check(page)
  await page.getByLabel('Organization name').fill('Lee Studio')
  await page.getByRole('button', { name: 'Create organization' }).click()
  await expect(page.getByRole('heading', { name: 'You have no projects yet' })).toBeVisible()
  // One per person, so the option is gone. The other organization is still there.
  await expect(page.getByRole('link', { name: 'Create my organization' })).toHaveCount(0)
  await page.getByRole('link', { name: /Switch organization/ }).click()
  await expect(page.getByRole('link', { name: 'Open Northpine Agency' })).toBeVisible()
})

test('AC9 a new person with the invitation link signs in once and is in', async ({ page, browser, request }) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.getByRole('button', { name: /^Nina Ross\./ }).click()
  await page.getByRole('link', { name: 'Team' }).click()
  await page.getByRole('button', { name: 'Invite person' }).click()
  await page.getByLabel('Email', { exact: true }).fill('rae@example.com')
  await page.getByRole('button', { name: 'Send invitation' }).click()
  await expect(page.getByRole('row', { name: /rae@example.com/ })).toBeVisible()
  const inbox = (await (await request.get(`${server}/api/test/inbox`)).json()) as { to: string; link: string }[]

  const rae = await (await browser.newContext()).newPage()
  await rae.goto(inbox.find((email) => email.to === 'rae@example.com')?.link ?? '')
  await expect(rae.getByRole('heading', { name: 'Join Redwood Digital' })).toBeVisible()
  await shot(rae, 'invitation')
  await check(rae)
  await rae.getByRole('button', { name: 'Continue to sign in' }).click()
  await rae.getByRole('button', { name: /^Rae Bell\./ }).click()
  await expect(rae.getByRole('heading', { name: 'Projects', exact: true })).toBeVisible()
  await expect(rae.getByText('Redwood Digital').first()).toBeVisible()
})
