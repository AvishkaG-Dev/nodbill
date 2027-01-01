import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Browser, type Page } from '@playwright/test'

const check = async (page: Page) => expect((await new AxeBuilder({ page }).analyze()).violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(' ')}`)).toEqual([])
const shot = (page: Page, name: string) => page.screenshot({ path: `test-results/screens/${name}.png`, fullPage: true })
const phone = async (page: Page, name: string) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await shot(page, name)
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
  await page.setViewportSize({ width: 1440, height: 900 })
}
async function as(browser: Browser, name: string, path = '/') {
  const page = await (await browser.newContext({ viewport: { width: 1440, height: 900 } })).newPage()
  await page.goto(path)
  await page.getByRole('button', { name: /^(Sign in|Continue to sign in)$/ }).click()
  await page.getByRole('button', { name: new RegExp(`^${name}\\.`) }).click()
  return page
}

test('AC1, AC3, AC4 and AC5 Chris writes, previews and sends a quote', async ({ browser }) => {
  test.setTimeout(60_000) // One long story with five sign-ins.
  const chris = await as(browser, 'Chris Hale')
  await chris.getByRole('link', { name: 'Requests' }).click()
  await chris.getByRole('button', { name: 'New request' }).click()
  await chris.getByRole('dialog').getByLabel('Project').selectOption('Store refresh, Harbor Books')
  await chris.getByRole('dialog').getByLabel('Request title').fill('Filter orders by month')
  await chris.getByRole('button', { name: 'Save request' }).click()
  await expect(chris.getByRole('heading', { name: 'Next: write the quote' })).toBeVisible()
  await shot(chris, 'request-next-quote')
  await check(chris)
  const address = chris.url()

  await chris.getByRole('link', { name: 'Write quote' }).click()
  await chris.getByRole('button', { name: 'Save and preview' }).click()
  await expect(chris.getByText('Write what the customer gets.')).toBeVisible()
  await chris.getByLabel('Hours').fill('6')
  await expect(chris.getByText('USD 240.00')).toBeVisible()
  await chris.getByLabel('Added working days').fill('1')
  await chris.getByLabel('What is included').fill('A month filter above the order list')
  await chris.getByLabel('What is not included').fill('Scheduled exports')
  await shot(chris, 'write-quote')
  await check(chris)
  await phone(chris, 'phone-write-quote')
  await chris.getByRole('button', { name: 'Save and preview' }).click()
  await expect(chris.getByRole('heading', { name: 'Check, then send' })).toBeVisible()
  await expect(chris.getByText('USD 240.00')).toBeVisible()
  await expect(chris.getByText('Alex Morgan can decide on this quote.')).toBeVisible()
  await shot(chris, 'quote-preview')
  await check(chris)
  await phone(chris, 'phone-quote-preview')

  // Before it is sent, the customer sees no price and no draft.
  const alex = await as(browser, 'Alex Morgan', address)
  await expect(alex.getByText('Estimating')).toBeVisible()
  await expect(alex.getByText('A month filter above the order list')).toHaveCount(0)

  // The same draft is changed in another tab. Sending the old preview is refused and shows the new values.
  const other = await as(browser, 'Chris Hale', `${address}/quote`)
  await other.getByLabel('Hours').fill('7')
  await other.getByRole('button', { name: 'Save and preview' }).click()
  await expect(other.getByText('USD 280.00')).toBeVisible()
  await chris.getByRole('button', { name: 'Send quote' }).click()
  await expect(chris.getByRole('alert')).toContainText('Nothing was sent now')
  await expect(chris.getByText('USD 280.00')).toBeVisible()
  await chris.getByRole('button', { name: 'Send quote' }).click()
  await expect(chris.getByText('Awaiting decision')).toBeVisible()
  await expect(chris.getByText(/Quote version 1, sent/)).toBeVisible()

  await chris.getByRole('link', { name: 'Write a new version' }).click()
  await expect(chris.getByRole('heading', { name: 'Write quote version 2' })).toBeVisible()
  await expect(chris.getByLabel('Hours')).toHaveValue('7')
  await chris.getByLabel('Hours').fill('6')
  await chris.getByRole('button', { name: 'Save and preview' }).click()
  await chris.getByRole('button', { name: 'Send quote' }).click()
  await expect(chris.getByText(/Quote version 2, sent/)).toBeVisible()

  await alex.reload()
  await expect(alex.getByText(/Quote version 2, sent/)).toBeVisible()
  await expect(alex.getByText('USD 240.00', { exact: true })).toBeVisible()
  await expect(alex.getByRole('link', { name: 'Write a new version' })).toHaveCount(0)
  await alex.getByText('Earlier versions (1)').click()
  await expect(alex.getByText('USD 280.00')).toBeVisible()
  await shot(alex, 'customer-quote')
  await check(alex)
  await phone(alex, 'phone-customer-quote')

  const sam = await as(browser, 'Sam Lee', address)
  await expect(sam.getByText(/Quote version 2, sent/)).toBeVisible()
  await expect(sam.getByText(/USD/)).toHaveCount(0)
  await sam.goto(`${address}/quote`)
  await expect(sam.getByRole('heading', { name: 'This page is not available' })).toBeVisible()
})
