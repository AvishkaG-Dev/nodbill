import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Browser, type Page } from '@playwright/test'

const northpine = '10000000-0000-4000-8000-000000000001'
const redwood = '10000000-0000-4000-8000-000000000002'
const booking = '20000000-0000-4000-8000-000000000003'

async function signIn(page: Page, name: string) {
  await page.getByRole('button', { name: /^(Sign in|Continue to sign in)$/ }).click()
  await page.getByRole('button', { name: new RegExp(`^${name}\\.`) }).click()
}

async function as(browser: Browser, name: string, path = '/') {
  const page = await (await browser.newContext()).newPage()
  await page.goto(path)
  await signIn(page, name)
  return page
}

const check = async (page: Page) => expect((await new AxeBuilder({ page }).analyze()).violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(' ')}`)).toEqual([])
const shot = (page: Page, name: string) => page.screenshot({ path: `test-results/screens/${name}.png`, fullPage: true })
const projectCards = (page: Page) => page.getByRole('main').getByRole('listitem')

test('AC1 Alex signs in once, sees two agencies and switches', async ({ page }) => {
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible()
  await shot(page, 'sign-in')
  await check(page)
  await signIn(page, 'Alex Morgan')
  await expect(page.getByRole('heading', { name: 'Choose an organization' })).toBeVisible()
  await shot(page, 'choose')
  await check(page)
  await page.getByRole('link', { name: 'Open Northpine Agency' }).click()
  await expect(page.getByRole('heading', { name: 'Hello, Alex' })).toBeVisible()
  await expect(projectCards(page)).toHaveText([/Store refresh/, /Loyalty app/])
  await shot(page, 'customer-home')
  await check(page)
  await page.getByRole('link', { name: /Switch organization/ }).click()
  await page.getByRole('link', { name: 'Open Redwood Digital' }).click()
  await expect(projectCards(page)).toHaveText([/Email campaign/])
  await expect(page.getByText('Store refresh')).toHaveCount(0)
})

test('AC2 Jo cannot find Booking site until added, and loses it at once', async ({ browser }) => {
  const jo = await as(browser, 'Jo Park')
  await expect(projectCards(jo)).toHaveText([/Store refresh/, /Loyalty app/])
  await shot(jo, 'projects-jo')
  await check(jo)
  for (const id of [booking, crypto.randomUUID()]) {
    await jo.goto(`/${northpine}/projects/${id}`)
    await expect(jo.getByRole('heading', { name: 'This page is not available' })).toBeVisible()
    await expect(jo.getByText('Booking site')).toHaveCount(0)
    await expect(jo.getByRole('navigation', { name: 'Workspace' })).toBeVisible()
    await check(jo)
  }

  const chris = await as(browser, 'Chris Hale', `/${northpine}/projects/${booking}`)
  await expect(chris.getByRole('heading', { name: 'Booking site' })).toBeVisible()
  await shot(chris, 'project-people')
  await check(chris)
  await chris.getByRole('button', { name: 'Add person' }).click()
  await chris.getByLabel('Jo Park, team member').check()
  await shot(chris, 'add-people')
  await check(chris)
  await chris.getByRole('button', { name: 'Add to project' }).click()
  await expect(chris.getByRole('row', { name: /Jo Park/ })).toBeVisible()

  await jo.goto(`/${northpine}/projects`)
  await expect(projectCards(jo)).toHaveCount(3)
  await jo.getByRole('link', { name: /Booking site/ }).click()
  await expect(jo.getByRole('heading', { name: 'Booking site' })).toBeVisible()
  await expect(jo.getByRole('button', { name: /Add person|Remove/ })).toHaveCount(0)

  await chris.getByRole('button', { name: 'Remove Jo Park' }).click()
  await chris.getByRole('button', { name: 'Remove from project' }).click()
  await expect(chris.getByRole('row', { name: /Jo Park/ })).toHaveCount(0)
  await jo.reload()
  await expect(jo.getByRole('heading', { name: 'This page is not available' })).toBeVisible()
})

test('AC3 and AC4 Kim has no agency, then joins by invitation once', async ({ browser, request }) => {
  const kim = await as(browser, 'Kim Reyes')
  await expect(kim.getByRole('heading', { name: 'Welcome to Nodbill' })).toBeVisible()
  await shot(kim, 'no-workspace')
  await check(kim)

  const dana = await as(browser, 'Dana Cole', `/${northpine}/team`)
  await dana.getByRole('button', { name: 'Invite person' }).click()
  await dana.getByLabel('Email').fill('kim@example.com')
  await dana.getByLabel('Loyalty app').check()
  await shot(dana, 'invite-person')
  await check(dana)
  await dana.getByRole('button', { name: 'Send invitation' }).click()
  await expect(dana.getByRole('row', { name: /kim@example.com/ })).toBeVisible()
  await shot(dana, 'team')
  await check(dana)

  const inbox = (await (await request.get('http://localhost:5081/api/test/inbox')).json()) as { to: string; link: string }[]
  const link = inbox.find((email) => email.to === 'kim@example.com')?.link ?? ''

  const jo = await as(browser, 'Jo Park', link)
  await expect(jo).not.toHaveURL(/#/)
  await jo.getByRole('button', { name: 'Join Northpine Agency' }).click()
  await expect(jo.getByRole('heading', { name: 'This invitation is for another person' })).toBeVisible()
  await shot(jo, 'invitation-wrong-person')

  // Kim never needs the link: the invitation is found by email.
  await kim.getByRole('button', { name: 'Check again' }).click()
  await expect(kim.getByText('Dana Cole invited you to Northpine Agency as team member.')).toBeVisible()
  await expect(kim.getByRole('button', { name: 'Create my organization' })).toHaveCount(0)
  await kim.getByRole('button', { name: 'Not now' }).click()
  await expect(kim.getByRole('button', { name: 'Create my organization' })).toBeVisible()
  await kim.getByRole('button', { name: 'Check again' }).click()
  await shot(kim, 'invitation')
  await check(kim)
  await kim.getByRole('button', { name: 'Join Northpine Agency' }).click()
  await expect(projectCards(kim)).toHaveText([/Loyalty app/])

  await kim.goto(link)
  await expect(kim.getByRole('heading', { name: 'This invitation no longer works' })).toBeVisible()

  await dana.reload()
  await dana.getByRole('button', { name: 'Change Kim Reyes' }).click()
  await shot(dana, 'change-person')
  await dana.getByRole('button', { name: 'Remove from organization' }).click()
  await dana.getByRole('button', { name: 'Remove from organization' }).click()
  await expect(dana.getByRole('row', { name: /Kim Reyes/ })).toHaveCount(0)
  await kim.goto(`/${northpine}/projects`)
  await expect(kim.getByRole('heading', { name: 'This page is not available' })).toBeVisible()
})

test('AC5 a link into another agency asks before switching', async ({ browser }) => {
  const alex = await as(browser, 'Alex Morgan')
  await alex.getByRole('link', { name: 'Open Northpine Agency' }).click()
  await expect(alex.getByRole('heading', { name: 'Hello, Alex' })).toBeVisible()
  await alex.goto(`/${redwood}/portal`)
  await expect(alex.getByRole('heading', { name: 'This link belongs to Redwood Digital' })).toBeVisible()
  await shot(alex, 'other-agency')
  await check(alex)
  await alex.getByRole('link', { name: 'Stay here' }).click()
  await expect(projectCards(alex)).toHaveCount(2)
  await alex.goto(`/${redwood}/portal`)
  await alex.getByRole('link', { name: 'Switch to Redwood Digital' }).click()
  await expect(projectCards(alex)).toHaveText([/Email campaign/])
})

test('AC6 other levels cannot open the team page', async ({ browser }) => {
  for (const name of ['Sam Lee', 'Robin Shah']) {
    const page = await as(browser, name, `/${northpine}/team`)
    await expect(page.getByRole('heading', { name: 'This page is not available' })).toBeVisible()
    await expect(page.getByRole('link', { name: 'Team' })).toHaveCount(0)
  }
})

test('AC8 phone, keyboard and dark mode', async ({ browser }) => {
  const context = await browser.newContext({ viewport: { width: 390, height: 844 }, hasTouch: true })
  const page = await context.newPage()
  await page.goto('/')
  await shot(page, 'phone-sign-in')
  await signIn(page, 'Dana Cole')
  await expect(projectCards(page)).toHaveCount(3)
  await shot(page, 'phone-projects')
  await page.getByRole('button', { name: 'Menu' }).focus()
  await page.keyboard.press('Enter')
  await shot(page, 'phone-menu')
  await check(page)
  await page.keyboard.press('Escape')
  await expect(page.getByRole('button', { name: 'Menu' })).toBeFocused()
  await page.getByRole('button', { name: 'Colors' }).focus()
  await page.keyboard.press('Enter')
  await page.getByRole('menuitemradio', { name: 'Dark' }).focus()
  await page.keyboard.press('Enter')
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark')
  await page.goto(`/${northpine}/team`)
  await expect(page.getByRole('heading', { name: 'Team' })).toBeVisible()
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark')
  await shot(page, 'phone-team-dark')
  await check(page)
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
  await page.setViewportSize({ width: 1440, height: 900 })
  await shot(page, 'team-dark')
  await check(page)
})
