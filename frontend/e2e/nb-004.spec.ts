import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Browser, type Page } from '@playwright/test'
import { server } from './server'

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

/** Chris records a request and sends a quote of these hours. Returns the address of the request. */
async function sendQuote(chris: Page, title: string, hours: string) {
  await chris.getByRole('link', { name: 'Requests' }).click()
  await chris.getByRole('button', { name: 'New request' }).click()
  await chris.getByRole('dialog').getByLabel('Project').selectOption('Store refresh, Harbor Books')
  await chris.getByRole('dialog').getByLabel('Request title').fill(title)
  await chris.getByRole('button', { name: 'Save request' }).click()
  await expect(chris.getByRole('heading', { name: 'Next: write the quote' })).toBeVisible()
  const address = chris.url()
  await chris.getByRole('link', { name: 'Write quote' }).click()
  await chris.getByLabel('Hours').fill(hours)
  await chris.getByLabel('Added working days').fill('1')
  await chris.getByLabel('What is included').fill('An Excel file of filtered orders')
  await chris.getByRole('button', { name: 'Save and preview' }).click()
  await chris.getByRole('button', { name: 'Send quote' }).click()
  await expect(chris.getByText(/Quote version 1, sent/)).toBeVisible()
  return address
}

test('AC1, AC4, AC6 and AC7 Alex approves and gets a number, a date and a receipt', async ({ browser, request }) => {
  test.setTimeout(60_000) // One long story with four sign-ins.
  const chris = await as(browser, 'Chris Hale')
  const address = await sendQuote(chris, 'Export orders to Excel', '6')
  await expect(chris.getByText('Harbor Books decides on this quote.')).toBeVisible()
  await expect(chris.getByRole('button', { name: /^Approve/ })).toHaveCount(0)

  const alex = await as(browser, 'Alex Morgan', address.replace(/requests.*/, 'portal'))
  await expect(alex.getByRole('heading', { name: 'Waiting for your decision' })).toBeVisible()
  await shot(alex, 'customer-home-waiting')
  await check(alex)
  await phone(alex, 'phone-customer-home-waiting')
  await alex.getByRole('link', { name: 'Read the quote for Export orders to Excel' }).click()
  await expect(alex.getByText('You are deciding as Alex Morgan.')).toBeVisible()
  await shot(alex, 'decide')
  await check(alex)
  await phone(alex, 'phone-decide')
  await alex.getByRole('button', { name: 'Approve USD 240.00' }).click()
  await expect(alex.getByRole('heading', { name: 'This work is approved' })).toBeVisible()
  await expect(alex.getByText('1 Mar 2027')).toBeVisible()
  await expect(alex.getByRole('button', { name: /^Approve/ })).toHaveCount(0)
  await shot(alex, 'approved')
  await check(alex)
  await phone(alex, 'phone-approved')

  const [receipt] = await Promise.all([alex.waitForEvent('download'), alex.getByRole('button', { name: 'Download receipt (PDF)' }).click()])
  expect(receipt.suggestedFilename()).toMatch(/^CR-\d\d receipt\.pdf$/)
  const number = receipt.suggestedFilename().slice(0, 5)

  await chris.reload()
  await expect(chris.getByText('The work can start.')).toBeVisible()
  await expect(chris.getByRole('link', { name: /new version/ })).toHaveCount(0)
  await chris.getByRole('link', { name: 'Projects' }).click()
  await chris.getByRole('link', { name: /Store refresh/ }).click()
  await expect(chris.getByText('USD 3,440.00')).toBeVisible()
  await shot(chris, 'project-with-extra-work')
  await check(chris)
  await chris.getByRole('link', { name: 'Extra work' }).click()
  await expect(chris.getByRole('link', { name: `${number}, Export orders to Excel` })).toBeVisible()

  const sam = await as(browser, 'Sam Lee', address)
  await expect(sam.getByRole('heading', { name: 'This work is approved' })).toBeVisible()
  await expect(sam.getByText(/USD/)).toHaveCount(0)
  await expect(sam.getByRole('button', { name: /receipt/ })).toHaveCount(0)

  const emails = async () => JSON.stringify(await (await request.get(`${server}/api/test/notifications`)).json())
  await expect.poll(emails, { timeout: 15_000 }).toContain(`Your approval of ${number}: Export orders to Excel`)
  expect(await emails()).toContain('sent you a price: Export orders to Excel')
})

test('AC3 and AC5 a changed quote is not approved, and a decline keeps its comment', async ({ browser }) => {
  test.setTimeout(60_000)
  const chris = await as(browser, 'Chris Hale')
  const address = await sendQuote(chris, 'Gift wrapping', '3')
  const alex = await as(browser, 'Alex Morgan', address)
  await expect(alex.getByRole('button', { name: 'Approve USD 120.00' })).toBeVisible()

  // Chris sends version 2 while Alex still looks at version 1.
  await chris.getByRole('link', { name: 'Write a new version' }).click()
  await chris.getByLabel('Hours').fill('4')
  await chris.getByRole('button', { name: 'Save and preview' }).click()
  await chris.getByRole('button', { name: 'Send quote' }).click()
  await expect(chris.getByText(/Quote version 2, sent/)).toBeVisible()
  await alex.getByRole('button', { name: 'Approve USD 120.00' }).click()
  await expect(alex.getByText(/There is a newer version of this quote/).first()).toBeVisible()
  await expect(alex.getByRole('button', { name: 'Approve USD 160.00' })).toBeVisible()
  await expect(alex.getByRole('heading', { name: 'This work is approved' })).toHaveCount(0)

  await alex.getByRole('button', { name: 'Decline' }).click()
  await expect(alex.getByLabel('What should change? (optional)')).toBeFocused()
  await alex.getByLabel('What should change? (optional)').fill('Only for orders above USD 50, please.')
  await shot(alex, 'decline')
  await check(alex)
  await phone(alex, 'phone-decline')
  await alex.getByRole('button', { name: 'Decline this quote' }).click()
  await expect(alex.getByRole('heading', { name: /^Declined by Alex Morgan/ })).toBeVisible()
  await shot(alex, 'declined')
  await check(alex)

  await chris.reload()
  await expect(chris.getByText('Only for orders above USD 50, please.')).toBeVisible()
  await chris.getByRole('link', { name: 'Write a new version' }).click()
  await expect(chris.getByRole('heading', { name: 'Write quote version 3' })).toBeVisible()
})
