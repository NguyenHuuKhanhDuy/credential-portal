import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from './helpers'

// The design only exists in Vietnamese, so English is not compared pixel by pixel. These checks make sure the English
// build of every screen is complete (no raw translation keys) and does not break the layout (no overflow / clipping).

const RAW_KEY =
  /\b(users|roles|audit|security|settings|errors|auth|staff|common|nav)\.[a-z][A-Za-z]*(\.[A-Za-z]+)*\b/

async function useEnglish(page: Page): Promise<void> {
  await page.addInitScript(() => localStorage.setItem('portal.lang', 'en'))
  await page.route('**/me', async (route) => {
    const response = await route.fetch()
    const body = await response.json()
    if (body?.data?.preferences) {
      body.data.preferences.language = 'en'
    }
    await route.fulfill({ response, json: body })
  })
}

async function signInEnglish(page: Page): Promise<void> {
  await page.goto('/login')
  await page.getByLabel('Company email').fill(ADMIN_EMAIL)
  await page.locator('#login-password').fill(ADMIN_PASSWORD)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page).toHaveURL(/\/admin\//)
}

/** Fails when the page scrolls sideways, when a control clips its own text, or when a translation key leaks through. */
async function expectCleanLayout(page: Page, label: string): Promise<void> {
  await page.evaluate(() => document.fonts.ready)
  const report = await page.evaluate(() => {
    const clipped: string[] = []
    document
      .querySelectorAll<HTMLElement>(
        '.ui-btn, .ui-badge, .ui-tab, .ui-seg__item, .ui-nav__item, th, .ui-menu__item, label',
      )
      .forEach((el) => {
        const style = getComputedStyle(el)
        const hides = style.overflow !== 'visible' || style.textOverflow === 'ellipsis'
        if (hides && el.scrollWidth > el.clientWidth + 1 && el.offsetParent !== null) {
          clipped.push((el.textContent ?? '').trim().slice(0, 40))
        }
      })
    return {
      sideways: document.documentElement.scrollWidth > window.innerWidth,
      clipped,
      text: document.body.innerText,
    }
  })
  expect(report.sideways, `${label}: horizontal scroll`).toBe(false)
  expect(report.clipped, `${label}: clipped controls`).toEqual([])
  expect(RAW_KEY.exec(report.text)?.[0] ?? null, `${label}: untranslated key`).toBeNull()
}

test.describe('English build of each screen', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  test('public auth screens', async ({ page }) => {
    await useEnglish(page)
    await page.goto('/login')
    await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible()
    await expectCleanLayout(page, 'login')
    await page.goto('/forgot-password')
    await expect(page.getByRole('button', { name: /reset link/i })).toBeVisible()
    await expectCleanLayout(page, 'forgot password')
  })

  test('admin screens: users, roles, audit, 403 and 404', async ({ page }) => {
    await useEnglish(page)
    await signInEnglish(page)
    await expect(
      page.getByRole('heading', { name: /^Good (morning|afternoon|evening)/, level: 1 }),
    ).toBeVisible()
    await expectCleanLayout(page, 'dashboard')
    await page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Users' }).click()
    await expect(page.getByRole('heading', { name: 'Users', level: 1 })).toBeVisible()
    await page.locator('tbody tr').first().waitFor()
    await expectCleanLayout(page, 'users')

    await page.goto('/admin/roles')
    await expect(page.getByRole('heading', { name: 'Roles & permissions', level: 1 })).toBeVisible()
    await page.getByRole('table').getByRole('link').first().waitFor()
    await expectCleanLayout(page, 'roles list')
    await page.getByRole('table').getByRole('link').first().click()
    await page.getByRole('tab', { name: /^Members/ }).waitFor()
    await expectCleanLayout(page, 'role detail')
    await page.getByRole('tab', { name: /^History/ }).click()
    await expectCleanLayout(page, 'roles history')

    await page.goto('/admin/departments')
    await expect(page.getByRole('heading', { name: 'Departments', level: 1 })).toBeVisible()
    await expectCleanLayout(page, 'departments')

    await page.goto('/admin/audit')
    await expect(page.getByRole('heading', { name: 'Activity log', level: 1 })).toBeVisible()
    await expectCleanLayout(page, 'audit')

    await page.goto('/admin/does-not-exist')
    await expect(page.getByRole('heading', { name: /Page not found/i })).toBeVisible()
    await expectCleanLayout(page, 'not found')
  })

  test('settings', async ({ page }) => {
    await useEnglish(page)
    await signInEnglish(page)
    await page.route('**/api/audit-logs**', (route) =>
      route.fulfill({
        status: 403,
        json: { success: false, errorMessageCode: 'FORBIDDEN', errorMessage: 'x' },
      }),
    )
    await page.goto('/settings')
    await expect(page.getByRole('heading', { name: 'Settings', level: 1 })).toBeVisible()
    await expectCleanLayout(page, 'settings')
  })
})
