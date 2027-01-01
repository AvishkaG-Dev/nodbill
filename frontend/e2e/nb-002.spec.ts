import { readFileSync } from 'node:fs'
import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Browser, type Page } from '@playwright/test'
import { server } from './server'

const requestsApi = `${server}/api/v1/orgs/10000000-0000-4000-8000-000000000001/requests`
const check = async (page: Page) => expect((await new AxeBuilder({ page }).analyze()).violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(' ')}`)).toEqual([])
const shot = (page: Page, name: string) => page.screenshot({ path: `test-results/screens/${name}.png`, fullPage: true })
const phone = async (page: Page, name: string) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await shot(page, name)
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
  await page.setViewportSize({ width: 1440, height: 900 })
}
async function as(browser: Browser, name: string) {
  const page = await (await browser.newContext({ viewport: { width: 1440, height: 900 } })).newPage()
  await page.goto('/')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.getByRole('button', { name: new RegExp(`^${name}\\.`) }).click()
  return page
}
const text = (name: string, content: string) => ({ name, mimeType: 'text/plain', buffer: Buffer.from(content) })

test('AC1, AC3 and AC8 Alex asks with a file, Chris adds a team file', async ({ browser }) => {
  const alex = await as(browser, 'Alex Morgan')
  await alex.getByRole('link', { name: 'Open Northpine Agency' }).click()
  await alex.getByRole('button', { name: 'New request' }).click()
  const dialog = alex.getByRole('dialog')
  await dialog.getByRole('button', { name: 'Send request' }).click()
  await expect(dialog.getByText('Choose a project.')).toBeVisible()
  await dialog.getByLabel('Project').selectOption('Store refresh')
  await dialog.getByLabel('What do you need?').fill('Export orders to Excel')
  await dialog.getByLabel('Tell us more').fill('Only the filtered ones, not everything.')
  await dialog.getByLabel('Files').setInputFiles(text('page.html', 'x'))
  await expect(dialog.getByText('page.html is a type of file that is not allowed.')).toBeVisible()
  await dialog.getByLabel('Files').setInputFiles([text('orders.csv', 'order,total'), text('notes.txt', 'hello')])
  await shot(alex, 'customer-new-request')
  await check(alex)
  await phone(alex, 'phone-customer-new-request')
  // The second upload fails once. The request and the first file stay.
  await alex.route('**/files', async (route) => (route.request().postData()?.includes('notes.txt') ? route.abort() : route.continue()))
  await dialog.getByRole('button', { name: 'Send request' }).click()
  await expect(alex.getByRole('heading', { name: 'Export orders to Excel' })).toBeVisible()
  await expect(alex.getByText(/Not uploaded: notes.txt/)).toBeVisible()
  await expect(alex.getByRole('list', { name: 'Files' }).getByRole('listitem')).toHaveText([/orders.csv/])
  await alex.unroute('**/files')
  await alex.getByLabel('Add files').setInputFiles(text('notes.txt', 'hello'))
  await expect(alex.getByRole('list', { name: 'Files' }).getByRole('listitem')).toHaveText([/orders.csv/, /notes.txt/])
  await shot(alex, 'customer-request')
  await check(alex)

  const chris = await as(browser, 'Chris Hale')
  await chris.getByRole('link', { name: 'Requests' }).click()
  await expect(chris.getByRole('heading', { name: 'Requests', exact: true })).toBeVisible()
  await shot(chris, 'requests')
  await check(chris)
  await phone(chris, 'phone-requests')
  await chris.getByRole('link', { name: 'Export orders to Excel' }).click()
  const [download] = await Promise.all([chris.waitForEvent('download'), chris.getByRole('button', { name: 'Download orders.csv' }).click()])
  expect(download.suggestedFilename()).toBe('orders.csv')
  expect(readFileSync(await download.path(), 'utf8')).toBe('order,total')
  await chris.getByLabel('Add files').setInputFiles(text('internal-costs.txt', 'secret'))
  await expect(chris.getByText('Team only')).toBeVisible()
  await shot(chris, 'request')
  await check(chris)
  await phone(chris, 'phone-request')

  await alex.reload()
  await expect(alex.getByText('orders.csv')).toBeVisible()
  await expect(alex.getByText('internal-costs')).toHaveCount(0)
  await alex.getByRole('link', { name: 'Home' }).click()
  await expect(alex.getByRole('heading', { name: 'Recent requests' })).toBeVisible()
})

test('AC2 and AC5 a manager records a request that Sam reads and Jo cannot find', async ({ browser }) => {
  const chris = await as(browser, 'Chris Hale')
  await chris.getByRole('link', { name: 'Projects' }).click()
  await chris.getByRole('link', { name: /Booking site/ }).click()
  await chris.getByRole('link', { name: 'Extra work' }).click()
  await expect(chris.getByText('Nobody asked for extra work on this project yet.')).toBeVisible()
  await chris.getByRole('button', { name: 'New request' }).click()
  const dialog = chris.getByRole('dialog')
  await expect(dialog.getByLabel('Project').locator('option:checked')).toHaveText('Booking site, Green Fern Cafe')
  await dialog.getByLabel('Request title').fill('Booking reminders')
  await dialog.getByLabel('Where did this request come from?').selectOption('WhatsApp')
  await shot(chris, 'new-request')
  await check(chris)
  await dialog.getByRole('button', { name: 'Save request' }).click()
  await expect(chris.getByText(/The customer asked by WhatsApp/)).toBeVisible()

  const sam = await as(browser, 'Sam Lee')
  await sam.goto(chris.url())
  await expect(sam.getByRole('heading', { name: 'Booking reminders' })).toBeVisible()
  await expect(sam.getByLabel('Add files')).toHaveCount(0)
  await sam.getByRole('link', { name: 'Requests' }).first().click()
  await expect(sam.getByRole('heading', { name: 'Requests' })).toBeVisible()
  await expect(sam.getByRole('button', { name: 'New request' })).toHaveCount(0)

  const jo = await as(browser, 'Jo Park')
  await jo.goto(chris.url())
  await expect(jo.getByRole('heading', { name: 'This page is not available' })).toBeVisible()
  await expect(jo.getByText('Booking reminders')).toHaveCount(0)
})

test('AC6 a file over the limit is refused by the real server', async ({ request }) => {
  const { token } = (await (await request.post(`${server}/api/test/token/alex`)).json()) as { token: string }
  const headers = { Authorization: `Bearer ${token}` }
  const [first] = (await (await request.get(requestsApi, { headers })).json()) as { id: string }[]
  const upload = request.post(`${requestsApi}/${first?.id}/files`, { headers, multipart: { file: { name: 'big.pdf', mimeType: 'application/pdf', buffer: Buffer.alloc(12 * 1024 * 1024) } } })
  // The server refuses early and closes the connection, so the answer may not arrive. Either way, nothing is kept.
  const status = await upload.then((answer) => answer.status()).catch(() => 'closed')
  expect([400, 413, 'closed']).toContain(status)
  const after = await request.get(`${requestsApi}/${first?.id}`, { headers })
  expect(after.status()).toBe(200)
  expect(await after.text()).not.toContain('big.pdf')
})
