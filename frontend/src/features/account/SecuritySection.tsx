import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import {
  deleteMeSessionsId,
  getMeSessions,
  postMeSessionsRevokeOthers,
} from '@/shared/api/generated/endpoints/me/me'
import type { SessionDto } from '@/shared/api/generated/models'
import { useAuth } from '@/shared/auth/authStore'
import { currentLanguage, errorText, formatRelative } from '@/shared/i18n'
import { Badge, Button } from '@/shared/ui/controls'
import { DeviceItem } from '@/shared/ui/domain'
import { useToast } from '@/shared/ui/feedback'
import { IconLock, IconMonitor, IconPhone } from '@/shared/ui/icons'
import { Setting, SettingsSection } from '@/shared/ui/layout'
import { ConfirmDialog } from '@/shared/ui/overlays'
import {
  DisableTwoFactorDialog,
  EnableTwoFactorDialog,
  RegenerateCodesDialog,
} from '@/features/staff/TwoFactorDialogs'
import { ChangePasswordDialog } from './ChangePasswordDialog'
import { SectionHead } from './SectionHead'

const RECOVERY_TOTAL = 10

function dateText(value: string | null | undefined): string {
  if (!value) {
    return ''
  }
  return new Intl.DateTimeFormat(currentLanguage() === 'vi' ? 'vi-VN' : 'en-GB').format(new Date(value))
}

export function AccountSecuritySection() {
  const { t } = useTranslation('staff')
  const { me } = useAuth()
  const toast = useToast()
  const queryClient = useQueryClient()
  const [enableOpen, setEnableOpen] = useState(false)
  const [disableOpen, setDisableOpen] = useState(false)
  const [regenOpen, setRegenOpen] = useState(false)
  const [passwordOpen, setPasswordOpen] = useState(false)
  const [revokeAll, setRevokeAll] = useState(false)

  const sessions = useQuery({
    queryKey: ['sessions'],
    queryFn: async () => (await getMeSessions()).data.data ?? [],
  })

  const revoke = async (id: string) => {
    try {
      await deleteMeSessionsId(id)
      toast.show({ tone: 'success', title: t('security.revoked') })
      await queryClient.invalidateQueries({ queryKey: ['sessions'] })
    } catch (e) {
      toast.show({
        tone: 'danger',
        title: e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'),
      })
    }
  }

  const revokeOthers = async () => {
    try {
      await postMeSessionsRevokeOthers()
      setRevokeAll(false)
      await queryClient.invalidateQueries({ queryKey: ['sessions'] })
    } catch (e) {
      setRevokeAll(false)
      toast.show({
        tone: 'danger',
        title: e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'),
      })
    }
  }

  const deadline = dateText(me?.twoFactorRequiredBy)
  const enabled = !!me?.twoFactorEnabled
  const others = (sessions.data ?? []).filter((s: SessionDto) => !s.current)
  const changedAt = dateText(me?.passwordChangedAt)

  return (
    <>
      <SectionHead section="security" />
      <SettingsSection>
        <Setting
          title={t('security.password')}
          desc={changedAt ? t('security.passwordChanged', { date: changedAt }) : t('security.passwordNever')}
        >
          <div className="ui-setting__control ui-toolbar">
            <span className="ui-mono ui-muted">••••••••••••</span>
            <Button variant="secondary" className="ui-spacer" onClick={() => setPasswordOpen(true)}>
              {t('security.changePassword')}
            </Button>
          </div>
        </Setting>
        <Setting title={t('security.twoFactor')} desc={t('security.twoFactorDesc')}>
          {enabled ? (
            <div className="ui-setting__control ui-stack ui-stack--sm">
              <div className="ui-toolbar">
                <Badge tone="success" dot>
                  {t('security.on')}
                </Badge>
                <span className="ui-muted">
                  {t('security.appSince', { date: dateText(me?.twoFactorEnabledAt) })}
                </span>
              </div>
              <DeviceItem
                icon={<IconLock />}
                title={t('security.recoveryCodes')}
                sub={t('security.recoveryLeft', { left: me?.recoveryCodesLeft ?? 0, total: RECOVERY_TOTAL })}
                trailing={
                  <Button variant="secondary" size="sm" onClick={() => setRegenOpen(true)}>
                    {t('security.regenerateShort')}
                  </Button>
                }
              />
              <div className="ui-toolbar">
                <Button variant="secondary" size="sm" onClick={() => setEnableOpen(true)}>
                  {t('security.changePhone')}
                </Button>
                <Button
                  variant="ghost"
                  size="sm"
                  disabled={!!me?.twoFactorRequired}
                  aria-describedby="tfa-off"
                  onClick={() => setDisableOpen(true)}
                >
                  {t('security.disable')}
                </Button>
              </div>
              {me?.twoFactorRequired ? (
                <span id="tfa-off" className="ui-help">
                  {t('security.disableLocked')}
                </span>
              ) : null}
            </div>
          ) : (
            <div className="ui-setting__control ui-toolbar">
              <Badge tone="warning" dot>
                {t('security.off')}
              </Badge>
              <span className="ui-muted">{deadline ? t('security.deadline', { date: deadline }) : ''}</span>
              <Button variant="primary" className="ui-spacer" onClick={() => setEnableOpen(true)}>
                {t('security.enable')}
              </Button>
            </div>
          )}
        </Setting>
        <Setting title={t('security.sessions')} desc={t('security.sessionsDesc')}>
          <div className="ui-stack ui-stack--sm">
            {(sessions.data ?? []).map((s) => (
              <DeviceItem
                key={s.id}
                icon={s.deviceKind === 'mobile' ? <IconPhone /> : <IconMonitor />}
                title={s.deviceLabel ?? ''}
                sub={`${s.location ?? s.ipAddress ?? ''} · ${s.current ? t('security.activeNow') : formatRelative(s.lastActiveAt)}`}
                trailing={
                  s.current ? (
                    <Badge tone="primary">{t('security.thisSession')}</Badge>
                  ) : (
                    <Button variant="secondary" size="sm" onClick={() => void revoke(s.id ?? '')}>
                      {t('security.signOutDevice')}
                    </Button>
                  )
                }
              />
            ))}
            {others.length > 1 ? (
              <div>
                <Button variant="ghost" size="sm" onClick={() => setRevokeAll(true)}>
                  {t('security.signOutOthers')}
                </Button>
              </div>
            ) : null}
          </div>
        </Setting>
      </SettingsSection>

      <ChangePasswordDialog open={passwordOpen} onClose={() => setPasswordOpen(false)} />
      <EnableTwoFactorDialog open={enableOpen} onClose={() => setEnableOpen(false)} />
      <DisableTwoFactorDialog open={disableOpen} onClose={() => setDisableOpen(false)} />
      <RegenerateCodesDialog open={regenOpen} onClose={() => setRegenOpen(false)} />
      <ConfirmDialog
        open={revokeAll}
        onOpenChange={setRevokeAll}
        title={t('security.revokeOthersTitle')}
        description={t('security.revokeOthersDesc')}
        confirmLabel={t('security.confirm')}
        cancelLabel={t('security.cancel')}
        danger
        onConfirm={() => void revokeOthers()}
      />
    </>
  )
}
