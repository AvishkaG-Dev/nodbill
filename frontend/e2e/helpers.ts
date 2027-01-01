import AxeBuilder from '@axe-core/playwright'
import { expect, type Browser, type Page } from '@playwright/test'

export const check = async (page: Page) => expect((await new AxeBuilder({ page }).analyze()).violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(' ')}`)).toEqual([])
export const shot = (page: Page, name: string) => page.screenshot({ path: `test-results/screens/${name}.png`, fullPage: true })
export const phone = async (page: Page, name: string) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await shot(page, name)
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
  await page.setViewportSize({ width: 1440, height: 900 })
}
export async function as(browser: Browser, name: string, path = '/') {
  const page = await (await browser.newContext({ viewport: { width: 1440, height: 900 } })).newPage()
  await page.goto(path)
  await page.getByRole('button', { name: /^(Sign in|Continue to sign in)$/ }).click()
  await page.getByRole('button', { name: new RegExp(`^${name}\\.`) }).click()
  return page
}

/** Chris records a request and sends a quote of these hours. Returns the address of the request. */
export async function sendQuote(chris: Page, title: string, hours: string) {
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
