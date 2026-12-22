import { useQueryClient } from '@tanstack/react-query'
import { useNavigate, useParams } from '@tanstack/react-router'
import { useState } from 'react'
import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import { useDetailCrumb } from '@/app/detailCrumb'
import { ApiError } from '@/shared/api/errors'
import {
  deleteApiUsersIdEmailChange,
  deleteApiUsersIdInvitation,
  deleteApiUsersIdSessions,
  postApiUsersIdEmailChangeResend,
  deleteApiUsersIdSessionsSessionId,
  postApiUsersIdResendInvite,
  postApiUsersIdResetCredentials,
  postApiUsersLock,
  useGetApiUsersIdActivity,
  useGetApiUsersIdDetail,
  useGetApiUsersIdSecurity,
} from '@/shared/api/generated/endpoints/users/users'
import { useGetApiRoles } from '@/shared/api/generated/endpoints/roles/roles'
import { UserStatus, type SessionDto, type UserDetail } from '@/shared/api/generated/models'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { errorText, formatDate, formatDateTime, formatRelative } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { Avatar, Badge, Button, initialsOf, Segmented, Skeleton, toneFor } from '@/shared/ui/controls'
import { Table, TableWrap, Th } from '@/shared/ui/data'
import { DescriptionList } from '@/shared/ui/admin'
import { DeviceItem } from '@/shared/ui/domain'
import { Banner } from '@/shared/ui/admin'
import { Card, Page, Setting, Toolbar } from '@/shared/ui/layout'
import { ConfirmDialog, Menu, MenuItem, MenuSeparator } from '@/shared/ui/overlays'
import { Alert, EmptyState, Pager, PagerBar, useToast } from '@/shared/ui/feedback'
import {
  IconActivity,
  IconChevronLeft,
  IconEdit,
  IconKey,
  IconLock,
  IconMonitor,
  IconMore,
  IconPhone,
  IconSend,
  IconSignOut,
  IconUnlock,
  IconUsers,
  IconUserX,
} from '@/shared/ui/icons'
import { ChangeDepartmentDialog } from './ChangeDepartmentDialog'
import { ChangeRoleDialog } from './ChangeRoleDialog'
import { useGrants } from '../useGrants'
import { Reason } from '@/shared/ui/listbox'
import { EditProfileDialog, firstName } from './EditProfileDialog'
import { LockDialog, type LockTarget } from './LockDialog'

type Tab = 'info' | 'security' | 'activity'

const ACTIVITY_PAGE_SIZE = 8

/** Keyed by id so tab and dialogs start fresh for every person. */
export function UserDetailPage() {
  const { userId } = useParams({ strict: false }) as { userId: string }
  return <UserDetailView key={userId} userId={userId} />
}

function UserDetailView({ userId }: { userId: string }) {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const toast = useToast()
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const [tab, setTab] = useState<Tab>('info')
  const [editing, setEditing] = useState(false)
  const [changingRole, setChangingRole] = useState(false)
  const [changingDepartment, setChangingDepartment] = useState(false)
  const [lockFor, setLockFor] = useState<LockTarget | null>(null)
  const [resetting2fa, setResetting2fa] = useState(false)
  const [signingOutAll, setSigningOutAll] = useState(false)
  const [revoking, setRevoking] = useState(false)
  const [busy, setBusy] = useState(false)

  const canEdit = hasPermission(me, 'users.edit')
  const canAssign = hasPermission(me, 'users.assign_role') && hasPermission(me, 'roles.view')
  const canMove = hasPermission(me, 'departments.manage')
  const canLock = hasPermission(me, 'users.lock')
  const canReset = hasPermission(me, 'users.reset_credentials')
  const canInvite = hasPermission(me, 'users.invite')
  const canSeeRoles = hasPermission(me, 'roles.view')
  const canSeeAudit = hasPermission(me, 'audit.view')
  const grants = useGrants()

  const detail = useGetApiUsersIdDetail(userId)
  const user = detail.data?.data.data
  const roles = useGetApiRoles({ query: { enabled: canSeeRoles } })
  const roleList = roles.data?.data.data ?? []
  useDetailCrumb(user?.fullName, '/admin/users', t('users.title'))

  const refresh = async () => {
    await queryClient.invalidateQueries({
      predicate: (q) =>
        typeof q.queryKey[0] === 'string' &&
        (q.queryKey[0].startsWith('/api/users') || q.queryKey[0].startsWith('/api/departments')),
    })
  }

  const fail = (error: unknown) => {
    toast.show({
      tone: 'danger',
      title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
    })
  }

  const sendReset = async () => {
    if (!user) {
      return
    }
    try {
      await postApiUsersIdResetCredentials(userId, { resetPassword: true, resetTwoFactor: false })
      toast.show({ tone: 'success', title: t('userDetail.resetSent', { name: user.fullName ?? '' }) })
      await refresh()
    } catch (error) {
      fail(error)
    }
  }

  const resendEmail = async (email: string) => {
    setBusy(true)
    try {
      await postApiUsersIdEmailChangeResend(userId)
      toast.show({ tone: 'success', title: t('userDetail.personal.emailResent', { email }) })
      await refresh()
    } catch (error) {
      fail(error)
    } finally {
      setBusy(false)
    }
  }

  const cancelEmail = async () => {
    setBusy(true)
    try {
      await deleteApiUsersIdEmailChange(userId)
      toast.show({ tone: 'success', title: t('userDetail.personal.emailCancelled') })
      await refresh()
    } catch (error) {
      fail(error)
    } finally {
      setBusy(false)
    }
  }

  const unlock = async () => {
    setBusy(true)
    try {
      await postApiUsersLock({ userIds: [userId], locked: false })
      toast.show({ tone: 'success', title: t('users.unlockToast', { count: 1 }) })
      await refresh()
    } catch (error) {
      fail(error)
    } finally {
      setBusy(false)
    }
  }

  const resend = async () => {
    try {
      await postApiUsersIdResendInvite(userId)
      toast.show({ tone: 'success', title: t('users.resendToast') })
    } catch (error) {
      fail(error)
    }
  }

  const resetTwoFactor = async () => {
    if (!user) {
      return
    }
    setBusy(true)
    try {
      await postApiUsersIdResetCredentials(userId, { resetPassword: false, resetTwoFactor: true })
      toast.show({
        tone: 'success',
        title: t('userDetail.security.twoFactor.done', { name: user.fullName ?? '' }),
      })
      setResetting2fa(false)
      await refresh()
    } catch (error) {
      fail(error)
    } finally {
      setBusy(false)
    }
  }

  const signOutEverywhere = async () => {
    if (!user) {
      return
    }
    setBusy(true)
    try {
      await deleteApiUsersIdSessions(userId)
      toast.show({ tone: 'success', title: t('userDetail.menu.signedOut', { name: user.fullName ?? '' }) })
      setSigningOutAll(false)
      await refresh()
    } catch (error) {
      fail(error)
    } finally {
      setBusy(false)
    }
  }

  const revokeInvitation = async () => {
    if (!user) {
      return
    }
    setBusy(true)
    try {
      await deleteApiUsersIdInvitation(userId)
      toast.show({ tone: 'success', title: t('users.menu.revoked', { name: user.fullName ?? '' }) })
      void navigate({ to: '/admin/users' })
    } catch (error) {
      fail(error)
    } finally {
      setBusy(false)
    }
  }

  const isSelf = me?.id === userId
  const beyond = user?.canManage === false
  const first = firstName(user?.fullName)
  // Moving yourself would widen or shift your own scope.
  const ownScope = isSelf && grants.restricted
  const departmentBlocked = beyond || (isSelf && grants.departmentLimited)
  const roleBlocked = beyond || ownScope
  const pending = user?.status === UserStatus.Pending
  const locked = user?.status === UserStatus.Locked
  const readOnly = !(canEdit || canAssign || canLock || canReset || canInvite || canMove)
  const hasMenu =
    (canInvite && pending) ||
    (canReset && !pending && !isSelf) ||
    (canSeeAudit && !pending) ||
    (canLock && !isSelf && !pending)

  return (
    <Page>
      {!user ? (
        detail.isError ? (
          <EmptyState
            icon={<IconUsers />}
            title={t('userDetail.loadFailed')}
            actions={
              <AppLink to="/admin/users" className="ui-btn ui-btn--secondary">
                {t('userDetail.back')}
              </AppLink>
            }
          />
        ) : (
          <Skeleton />
        )
      ) : (
        <>
          <div className="ui-page-head ui-page-head--top">
            <AppLink
              to="/admin/users"
              className="ui-btn ui-btn--secondary ui-btn--icon"
              aria-label={t('userDetail.back')}
            >
              <IconChevronLeft />
            </AppLink>
            <Avatar
              size="lg"
              initials={initialsOf(user.fullName ?? '')}
              tone={toneFor(user.id ?? '')}
              pending={pending}
            />
            <div>
              <div className="ui-title-row">
                <h1 className="ui-page-title">{user.fullName}</h1>
                <Badge dot tone={pending ? 'warning' : locked ? 'danger' : 'success'}>
                  {t(`users.status.${user.status ?? 'Active'}`)}
                </Badge>
              </div>
              <p className="ui-page-desc">{user.email}</p>
              <p className="ui-meta">{headerMeta(user, t)}</p>
            </div>
            <div className="ui-toolbar ui-spacer">
              {canReset && !pending && !isSelf ? (
                <Button
                  variant="secondary"
                  aria-disabled={beyond || undefined}
                  onClick={() => void sendReset()}
                >
                  {t('userDetail.sendReset')}
                </Button>
              ) : null}
              {readOnly ? <Badge tone="outline">{t('viewOnly')}</Badge> : null}
              {ownScope ? <Badge tone="outline">{t('grants.you')}</Badge> : null}
              {hasMenu ? (
                <Menu
                  wide
                  label={t('userDetail.moreMenu', { name: user.fullName ?? '' })}
                  trigger={
                    <Button variant="secondary" icon aria-label={t('userDetail.more')}>
                      <IconMore />
                    </Button>
                  }
                >
                  {canInvite && pending ? (
                    <MenuItem icon={<IconSend />} blocked={beyond} onSelect={() => void resend()}>
                      {t('userDetail.menu.resend')}
                    </MenuItem>
                  ) : null}
                  {canReset && !pending && !isSelf && user.twoFactorEnabled ? (
                    <MenuItem icon={<IconKey />} blocked={beyond} onSelect={() => setResetting2fa(true)}>
                      {t('userDetail.menu.reset2fa')}
                    </MenuItem>
                  ) : null}
                  {canReset && !pending && !isSelf ? (
                    <MenuItem icon={<IconSignOut />} blocked={beyond} onSelect={() => setSigningOutAll(true)}>
                      {t('userDetail.menu.signOutAll')}
                    </MenuItem>
                  ) : null}
                  {!pending && canSeeAudit ? (
                    <MenuItem
                      icon={<IconActivity />}
                      onSelect={() =>
                        void navigate({ to: '/admin/audit', search: { q: user.email } as never })
                      }
                    >
                      {t('userDetail.menu.audit')}
                    </MenuItem>
                  ) : null}
                  {canLock && !isSelf && !pending && locked ? (
                    <MenuItem icon={<IconUnlock />} blocked={beyond} onSelect={() => void unlock()}>
                      {t('userDetail.menu.unlock')}
                    </MenuItem>
                  ) : null}
                  {canLock && !isSelf && !pending && !locked ? (
                    <>
                      <MenuSeparator />
                      <MenuItem
                        danger
                        blocked={beyond}
                        icon={<IconLock />}
                        onSelect={() =>
                          setLockFor({ ids: [userId], name: user.fullName ?? '', headOf: user.headOf ?? [] })
                        }
                      >
                        {t('userDetail.menu.lock')}
                      </MenuItem>
                    </>
                  ) : null}
                  {canInvite && pending ? (
                    <>
                      <MenuSeparator />
                      <MenuItem
                        danger
                        blocked={beyond}
                        icon={<IconUserX />}
                        onSelect={() => setRevoking(true)}
                      >
                        {t('userDetail.menu.revoke')}
                      </MenuItem>
                    </>
                  ) : null}
                </Menu>
              ) : null}
            </div>
          </div>

          {locked ? (
            <Banner
              action={
                canLock && !isSelf ? (
                  <Button
                    variant="secondary"
                    size="sm"
                    loading={busy}
                    aria-disabled={beyond || undefined}
                    onClick={() => void unlock()}
                  >
                    {t('userDetail.unlock')}
                  </Button>
                ) : undefined
              }
            >
              {user.lockReason
                ? t('userDetail.lockedBanner', { reason: user.lockReason })
                : t('userDetail.lockedNoReason')}
            </Banner>
          ) : null}

          {beyond ? (
            <Alert tone="info" icon={<IconLock />} title={t('grants.userTitle', { first })}>
              {t('grants.userText', { first, role: user.roles?.[0]?.name ?? '' })}
            </Alert>
          ) : null}

          <Toolbar>
            <Segmented<Tab>
              mode="tabs"
              label={t('userDetail.tabsLabel')}
              value={tab}
              onChange={setTab}
              items={[
                { value: 'info', label: t('userDetail.tabs.info') },
                { value: 'security', label: t('userDetail.tabs.security') },
                { value: 'activity', label: t('userDetail.tabs.activity'), count: user.activityCount ?? 0 },
              ]}
            />
          </Toolbar>

          {tab === 'info' ? (
            <div className="ui-grid ui-grid--2">
              <Card
                title={t('userDetail.personal.title')}
                desc={t('userDetail.personal.desc')}
                actions={
                  canEdit ? (
                    <Button variant="ghost" size="sm" onClick={() => setEditing(true)}>
                      <IconEdit />
                      {t('userDetail.personal.edit')}
                    </Button>
                  ) : undefined
                }
              >
                <DescriptionList
                  items={[
                    { label: t('userDetail.personal.fullName'), value: user.fullName },
                    {
                      label: t('userDetail.personal.email'),
                      value: user.pendingEmail ? (
                        <>
                          {user.email}
                          <br />
                          <span className="ui-meta">
                            {t('userDetail.personal.emailPending', {
                              email: user.pendingEmail,
                              when: formatRelative(user.pendingEmailSentAt),
                            })}
                          </span>
                          {canEdit ? (
                            <>
                              <br />
                              <span className="ui-toolbar ui-toolbar--tight">
                                <Button
                                  variant="ghost"
                                  size="sm"
                                  className="ui-btn--link"
                                  disabled={busy}
                                  aria-disabled={beyond || undefined}
                                  onClick={() => void resendEmail(user.pendingEmail ?? '')}
                                >
                                  {t('userDetail.personal.resendEmail')}
                                </Button>
                                <Button
                                  variant="ghost"
                                  size="sm"
                                  className="ui-btn--link"
                                  disabled={busy}
                                  aria-disabled={beyond || undefined}
                                  onClick={() => void cancelEmail()}
                                >
                                  {t('userDetail.personal.cancelEmail')}
                                </Button>
                              </span>
                            </>
                          ) : null}
                        </>
                      ) : (
                        user.email
                      ),
                    },
                    { label: t('userDetail.personal.phone'), value: user.phoneNumber || '—' },
                    { label: t('userDetail.personal.jobTitle'), value: user.jobTitle || '—' },
                    {
                      label: t('userDetail.personal.joined'),
                      value: user.invitedByName
                        ? t('userDetail.personal.joinedBy', {
                            date: formatDate(user.joinedAt ?? ''),
                            name: user.invitedByName,
                          })
                        : formatDate(user.joinedAt ?? ''),
                    },
                  ]}
                />
              </Card>
              <Card
                title={t('userDetail.access.title')}
                desc={
                  ownScope ? (
                    <Reason>
                      {grants.departmentLimited && user.department
                        ? t('grants.selfRoleAndDepartment', { department: user.department })
                        : t('grants.selfRole')}
                    </Reason>
                  ) : (
                    t('userDetail.access.desc')
                  )
                }
                actions={
                  canMove || (canAssign && !pending) ? (
                    <>
                      {canMove ? (
                        <Button
                          variant="secondary"
                          size="sm"
                          aria-disabled={departmentBlocked || undefined}
                          onClick={() => setChangingDepartment(true)}
                        >
                          {t('userDetail.access.changeDepartment')}
                        </Button>
                      ) : null}
                      {canAssign && !pending ? (
                        <span title={isSelf ? t('userDetail.roleDialog.selfReason') : undefined}>
                          <Button
                            variant="secondary"
                            size="sm"
                            disabled={isSelf && !roleBlocked}
                            aria-disabled={roleBlocked || undefined}
                            onClick={() => setChangingRole(true)}
                          >
                            {t('userDetail.access.changeRole')}
                          </Button>
                        </span>
                      ) : null}
                    </>
                  ) : undefined
                }
              >
                <DescriptionList
                  items={[
                    {
                      label: t('userDetail.access.role'),
                      value: (
                        <>
                          {(user.roles ?? []).length === 0 ? t('userDetail.access.noRole') : null}
                          {(user.roles ?? []).map((role, i) => (
                            <Badge key={role.id} tone={i === 0 && role.tint === 1 ? 'primary' : undefined}>
                              {role.name}
                            </Badge>
                          ))}
                          {canSeeRoles && (user.roles ?? []).length > 0 ? (
                            <AppLink to="/admin/roles" className="ui-link">
                              {t('userDetail.access.viewRoles')}
                            </AppLink>
                          ) : null}
                        </>
                      ),
                    },
                    {
                      label: t('userDetail.access.department'),
                      value: user.department ? (
                        <>
                          {user.department}
                          {(user.headOf ?? []).includes(user.department) ? (
                            <>
                              {' '}
                              <Badge tone="outline" small>
                                {t('userDetail.access.head')}
                              </Badge>
                            </>
                          ) : null}
                        </>
                      ) : (
                        '—'
                      ),
                    },
                    { label: t('userDetail.access.scope'), value: scopeText(user, t) },
                    {
                      label: t('userDetail.access.site'),
                      value: t(`userDetail.access.sites.${user.siteAccess === 'both' ? 'both' : 'staff'}`),
                    },
                    {
                      label: t('userDetail.access.twoFactor'),
                      value: (
                        <span
                          className={
                            user.twoFactorEnabled
                              ? 'ui-status-text ui-status-text--success'
                              : 'ui-status-text ui-status-text--warning'
                          }
                        >
                          {t(user.twoFactorEnabled ? 'userDetail.access.on' : 'userDetail.access.off')}
                        </span>
                      ),
                    },
                  ]}
                />
              </Card>
            </div>
          ) : null}

          {tab === 'security' ? (
            <SecurityTab
              userId={userId}
              canReset={canReset && !pending && !isSelf}
              blocked={beyond}
              onSendReset={() => void sendReset()}
              onResetTwoFactor={() => setResetting2fa(true)}
              onChanged={refresh}
            />
          ) : null}

          {tab === 'activity' ? <ActivityTab userId={userId} name={user.fullName ?? ''} /> : null}
        </>
      )}

      <EditProfileDialog
        user={editing ? (user ?? null) : null}
        onClose={() => setEditing(false)}
        onDone={refresh}
      />
      <ChangeRoleDialog
        user={changingRole ? (user ?? null) : null}
        roles={roleList}
        onClose={() => setChangingRole(false)}
        onDone={refresh}
      />
      <ChangeDepartmentDialog
        user={changingDepartment ? (user ?? null) : null}
        onClose={() => setChangingDepartment(false)}
        onDone={refresh}
      />
      <LockDialog target={lockFor} onClose={() => setLockFor(null)} onDone={refresh} />
      <ConfirmDialog
        open={signingOutAll}
        onOpenChange={setSigningOutAll}
        title={t('userDetail.menu.signOutTitle', { name: user?.fullName ?? '' })}
        description={t('userDetail.menu.signOutDesc')}
        confirmLabel={t('userDetail.menu.signOutConfirm')}
        cancelLabel={t('userDetail.menu.signOutCancel')}
        loading={busy}
        onConfirm={() => void signOutEverywhere()}
      />
      <ConfirmDialog
        open={revoking}
        onOpenChange={setRevoking}
        danger
        title={t('users.menu.revokeTitle', { name: user?.fullName ?? '' })}
        description={t('users.menu.revokeDesc')}
        confirmLabel={t('users.menu.revokeConfirm')}
        cancelLabel={t('users.menu.cancel')}
        loading={busy}
        onConfirm={() => void revokeInvitation()}
      />
      <ConfirmDialog
        open={resetting2fa}
        onOpenChange={setResetting2fa}
        title={t('userDetail.security.twoFactor.confirmTitle', { name: user?.fullName ?? '' })}
        description={t('userDetail.security.twoFactor.confirmDesc')}
        confirmLabel={t('userDetail.security.twoFactor.confirm')}
        cancelLabel={t('userDetail.security.twoFactor.cancel')}
        loading={busy}
        onConfirm={() => void resetTwoFactor()}
      />
    </Page>
  )
}

function headerMeta(user: UserDetail, t: TFunction<'admin'>): string {
  const parts = [user.roles?.[0]?.name, user.department].filter((p): p is string => !!p)
  const time = user.lastActiveAt ? formatRelative(user.lastActiveAt) : null
  if (!time) {
    return [...parts, t('userDetail.never')].join(' · ')
  }
  return t('userDetail.meta', { parts: parts.join(' · '), time })
}

/** The design capitalises the relative day ("Hôm qua") at the end of the device line. */
function sessionWhen(value: string | undefined): string {
  const text = formatRelative(value)
  return /^(hôm qua|yesterday)$/i.test(text) ? text.charAt(0).toUpperCase() + text.slice(1) : text
}

function scopeText(user: UserDetail, t: TFunction<'admin'>): string {
  switch (user.dataScope) {
    case 'company':
      return t('userDetail.access.scopes.company')
    case 'department':
      if (!user.department) {
        return t('userDetail.access.scopes.own')
      }
      return (user.departmentChildCount ?? 0) > 0
        ? t('userDetail.access.scopes.departmentChildren', {
            name: user.department,
            count: user.departmentChildCount,
          })
        : t('userDetail.access.scopes.department', { name: user.department })
    case 'own':
      return t('userDetail.access.scopes.own')
    default:
      return t('userDetail.access.scopes.none')
  }
}

function SecurityTab({
  userId,
  canReset,
  blocked,
  onSendReset,
  onResetTwoFactor,
  onChanged,
}: {
  userId: string
  canReset: boolean
  blocked: boolean
  onSendReset: () => void
  onResetTwoFactor: () => void
  onChanged: () => Promise<void>
}) {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const security = useGetApiUsersIdSecurity(userId)
  const data = security.data?.data.data
  const sessions = data?.sessions ?? []

  const signOut = async (session: SessionDto) => {
    try {
      await deleteApiUsersIdSessionsSessionId(userId, session.id ?? '')
      toast.show({ tone: 'success', title: t('userDetail.security.sessions.done') })
      await onChanged()
    } catch (error) {
      toast.show({
        tone: 'danger',
        title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
      })
    }
  }

  const signOutAll = async () => {
    try {
      await deleteApiUsersIdSessions(userId)
      toast.show({ tone: 'success', title: t('userDetail.security.sessions.doneAll') })
      await onChanged()
    } catch (error) {
      toast.show({
        tone: 'danger',
        title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
      })
    }
  }

  if (!data) {
    return security.isError ? (
      <EmptyState icon={<IconUsers />} title={t('userDetail.loadFailed')} />
    ) : (
      <Skeleton />
    )
  }

  return (
    <div className="ui-settings">
      <Setting
        title={t('userDetail.security.twoFactor.title')}
        desc={t('userDetail.security.twoFactor.desc')}
      >
        <div className="ui-toolbar">
          <Badge dot tone={data.twoFactorEnabled ? 'success' : 'warning'}>
            {t(
              data.twoFactorEnabled
                ? 'userDetail.security.twoFactor.on'
                : 'userDetail.security.twoFactor.off',
            )}
          </Badge>
          {data.twoFactorEnabled && data.twoFactorEnabledAt ? (
            <span className="ui-muted">
              {t('userDetail.security.twoFactor.since', { date: formatDate(data.twoFactorEnabledAt) })}
            </span>
          ) : null}
          {canReset && data.twoFactorEnabled ? (
            <Button
              variant="secondary"
              className="ui-spacer"
              aria-disabled={blocked || undefined}
              onClick={onResetTwoFactor}
            >
              {t('userDetail.security.twoFactor.reset')}
            </Button>
          ) : null}
        </div>
      </Setting>
      <Setting title={t('userDetail.security.password.title')} desc={t('userDetail.security.password.desc')}>
        <div className="ui-toolbar">
          <span className="ui-muted">
            {data.passwordChangedAt
              ? t('userDetail.security.password.changed', { date: formatDate(data.passwordChangedAt) })
              : t('userDetail.security.password.never')}
          </span>
          {canReset ? (
            <Button
              variant="secondary"
              className="ui-spacer"
              aria-disabled={blocked || undefined}
              onClick={onSendReset}
            >
              {t('userDetail.security.password.send')}
            </Button>
          ) : null}
        </div>
      </Setting>
      <Setting
        title={t('userDetail.security.sessions.title')}
        desc={
          sessions.length > 0
            ? t('userDetail.security.sessions.count', { count: sessions.length })
            : t('userDetail.security.sessions.none')
        }
      >
        <div className="ui-stack ui-stack--sm">
          {sessions.map((session) => (
            <DeviceItem
              key={session.id}
              icon={session.deviceKind === 'mobile' ? <IconPhone /> : <IconMonitor />}
              title={session.deviceLabel ?? ''}
              sub={[
                session.location || t('userDetail.security.sessions.unknownPlace'),
                session.ipAddress,
                sessionWhen(session.lastActiveAt),
              ]
                .filter(Boolean)
                .join(' · ')}
              trailing={
                canReset ? (
                  <Button
                    variant="secondary"
                    size="sm"
                    aria-disabled={blocked || undefined}
                    onClick={() => void signOut(session)}
                  >
                    {t('userDetail.security.sessions.signOut')}
                  </Button>
                ) : undefined
              }
            />
          ))}
          {canReset && sessions.length > 1 ? (
            <div>
              <Button
                variant="ghost"
                size="sm"
                aria-disabled={blocked || undefined}
                onClick={() => void signOutAll()}
              >
                {t('userDetail.security.sessions.signOutAll')}
              </Button>
            </div>
          ) : null}
        </div>
      </Setting>
      <Setting title={t('userDetail.security.failed.title')} desc={t('userDetail.security.failed.desc')}>
        <div className="ui-toolbar">
          <span className="ui-muted">
            {(data.failedLoginsLast30Days ?? 0) === 0
              ? t('userDetail.security.failed.none')
              : t('userDetail.security.failed.count', { count: data.failedLoginsLast30Days })}
          </span>
        </div>
      </Setting>
    </div>
  )
}

function ActivityTab({ userId, name }: { userId: string; name: string }) {
  const { t } = useTranslation('admin')
  const [page, setPage] = useState(1)
  const activity = useGetApiUsersIdActivity(userId, { Page: page, Limit: ACTIVITY_PAGE_SIZE })
  const rows = activity.data?.data.data ?? []
  const total = activity.data?.data.paging?.totalItem ?? 0
  const totalPages = Math.max(1, activity.data?.data.paging?.totalPage ?? 1)
  const from = total === 0 ? 0 : (page - 1) * ACTIVITY_PAGE_SIZE + 1
  const to = Math.min(total, page * ACTIVITY_PAGE_SIZE)

  if (activity.isPending) {
    return <Skeleton />
  }
  if (rows.length === 0) {
    return <EmptyState icon={<IconUsers />} title={t('userDetail.activity.empty')} />
  }

  return (
    <>
      <TableWrap>
        <Table aria-label={t('userDetail.activity.label', { name })}>
          <thead>
            <tr>
              <Th width={22}>{t('userDetail.activity.cols.time')}</Th>
              <Th width={48}>{t('userDetail.activity.cols.action')}</Th>
              <Th width={30}>{t('userDetail.activity.cols.target')}</Th>
            </tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr key={row.id}>
                <td>{formatDateTime(row.at ?? '')}</td>
                <td>{row.summary || row.action}</td>
                <td>{row.entityName || row.entityType}</td>
              </tr>
            ))}
          </tbody>
        </Table>
      </TableWrap>
      <PagerBar
        summary={
          <span dangerouslySetInnerHTML={{ __html: t('userDetail.activity.showing', { from, to, total }) }} />
        }
      >
        <Pager
          page={page}
          totalPages={totalPages}
          onPage={setPage}
          labels={{
            nav: t('userDetail.activity.pager.nav'),
            prev: t('userDetail.activity.pager.prev'),
            next: t('userDetail.activity.pager.next'),
          }}
        />
      </PagerBar>
    </>
  )
}
