import { expect, test } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD, signIn } from './helpers'

test.describe('theme and language persistence', () => {
  test('login page keeps the choice after reload', async ({ page }) => {
    await page.goto('/login')
    await page.getByRole('button', { name: 'Chuyển sang giao diện tối' }).click()
    await expect(page.locator('html')).toHaveClass(/dark/)
    await page.getByRole('button', { name: /Ngôn ngữ: Tiếng Việt/ }).click()
    await page.getByRole('menuitemradio', { name: /English/ }).click()
    await expect(page.getByRole('button', { name: 'Language: English' })).toBeVisible()

    await page.reload()
    await expect(page.locator('html')).toHaveClass(/dark/)
    await expect(page.getByRole('button', { name: 'Language: English' })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Switch to light theme' })).toBeVisible()
  })

  test('signed-in quick toggles are stored on the account', async ({ page }) => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')
    await signIn(page, ADMIN_EMAIL, ADMIN_PASSWORD)
    await expect(page).toHaveURL(/\/admin\//)

    const toLight = page.getByRole('button', { name: 'Chuyển sang giao diện sáng' })
    const toDark = page.getByRole('button', { name: 'Chuyển sang giao diện tối' })
    if (await toLight.count()) {
      await toLight.click()
    }
    await toDark.click()
    await expect(page.locator('html')).toHaveClass(/dark/)
    await page.getByRole('button', { name: /Ngôn ngữ: Tiếng Việt/ }).click()
    await page.getByRole('menuitemradio', { name: /English/ }).click()
    await expect(page.getByRole('button', { name: 'Language: English' })).toBeVisible()

    // Lose the local copy: only the account can restore the choice now.
    await page.evaluate(() => {
      localStorage.removeItem('portal.theme')
      localStorage.removeItem('portal.lang')
    })
    await page.reload()
    await expect(page.locator('html')).toHaveClass(/dark/)
    await expect(page.getByRole('button', { name: 'Language: English' })).toBeVisible()

    // Put the account back to light + Vietnamese for the other specs.
    await page.getByRole('button', { name: 'Switch to light theme' }).click()
    await page.getByRole('button', { name: 'Language: English' }).click()
    await page.getByRole('menuitemradio', { name: /Tiếng Việt/ }).click()
    await expect(page.getByRole('button', { name: /Ngôn ngữ: Tiếng Việt/ })).toBeVisible()
    await page.reload()
    await expect(page.locator('html')).not.toHaveClass(/dark/)
  })
})
