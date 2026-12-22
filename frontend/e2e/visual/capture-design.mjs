// Renders the static design files with the project's own ui-kit.css and stores 1440x900 reference images.
// Usage: DESIGN_DIR=<folder with *.dc.html> node e2e/visual/capture-design.mjs [light|dark]
import { chromium } from '@playwright/test'
import { mkdirSync, readFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = dirname(fileURLToPath(import.meta.url))
const designDir = process.env.DESIGN_DIR
if (!designDir) {
  throw new Error('Set DESIGN_DIR to the folder that holds the *.dc.html design files')
}
const css = readFileSync(join(here, '../../src/shared/styles/ui-kit.css'), 'utf8')
const hide = readFileSync(join(here, 'hide.css'), 'utf8')
const hideData = readFileSync(join(here, 'hide-data.css'), 'utf8')
const hideCollapsed = readFileSync(join(here, 'hide-collapsed.css'), 'utf8')
const extras = readFileSync(join(here, '../../src/shared/styles/ui-kit.extras.css'), 'utf8')
const files = {
  login: 'AuthLogin',
  'login-error': 'AuthLoginError',
  forgot: 'AuthForgot',
  'forgot-sent': 'AuthForgotSent',
  'login-locked': 'AuthLoginLocked',
  'two-factor': 'Auth2FA',
  forbidden: 'ErrForbidden',
  'server-error': 'ErrServer',
  maintenance: 'ErrMaintenance',
  session: 'ErrSession',
  'staff-not-found': 'ErrStaffNotFound',
  'not-found': 'ErrNotFound',
  'users-data': 'Main',
  'roles-list': 'RolesList',
  'roles-list-empty': 'RolesListEmpty',
  'roles-default': 'Roles',
  'users-empty': 'UsersEmpty',
  'users-selected': 'UsersSelected',
  'roles-system': 'RolesSystem',
  'roles-unsaved': 'RolesUnsaved',
  'nav-expanded': 'NavExpanded',
  'pref-auth-lang': 'PrefAuthLang',
  'pref-lang-open': 'PrefLangOpen',
  'pref-dark': 'PrefDark',
  'nav-collapsed': 'NavCollapsed',
  'nav-collapsed-hover': 'NavCollapsedHover',
  settings: 'Staff',
  'settings-no2fa': 'StaffNo2FA',
  dashboard: 'DashHome',
  'dashboard-setup': 'DashSetup',
  invite: 'AuthInvite',
  'invite-expired': 'AuthInviteExpired',
  'login-maintenance': 'AuthLoginMaint',
  'departments-list': 'DeptList',
  'department-detail': 'DeptDetail',
  'user-detail': 'UserDetail',
  'user-security': 'UserSecurity',
  'import-preview': 'ImportPreview',
  'audit-detail': 'AuditDetail',
  'audit-list': 'AuditList',
  'audit-filtered': 'AuditFiltered',
  'settings-company': 'SettingsCompany',
  'settings-security': 'SettingsSecurity',
  'settings-maint': 'SettingsMaint',
  'settings-leave': 'SettingsLeave',
  'account-profile': 'AccountProfile',
  'account-notif': 'AccountNotif',
  'users-viewonly': 'UsersViewOnly',
  'user-detail-viewonly': 'UserDetailViewOnly',
  'email-tpl-list': 'EmailTplList',
  'email-tpl-edit': 'EmailTplEdit',
  'email-tpl-dirty': 'EmailTplDirty',
  'email-tpl-varerror': 'EmailTplVarError',
  'email-tpl-mobile-en': 'EmailTplMobileEN',
  'email-tpl-menu': 'EmailTplMenu',
  'email-tpl-restore': 'EmailTplRestore',
  'email-tpl-testsent': 'EmailTplTestSent',
  'email-tpl-preview': 'EmailTplPreview',
}
// Boards with a floating save bar are taller than the default frame: the bar sits at the bottom of the board.
const tall = {
  'settings-security': 1180,
  'settings-maint': 1120,
  'email-tpl-edit': 1220,
  'email-tpl-dirty': 1300,
  'email-tpl-varerror': 1300,
  'email-tpl-mobile-en': 1220,
  'email-tpl-menu': 1220,
  'email-tpl-restore': 1220,
  'email-tpl-testsent': 1220,
  'email-tpl-preview': 1220,
}
const theme = process.argv[2] === 'dark' ? 'dark' : 'light'
mkdirSync(join(here, 'design'), { recursive: true })

const browser = await chromium.launch(
  process.env.E2E_CHROMIUM ? { executablePath: process.env.E2E_CHROMIUM } : {},
)
const page = await browser.newPage({
  viewport: { width: 1440, height: 900 },
  locale: 'vi-VN',
  timezoneId: 'Asia/Ho_Chi_Minh',
})
for (const [name, file] of Object.entries(files)) {
  const height = tall[name] ?? 900
  await page.setViewportSize({ width: 1440, height })
  const html = readFileSync(join(designDir, `${file}.dc.html`), 'utf8')
    .replace(/<script[^>]*support\.js[^>]*><\/script>/g, '')
    .replace(/<link[^>]*_blob[^>]*>/g, `<style>${css}\n${extras}</style>`)
  await page.setContent(html, { waitUntil: 'load' })
  if (theme === 'dark') {
    await page.evaluate(() => document.querySelectorAll('.kt').forEach((el) => el.classList.add('dark')))
  }
  await page.addStyleTag({
    content: '*{animation:none!important;transition:none!important;caret-color:transparent!important}',
  })
  if (
    !file.startsWith('Staff') &&
    !file.startsWith('AuthLogin.') &&
    !file.startsWith('AuthInvite') &&
    file !== 'AuthLoginMaint' &&
    !file.startsWith('AuthForgot') &&
    file !== 'PrefAuthLang'
  ) {
    await page.addStyleTag({ content: file === 'NavCollapsed' ? hideCollapsed : hideData })
  }
  if (file.startsWith('Staff')) {
    await page.addStyleTag({ content: hide })
  }
  await page.screenshot({
    path: join(here, 'design', `${name}-${theme}-vi.png`),
    clip: { x: 0, y: 0, width: 1440, height },
  })
}
await page.setViewportSize({ width: 1440, height: 900 })

// Dialogs and menus are compared as element crops: their content is the same everywhere, the page behind them is not.
const crops = {
  'role-menu': ['RoleMenu', '[role="menu"]'],
  'role-create': ['RoleCreate', '.ui-dialog'],
  'role-create-error': ['RoleCreateError', '.ui-dialog'],
  'role-edit': ['RoleEdit', '.ui-dialog'],
  'role-delete': ['RoleDelete', '.ui-dialog'],
  'role-delete-default': ['RoleDeleteDefault', '.ui-dialog'],
  'dept-move': ['DeptMove', '.ui-dialog'],
  'dept-add': ['DeptAddMembers', '.ui-dialog'],
  'user-dept': ['UserDept', '.ui-dialog'],
  'dept-blocked': ['DeptDeleteBlocked', '.ui-dialog'],
  'user-lock': ['UserLock', '.ui-dialog'],
  'users-menu-active': ['UsersRowMenu', '[role="menu"]'],
  'users-menu-pending': ['UsersRowMenuPending', '[role="menu"]'],
  'users-menu-locked': ['UsersRowMenuLocked', '[role="menu"]'],
  'users-menu-self': ['UsersRowMenuSelf', '[role="menu"]'],
  'user-detail-menu': ['UserDetailMenu', '[role="menu"]'],
  'users-filter': ['UsersFilterOpen', '.ui-popover'],
  'user-invite': ['UserInvite', '.ui-dialog'],
  'user-invite-error': ['UserInviteError', '.ui-dialog'],
  'maint-banner': ['MaintBanner', 'main .ui-banner'],
  'cmdk-results': ['CmdkResults', '.ui-cmdk'],
  'notif-panel': ['NotifPanel', '.ui-popover'],
  'nav-flyout': ['NavSettingsFlyout', '.ui-nav__flyout'],
}
for (const [name, [file, selector]] of Object.entries(crops)) {
  const html = readFileSync(join(designDir, `${file}.dc.html`), 'utf8')
    .replace(/<script[^>]*support\.js[^>]*><\/script>/g, '')
    .replace(/<link[^>]*_blob[^>]*>/g, `<style>${css}\n${extras}</style>`)
  await page.setContent(html, { waitUntil: 'load' })
  if (theme === 'dark') {
    await page.evaluate(() => document.querySelectorAll('.kt').forEach((el) => el.classList.add('dark')))
  }
  await page.addStyleTag({
    content: '*{animation:none!important;transition:none!important;caret-color:transparent!important}',
  })
  if (selector === '[role="menu"]') {
    // An absolutely positioned menu lands on fractional pixels; round the box so the crop has the element's real size.
    const first = await page.locator(selector).first().boundingBox()
    await page.evaluate(
      ([dx, dy]) => {
        document.body.style.transform = `translate(${-dx}px, ${-dy}px)`
      },
      [first.x - Math.round(first.x), first.y - Math.round(first.y)],
    )
    const box = await page.locator(selector).first().boundingBox()
    const clip = {
      x: Math.round(box.x),
      y: Math.round(box.y),
      width: Math.round(box.width),
      height: Math.round(box.height),
    }
    await page.screenshot({ path: join(here, 'design', `${name}-${theme}-vi.png`), clip })
  } else {
    if (name === 'nav-flyout') {
      // The flyout sits over the page content, so it is cut out of the full page by its own box.
      const flyout = await page.locator(selector).first().boundingBox()
      await page.screenshot({
        path: join(here, 'design', `${name}-${theme}-vi.png`),
        clip: {
          x: Math.round(flyout.x),
          y: Math.round(flyout.y),
          width: Math.round(flyout.width),
          height: Math.round(flyout.height),
        },
      })
      continue
    }
    if (name === 'notif-panel') {
      // The panel is absolutely positioned under the top bar; snap its top to a whole pixel like the app's popover.
      await page.evaluate(() => {
        const el = document.querySelector('.ui-popover')
        const parent = el.offsetParent.getBoundingClientRect()
        el.style.top = `${Math.round(el.getBoundingClientRect().top) - parent.top}px`
      })
    }
    await page
      .locator(selector)
      .first()
      .screenshot({ path: join(here, 'design', `${name}-${theme}-vi.png`) })
  }
}
await browser.close()
