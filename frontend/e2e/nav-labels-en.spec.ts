import { expect, test, type Locator, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from './helpers'

// Navigation and menu labels stay on one line in English, and a label that the kit cuts gets a title (and only then).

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
  await page.goto('/login')
  await page.getByLabel('Company email').fill(ADMIN_EMAIL)
  await page.locator('#login-password').fill(ADMIN_PASSWORD)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page).toHaveURL(/\/admin\//)
}

/** Every label sits on one line, spills nothing, and carries a title exactly when it is cut. */
async function expectOneLineLabels(scope: Locator, selector: string): Promise<number> {
  const rows = await scope.locator(selector).evaluateAll((nodes) =>
    nodes.map((node) => {
      const el = node as HTMLElement
      const style = getComputedStyle(el)
      const lineHeight = parseFloat(style.lineHeight) || parseFloat(style.fontSize) * 1.5
      return {
        text: el.textContent?.trim() ?? '',
        lines: Math.round(el.getBoundingClientRect().height / lineHeight),
        cut: el.scrollWidth > el.clientWidth,
        title: el.getAttribute('title'),
      }
    }),
  )
  for (const row of rows) {
    expect(row.lines, `"${row.text}" wraps`).toBeLessThanOrEqual(1)
    if (row.cut) {
      expect(row.title, `"${row.text}" is cut but has no title`).toBe(row.text)
    } else {
      expect(row.title, `"${row.text}" is not cut but has a title`).toBeNull()
    }
  }
  return rows.length
}

test.describe('English navigation labels', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  test('admin sidebar and the My account menu', async ({ page }) => {
    await useEnglish(page)
    await page.goto('/admin/users')
    await expect(page.getByRole('heading', { name: 'Users', level: 1 })).toBeVisible()
    expect(
      await expectOneLineLabels(page.locator('.ui-app').locator('.ui-nav').first(), '.ui-nav__label'),
    ).toBeGreaterThan(4)

    await page.goto('/admin/account/appearance')
    const nav = page.locator('.ui-settings-layout__nav')
    await expect(nav.getByText('Appearance & language')).toBeVisible()
    expect(await expectOneLineLabels(nav, '.ui-nav__label')).toBe(4)
    await expect(nav.getByText('Appearance & language')).not.toHaveAttribute('title', /.+/)
  })

  test('a label that no longer fits is cut and gets its full text as a title', async ({ page }) => {
    await useEnglish(page)
    await page.goto('/admin/account/appearance')
    const nav = page.locator('.ui-settings-layout__nav')
    await expect(nav.getByText('Appearance & language')).toBeVisible()
    await page.addStyleTag({ content: '.ui-settings-layout__nav { flex: none; width: 150px; }' })
    await expect(nav.getByText('Appearance & language')).toHaveAttribute('title', 'Appearance & language')
    await expect(nav.getByText('Profile')).not.toHaveAttribute('title', /.+/)
  })

  test('staff Settings menu', async ({ page }) => {
    await useEnglish(page)
    await page.goto('/settings/security')
    const nav = page.locator('.ui-settings-layout__nav')
    await expect(nav).toBeVisible()
    expect(await expectOneLineLabels(nav, '.ui-nav__label')).toBeGreaterThan(2)
  })

  test('the "…" menus of Users keep every item on one line', async ({ page }) => {
    await useEnglish(page)
    await page.goto('/admin/users')
    await page
      .getByRole('button', { name: /^Actions for / })
      .first()
      .click()
    const menu = page.getByRole('menu')
    await expect(menu).toBeVisible()
    const items = await menu.getByRole('menuitem').evaluateAll((nodes) =>
      nodes.map((node) => {
        const el = node as HTMLElement
        return {
          text: el.textContent?.trim() ?? '',
          spill: el.scrollWidth > el.clientWidth + 1,
          height: el.clientHeight,
        }
      }),
    )
    expect(items.length).toBeGreaterThan(3)
    for (const item of items) {
      expect(item.spill, `"${item.text}" is wider than its menu`).toBe(false)
      expect(item.height, `"${item.text}" wraps`).toBeLessThanOrEqual(34)
    }
  })
})
