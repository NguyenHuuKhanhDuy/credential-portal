import { currentLanguage } from './index'

const TITLES: Record<string, { vi: string; en: string }> = {
  'users.view': { vi: 'Xem danh sách & hồ sơ', en: 'View list & profiles' },
  'roles.view': { vi: 'Xem vai trò', en: 'View roles' },
  'audit.view': { vi: 'Xem nhật ký', en: 'View activity log' },
  'credential_requests.view': { vi: 'Xem link nhận', en: 'View request links' },
  'credential_requests.manage': { vi: 'Tạo và quản lý link nhận', en: 'Manage request links' },
  'credential_shares.view': { vi: 'Xem link gửi', en: 'View share links' },
  'credential_shares.manage': { vi: 'Tạo và quản lý link gửi', en: 'Manage share links' },
  'credential_templates.manage': { vi: 'Quản lý mẫu bộ trường', en: 'Manage field templates' },
  'credential_settings.manage': { vi: 'Cài đặt Credentials', en: 'Credentials settings' },
}

const GROUPS: Record<string, { vi: string; en: string }> = {
  users: { vi: 'Quản trị', en: 'Administration' },
  roles: { vi: 'Quản trị', en: 'Administration' },
  audit: { vi: 'Quản trị', en: 'Administration' },
  departments: { vi: 'Quản trị', en: 'Administration' },
  credential_requests: { vi: 'Credentials', en: 'Credentials' },
  credential_shares: { vi: 'Credentials', en: 'Credentials' },
  credential_templates: { vi: 'Credentials', en: 'Credentials' },
  credential_settings: { vi: 'Credentials', en: 'Credentials' },
}

/** Name of the permission group a code belongs to (the module prefix of the code). */
export function permissionGroup(code: string): string {
  return GROUPS[code.split('.')[0] ?? '']?.[currentLanguage()] ?? ''
}

/** Display name of a permission code for guard messages; unknown codes show the code itself. */
export function permissionTitle(code: string): string {
  return TITLES[code]?.[currentLanguage()] ?? code
}
