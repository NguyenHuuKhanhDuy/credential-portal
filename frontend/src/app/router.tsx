import { CreateRequestPage, CreateSharePage } from '@/features/credentials/CreateLinkPage'
import { RequestDetailPage, ShareDetailPage } from '@/features/credentials/LinkDetailPage'
import { RequestListPage, ShareListPage, type LinkSearch } from '@/features/credentials/LinkListPage'
import { PublicLinkPage } from '@/features/credentials/public/PublicLinkPage'
import { CredentialSettingsPage } from '@/features/credentials/SettingsPage'
import { NewTemplatePage, TemplateEditPage } from '@/features/credentials/TemplateEditPage'
import { TemplatesPage } from '@/features/credentials/TemplatesPage'
import { createRootRoute, createRoute, createRouter, Outlet, redirect } from '@tanstack/react-router'
import { canUseAdminSite, getAuthState } from '@/shared/auth/authStore'
import { ApiError } from '@/shared/api/errors'
import { ErrNotFound, ErrServer } from '@/shared/ui/ErrorScreens'
import { ForgotPasswordPage } from '@/features/auth/ForgotPasswordPage'
import { LoginPage } from '@/features/auth/LoginPage'
import { ExportDownloadPage } from '@/features/admin/exports/ExportDownloadPage'
import { ConfirmEmailPage } from '@/features/auth/ConfirmEmailPage'
import { AcceptInvitePage, ResetPasswordPage } from '@/features/auth/SetPasswordPages'
import { TwoFactorPage } from '@/features/auth/TwoFactorPage'
import { RoleDetailPage } from '@/features/admin/roles/RoleDetailPage'
import { RolesListPage } from '@/features/admin/roles/RolesListPage'
import { DepartmentDetailPage } from '@/features/admin/departments/DepartmentDetailPage'
import { DepartmentsPage } from '@/features/admin/departments/DepartmentsPage'
import { AuditDetailPage } from '@/features/admin/audit/AuditDetailPage'
import { AuditPage } from '@/features/admin/audit/AuditPage'
import { AdminAccountShell, StaffSettingsShell } from '@/features/account/AccountShell'
import { AppearanceSection } from '@/features/account/AppearanceSection'
import { AccountSecuritySection } from '@/features/account/SecuritySection'
import { NotificationPrefsSection } from '@/features/account/NotificationPrefsSection'
import { ProfileSection } from '@/features/account/ProfileSection'
import { NotificationsPage } from '@/features/notifications/NotificationsPage'
import { CompanySection } from '@/features/admin/settings/CompanySection'
import { MaintenanceSection } from '@/features/admin/settings/MaintenanceSection'
import { SecuritySection } from '@/features/admin/settings/SecuritySection'
import { SettingsShell } from '@/features/admin/settings/SettingsShell'
import { EmailTemplateEditPage } from '@/features/admin/emailTemplates/EmailTemplateEditPage'
import { EmailTemplatesPage } from '@/features/admin/emailTemplates/EmailTemplatesPage'
import { DashboardPage } from '@/features/admin/dashboard/DashboardPage'
import { ImportPage } from '@/features/admin/users/ImportPage'
import { UserDetailPage } from '@/features/admin/users/UserDetailPage'
import { UsersPage } from '@/features/admin/users/UsersPage'
import { KitPage } from '@/features/kit/KitPage'
import { IdleWarning } from './IdleWarning'
import { RealtimeListener } from './RealtimeListener'
import { SessionExpiredDialog } from './SessionExpiredDialog'
import { AdminNotFound, AdminShell } from './AdminShell'
import { StaffNotFound, StaffShell } from './StaffShell'

declare module '@tanstack/react-router' {
  interface StaticDataRouteOption {
    permission?: string
    titleKey?: string
  }
}

const rootRoute = createRootRoute({
  component: () => (
    <>
      <Outlet />
      <SessionExpiredDialog />
      <IdleWarning />
      <RealtimeListener />
    </>
  ),
  notFoundComponent: () => <ErrNotFound homeTo="/" />,
  errorComponent: ({ error, reset }) => (
    <ErrServer traceId={error instanceof ApiError ? error.traceId : undefined} onRetry={reset} />
  ),
})

function requireAnonymous() {
  if (getAuthState().status === 'authenticated') {
    throw redirect({ to: '/' })
  }
}

function requireSession({ location }: { location: { href: string } }) {
  if (getAuthState().status !== 'authenticated') {
    throw redirect({ to: '/login', search: { redirect: location.href } })
  }
}

const str = (value: unknown): string | undefined => (typeof value === 'string' && value ? value : undefined)

const loginRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/login',
  validateSearch: (search: Record<string, unknown>): { redirect?: string } => ({
    redirect: str(search.redirect),
  }),
  beforeLoad: requireAnonymous,
  component: LoginPage,
})
const twoFactorRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/login/2fa',
  validateSearch: (search: Record<string, unknown>): { redirect?: string } => ({
    redirect: str(search.redirect),
  }),
  beforeLoad: requireAnonymous,
  component: TwoFactorPage,
})
const forgotRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/forgot-password',
  validateSearch: (search: Record<string, unknown>): { email?: string } => ({ email: str(search.email) }),
  beforeLoad: requireAnonymous,
  component: ForgotPasswordPage,
})
const resetRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/reset-password',
  validateSearch: (search: Record<string, unknown>): { uid?: string; token?: string } => ({
    uid: str(search.uid),
    token: str(search.token),
  }),
  component: ResetPasswordPage,
})
const inviteRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/accept-invite',
  validateSearch: (search: Record<string, unknown>): { token?: string } => ({ token: str(search.token) }),
  component: AcceptInvitePage,
})
const confirmEmailRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/confirm-email',
  validateSearch: (search: Record<string, unknown>): { token?: string } => ({ token: str(search.token) }),
  component: ConfirmEmailPage,
})

const kitRoute = createRoute({ getParentRoute: () => rootRoute, path: '/_kit', component: KitPage })

const homeRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  beforeLoad: (ctx) => {
    requireSession(ctx)
    throw redirect({ to: canUseAdminSite(getAuthState().me) ? '/admin/dashboard' : '/settings' })
  },
})

const adminRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/admin',
  beforeLoad: requireSession,
  component: AdminShell,
  notFoundComponent: AdminNotFound,
})
const adminIndexRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/',
  beforeLoad: () => {
    throw redirect({ to: '/admin/dashboard' })
  },
})
const dashboardRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/dashboard',
  staticData: { titleKey: 'nav.admin.dashboard' },
  component: DashboardPage,
})
const usersRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/users',
  staticData: { titleKey: 'nav.admin.users', permission: 'users.view' },
  validateSearch: (
    search: Record<string, unknown>,
  ): {
    q?: string
    status?: 'active' | 'pending' | 'locked'
    role?: string
    dept?: string
    sub?: false
    tfa?: 'on' | 'off'
    active?: 'week' | 'stale30' | 'never'
    page?: number
  } => ({
    q: str(search.q),
    status:
      search.status === 'active' || search.status === 'pending' || search.status === 'locked'
        ? search.status
        : undefined,
    role: str(search.role),
    dept: str(search.dept),
    sub: search.sub === false || search.sub === 'false' ? false : undefined,
    tfa: search.tfa === 'on' || search.tfa === 'off' ? search.tfa : undefined,
    active:
      search.active === 'week' || search.active === 'stale30' || search.active === 'never'
        ? search.active
        : undefined,
    page: Number(search.page) > 1 ? Math.floor(Number(search.page)) : undefined,
  }),
  component: UsersPage,
})
const userImportRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/users/import',
  staticData: { titleKey: 'nav.admin.users', permission: 'users.invite' },
  component: ImportPage,
})
const userRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/users/$userId',
  staticData: { titleKey: 'nav.admin.users', permission: 'users.view' },
  component: UserDetailPage,
})
const departmentsRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/departments',
  staticData: { titleKey: 'nav.admin.departments', permission: 'departments.view' },
  component: DepartmentsPage,
})
const departmentRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/departments/$departmentId',
  staticData: { titleKey: 'nav.admin.departments', permission: 'departments.view' },
  component: DepartmentDetailPage,
})
const rolesRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/roles',
  staticData: { titleKey: 'nav.admin.roles', permission: 'roles.view' },
  component: RolesListPage,
})
const roleRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/roles/$roleId',
  staticData: { titleKey: 'nav.admin.roles', permission: 'roles.view' },
  component: RoleDetailPage,
})
/** A "YYYY-MM-DD" search value, anything else is dropped. */
function day(value: unknown): string | undefined {
  return typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value) ? value : undefined
}

const auditRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/audit',
  staticData: { titleKey: 'nav.admin.audit', permission: 'audit.view' },
  validateSearch: (
    search: Record<string, unknown>,
  ): {
    q?: string
    actor?: string
    action?: 'Create' | 'Update' | 'Delete' | 'Security' | 'Export'
    from?: string
    to?: string
    page?: number
  } => ({
    q: str(search.q),
    actor: str(search.actor),
    action: ['Create', 'Update', 'Delete', 'Security', 'Export'].includes(String(search.action))
      ? (search.action as 'Create')
      : undefined,
    from: day(search.from),
    to: day(search.to),
    page: Number(search.page) > 1 ? Math.floor(Number(search.page)) : undefined,
  }),
  component: AuditPage,
})
const auditDetailRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/audit/$id',
  staticData: { titleKey: 'nav.admin.audit', permission: 'audit.view' },
  component: AuditDetailPage,
})
const exportDownloadRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/exports/$id',
  staticData: { titleKey: 'nav.admin.audit' },
  component: ExportDownloadPage,
})
const settingsAdminRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/settings',
  staticData: { titleKey: 'nav.admin.settings', permission: 'settings.view' },
  component: SettingsShell,
})
const settingsIndexRoute = createRoute({
  getParentRoute: () => settingsAdminRoute,
  path: '/',
  beforeLoad: () => {
    throw redirect({ to: '/admin/settings/company' })
  },
})
const settingsCompanyRoute = createRoute({
  getParentRoute: () => settingsAdminRoute,
  path: '/company',
  staticData: { titleKey: 'nav.admin.settings', permission: 'settings.view' },
  component: CompanySection,
})
const settingsSecurityRoute = createRoute({
  getParentRoute: () => settingsAdminRoute,
  path: '/security',
  staticData: { titleKey: 'nav.admin.settings', permission: 'settings.view' },
  component: SecuritySection,
})
const settingsMaintenanceRoute = createRoute({
  getParentRoute: () => settingsAdminRoute,
  path: '/maintenance',
  staticData: { titleKey: 'nav.admin.settings', permission: 'settings.view' },
  component: MaintenanceSection,
})

const settingsEmailTemplatesRoute = createRoute({
  getParentRoute: () => settingsAdminRoute,
  path: '/email-templates',
  staticData: { titleKey: 'nav.admin.settings', permission: 'settings.view' },
  component: EmailTemplatesPage,
})
// The editor has a header of its own (back button, status, actions), so it sits beside the settings shell instead of inside it.
const emailTemplateEditRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/settings/email-templates/$key',
  staticData: { titleKey: 'nav.admin.settings', permission: 'settings.view' },
  component: EmailTemplateEditPage,
})

const accountAdminRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/account',
  component: AdminAccountShell,
})
const accountAdminIndexRoute = createRoute({
  getParentRoute: () => accountAdminRoute,
  path: '/',
  beforeLoad: () => {
    throw redirect({ to: '/admin/account/profile' })
  },
})
const accountAdminProfileRoute = createRoute({
  getParentRoute: () => accountAdminRoute,
  path: '/profile',
  component: ProfileSection,
})
const accountAdminAppearanceRoute = createRoute({
  getParentRoute: () => accountAdminRoute,
  path: '/appearance',
  component: AppearanceSection,
})
const accountAdminSecurityRoute = createRoute({
  getParentRoute: () => accountAdminRoute,
  path: '/security',
  component: AccountSecuritySection,
})
const accountAdminNotificationsRoute = createRoute({
  getParentRoute: () => accountAdminRoute,
  path: '/notifications',
  component: NotificationPrefsSection,
})
const notificationsAdminRoute = createRoute({
  getParentRoute: () => adminRoute,
  path: '/notifications',
  component: NotificationsPage,
})

const staffRoute = createRoute({
  getParentRoute: () => rootRoute,
  id: 'staff',
  beforeLoad: requireSession,
  component: StaffShell,
  notFoundComponent: StaffNotFound,
})
const settingsRoute = createRoute({
  getParentRoute: () => staffRoute,
  path: '/settings',
  component: StaffSettingsShell,
})
const settingsIndexStaffRoute = createRoute({
  getParentRoute: () => settingsRoute,
  path: '/',
  beforeLoad: () => {
    throw redirect({ to: '/settings/profile' })
  },
})
const settingsProfileRoute = createRoute({
  getParentRoute: () => settingsRoute,
  path: '/profile',
  component: ProfileSection,
})
const settingsAppearanceRoute = createRoute({
  getParentRoute: () => settingsRoute,
  path: '/appearance',
  component: AppearanceSection,
})
const staffSecurityRoute = createRoute({
  getParentRoute: () => settingsRoute,
  path: '/security',
  component: AccountSecuritySection,
})
const settingsNotificationsRoute = createRoute({
  getParentRoute: () => settingsRoute,
  path: '/notifications',
  component: NotificationPrefsSection,
})
const notificationsRoute = createRoute({
  getParentRoute: () => staffRoute,
  path: '/notifications',
  component: NotificationsPage,
})

const linkSearch = (search: Record<string, unknown>): LinkSearch => ({
  tab: str(search.tab),
  q: str(search.q),
  creator: str(search.creator),
  page: Number(search.page) > 1 ? Math.floor(Number(search.page)) : undefined,
})
const startSearch = (search: Record<string, unknown>): { from?: string; template?: string } => ({
  from: str(search.from),
  template: str(search.template),
})
const credentialRoutes = [
  createRoute({
    getParentRoute: () => adminRoute,
    path: '/credentials',
    beforeLoad: (ctx) => {
      if (ctx.location.pathname.replace(/\/$/, '') === '/admin/credentials') {
        throw redirect({ to: '/admin/credentials/requests' })
      }
    },
  }),
  createRoute({
    getParentRoute: () => adminRoute,
    path: '/credentials/requests',
    staticData: { titleKey: 'nav.credentials.requests', permission: 'credential_requests.view' },
    validateSearch: linkSearch,
    component: RequestListPage,
  }),
  createRoute({
    getParentRoute: () => adminRoute,
    path: '/credentials/requests/new',
    staticData: { titleKey: 'nav.credentials.requests', permission: 'credential_requests.manage' },
    validateSearch: startSearch,
    component: CreateRequestPage,
  }),
  createRoute({
    getParentRoute: () => adminRoute,
    path: '/credentials/requests/$linkId',
    staticData: { titleKey: 'nav.credentials.requests', permission: 'credential_requests.view' },
    component: RequestDetailPage,
  }),
  createRoute({
    getParentRoute: () => adminRoute,
    path: '/credentials/shares',
    staticData: { titleKey: 'nav.credentials.shares', permission: 'credential_shares.view' },
    validateSearch: linkSearch,
    component: ShareListPage,
  }),
  createRoute({
    getParentRoute: () => adminRoute,
    path: '/credentials/shares/new',
    staticData: { titleKey: 'nav.credentials.shares', permission: 'credential_shares.manage' },
    validateSearch: startSearch,
    component: CreateSharePage,
  }),
  createRoute({
    getParentRoute: () => adminRoute,
    path: '/credentials/shares/$linkId',
    staticData: { titleKey: 'nav.credentials.shares', permission: 'credential_shares.view' },
    component: ShareDetailPage,
  }),
  createRoute({
    getParentRoute: () => adminRoute,
    path: '/credentials/templates',
    staticData: { titleKey: 'nav.credentials.templates', permission: 'credential_templates.manage' },
    component: TemplatesPage,
  }),
  createRoute({
    getParentRoute: () => adminRoute,
    path: '/credentials/templates/new',
    staticData: { titleKey: 'nav.credentials.templates', permission: 'credential_templates.manage' },
    component: NewTemplatePage,
  }),
  createRoute({
    getParentRoute: () => adminRoute,
    path: '/credentials/templates/$templateId',
    staticData: { titleKey: 'nav.credentials.templates', permission: 'credential_templates.manage' },
    component: TemplateEditPage,
  }),
  createRoute({
    getParentRoute: () => adminRoute,
    path: '/credentials/settings',
    staticData: { titleKey: 'nav.credentials.settings', permission: 'credential_settings.manage' },
    component: CredentialSettingsPage,
  }),
]

// Partners open this without an account: no shell, no session, no navigation.
const publicLinkRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/c/$token',
  component: PublicLinkPage,
})

const routeTree = rootRoute.addChildren([
  publicLinkRoute,
  loginRoute,
  twoFactorRoute,
  forgotRoute,
  resetRoute,
  inviteRoute,
  confirmEmailRoute,
  kitRoute,
  homeRoute,
  adminRoute.addChildren([
    ...credentialRoutes,
    adminIndexRoute,
    dashboardRoute,
    usersRoute,
    userImportRoute,
    userRoute,
    rolesRoute,
    roleRoute,
    departmentsRoute,
    departmentRoute,
    auditRoute,
    auditDetailRoute,
    exportDownloadRoute,
    settingsAdminRoute.addChildren([
      settingsIndexRoute,
      settingsCompanyRoute,
      settingsSecurityRoute,
      settingsEmailTemplatesRoute,
      settingsMaintenanceRoute,
    ]),
    emailTemplateEditRoute,
    accountAdminRoute.addChildren([
      accountAdminIndexRoute,
      accountAdminProfileRoute,
      accountAdminAppearanceRoute,
      accountAdminSecurityRoute,
      accountAdminNotificationsRoute,
    ]),
    notificationsAdminRoute,
  ]),
  staffRoute.addChildren([
    settingsRoute.addChildren([
      settingsIndexStaffRoute,
      settingsProfileRoute,
      settingsAppearanceRoute,
      staffSecurityRoute,
      settingsNotificationsRoute,
    ]),
    notificationsRoute,
  ]),
])

export const router = createRouter({
  routeTree,
  defaultPreload: 'intent',
  scrollRestoration: true,
  scrollToTopSelectors: ['#main-scroll'],
})

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}
