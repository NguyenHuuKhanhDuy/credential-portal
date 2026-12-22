import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { I18nextProvider } from 'react-i18next'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import i18n from '@/shared/i18n'
import { permissionGroup, permissionTitle } from '@/shared/i18n/permissions'
import { ToastProvider } from '@/shared/ui/feedback'
import { ResetCredentialsDialog } from './users/ResetCredentialsDialog'

const reset = vi.fn()
vi.mock('@/shared/api/generated/endpoints/users/users', () => ({
  postApiUsersIdResetCredentials: (...args: unknown[]) => reset(...args),
}))

describe('permission display names', () => {
  it('maps a permission code to its group and title', async () => {
    await i18n.changeLanguage('vi')
    expect(permissionGroup('audit.view')).toBe('Quản trị')
    expect(permissionGroup('credential_shares.view')).toBe('Credentials')
    expect(permissionGroup('unknown.code')).toBe('')
    expect(permissionTitle('audit.view')).toBe('Xem nhật ký')
  })
})

describe('ResetCredentialsDialog', () => {
  beforeEach(async () => {
    reset.mockReset().mockResolvedValue({})
    await i18n.changeLanguage('vi')
  })

  it('sends the selected options for the target user and reports success', async () => {
    const onDone = vi.fn().mockResolvedValue(undefined)
    const onClose = vi.fn()
    render(
      <I18nextProvider i18n={i18n}>
        <ToastProvider>
          <ResetCredentialsDialog target={{ id: 'u1', name: 'Lan Võ' }} onClose={onClose} onDone={onDone} />
        </ToastProvider>
      </I18nextProvider>,
    )

    await userEvent.click(screen.getByLabelText('Tắt xác thực 2 lớp để thiết lập lại'))
    await userEvent.click(screen.getByRole('button', { name: 'Đặt lại' }))

    await waitFor(() =>
      expect(reset).toHaveBeenCalledWith('u1', { resetPassword: true, resetTwoFactor: true }),
    )
    await waitFor(() => expect(onDone).toHaveBeenCalled())
    expect(onClose).toHaveBeenCalled()
  })

  it('blocks submitting when nothing is selected', async () => {
    render(
      <I18nextProvider i18n={i18n}>
        <ToastProvider>
          <ResetCredentialsDialog target={{ id: 'u1', name: 'Lan Võ' }} onClose={vi.fn()} onDone={vi.fn()} />
        </ToastProvider>
      </I18nextProvider>,
    )
    await userEvent.click(screen.getByLabelText('Gửi email đặt lại mật khẩu'))
    expect(screen.getByRole('button', { name: 'Đặt lại' })).toBeDisabled()
  })
})
