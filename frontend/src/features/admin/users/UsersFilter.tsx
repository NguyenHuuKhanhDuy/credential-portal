import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useGetApiUsers } from '@/shared/api/generated/endpoints/users/users'
import type {
  DepartmentNode,
  GetApiUsersParams,
  RoleListItem,
  UserStatus,
} from '@/shared/api/generated/models'
import { Button, Checkbox, Select } from '@/shared/ui/controls'
import { IconSliders } from '@/shared/ui/icons'
import { Popover } from '@/shared/ui/overlays'
import { cn } from '@/shared/lib/cn'

export type TwoFactorFilter = 'on' | 'off'
export type LastActiveFilter = 'week' | 'stale30' | 'never'

/** The conditions of the filter popover. They live in the URL, so a filtered list can be shared and the back button works. */
export type UserFilters = {
  roles: string[]
  dept?: string
  sub: boolean
  tfa?: TwoFactorFilter
  active?: LastActiveFilter
}

export type FilterSearch = {
  role?: string
  dept?: string
  sub?: boolean
  tfa?: TwoFactorFilter
  active?: LastActiveFilter
}

export function filtersFromSearch(search: FilterSearch): UserFilters {
  return {
    roles: search.role ? search.role.split(',').filter(Boolean) : [],
    dept: search.dept,
    sub: search.sub !== false,
    tfa: search.tfa,
    active: search.active,
  }
}

/** Search params for the URL; the default for "include sub-departments" (on) is not written. */
export function searchFromFilters(filters: UserFilters): FilterSearch {
  return {
    role: filters.roles.length > 0 ? filters.roles.join(',') : undefined,
    dept: filters.dept,
    sub: filters.dept && !filters.sub ? false : undefined,
    tfa: filters.tfa,
    active: filters.active,
  }
}

export const NO_FILTERS: UserFilters = { roles: [], sub: true }

export function conditionCount(filters: UserFilters): number {
  let count = 0
  if (filters.roles.length > 0) {
    count += 1
  }
  if (filters.dept) {
    count += 1
  }
  if (filters.tfa) {
    count += 1
  }
  if (filters.active) {
    count += 1
  }
  return count
}

/** The filters in the shape the list endpoint takes. */
export function listParams(filters: UserFilters): Partial<GetApiUsersParams> {
  return {
    RoleIds: filters.roles.length > 0 ? filters.roles : undefined,
    DepartmentId: filters.dept,
    IncludeChildDepartments: filters.dept ? filters.sub : undefined,
    TwoFactor: filters.tfa === undefined ? undefined : filters.tfa === 'on',
    LastActive: filters.active,
  }
}

/** The same filters as the "more" part of an export or a bulk request. */
export function moreBody(filters: UserFilters) {
  return {
    roleIds: filters.roles.length > 0 ? filters.roles : null,
    includeChildDepartments: !!filters.dept && filters.sub,
    twoFactor: filters.tfa === undefined ? null : filters.tfa === 'on',
    lastActive: filters.active ?? null,
  }
}

const TWO_FACTOR_ITEMS: Array<{ value: TwoFactorFilter | ''; key: 'any' | 'on' | 'off' }> = [
  { value: '', key: 'any' },
  { value: 'on', key: 'on' },
  { value: 'off', key: 'off' },
]

export function UsersFilterPopover({
  applied,
  status,
  search,
  roles,
  departments,
  onApply,
}: {
  applied: UserFilters
  status: UserStatus | undefined
  search: string | undefined
  roles: RoleListItem[]
  departments: DepartmentNode[]
  onApply: (filters: UserFilters) => void
}) {
  const { t } = useTranslation('admin')
  const [open, setOpen] = useState(false)
  const count = conditionCount(applied)
  return (
    <Popover
      open={open}
      onOpenChange={setOpen}
      align="end"
      className="ui-popover ui-popover--filter"
      trigger={
        <Button
          variant="secondary"
          aria-haspopup="dialog"
          aria-label={count > 0 ? t('users.filter.buttonCount', { count }) : t('users.filters')}
        >
          <IconSliders />
          {t('users.filters')}
          {count > 0 ? <span className="ui-btn__count">{count}</span> : null}
        </Button>
      }
    >
      <FilterForm
        applied={applied}
        status={status}
        search={search}
        roles={roles}
        departments={departments}
        onCancel={() => setOpen(false)}
        onApply={(filters) => {
          onApply(filters)
          setOpen(false)
        }}
      />
    </Popover>
  )
}

/** Mounted only while the popover is open, so the draft always starts from what is applied. */
function FilterForm({
  applied,
  status,
  search,
  roles,
  departments,
  onCancel,
  onApply,
}: {
  applied: UserFilters
  status: UserStatus | undefined
  search: string | undefined
  roles: RoleListItem[]
  departments: DepartmentNode[]
  onCancel: () => void
  onApply: (filters: UserFilters) => void
}) {
  const { t } = useTranslation('admin')
  const [draft, setDraft] = useState<UserFilters>(applied)
  const preview = useGetApiUsers(
    { Search: search, Status: status, ...listParams(draft), Page: 1, Limit: 1 },
    { query: { placeholderData: (prev) => prev } },
  )
  const matches = preview.data?.data.paging?.totalItem

  const toggleRole = (id: string) => {
    setDraft((prev) => ({
      ...prev,
      roles: prev.roles.includes(id) ? prev.roles.filter((r) => r !== id) : [...prev.roles, id],
    }))
  }

  return (
    <div role="dialog" aria-label={t('users.filter.label')}>
      <div className="ui-popover__head">
        <h2 className="ui-popover__title">{t('users.filter.title')}</h2>
        <span className="ui-meta ui-spacer">{t('users.filter.statusHint')}</span>
      </div>
      <div className="ui-popover__body">
        <div className="ui-field" role="group" aria-labelledby="f-role">
          <span className="ui-label" id="f-role">
            {t('users.roleFilter')}
          </span>
          <div className="ui-grid ui-grid--2">
            {roles.map((role) => (
              <label key={role.id} className="ui-choice">
                <Checkbox
                  checked={draft.roles.includes(role.id ?? '')}
                  onChange={() => toggleRole(role.id ?? '')}
                />
                <span className="ui-choice__text">
                  <span className="ui-choice__title">{role.name}</span>
                </span>
              </label>
            ))}
          </div>
        </div>

        <div className="ui-field">
          <label className="ui-label" htmlFor="f-dept">
            {t('users.departmentFilter')}
          </label>
          <Select
            id="f-dept"
            value={draft.dept ?? ''}
            onChange={(e) => setDraft((prev) => ({ ...prev, dept: e.target.value || undefined }))}
          >
            <option value="">{t('users.anyDepartment')}</option>
            {departments.map((d) => (
              <option key={d.id} value={d.id}>
                {`${'— '.repeat(Math.max(0, (d.depth ?? 1) - 1))}${d.name ?? ''}`}
              </option>
            ))}
          </Select>
          <label className="ui-choice">
            <Checkbox
              checked={draft.sub}
              disabled={!draft.dept}
              onChange={(e) => setDraft((prev) => ({ ...prev, sub: e.target.checked }))}
            />
            <span className="ui-choice__text">
              <span className="ui-choice__desc">{t('users.filter.includeChildren')}</span>
            </span>
          </label>
        </div>

        <div className="ui-field" role="group" aria-labelledby="f-2fa">
          <span className="ui-label" id="f-2fa">
            {t('users.filter.twoFactor')}
          </span>
          <div className="ui-seg" role="radiogroup" aria-labelledby="f-2fa">
            {TWO_FACTOR_ITEMS.map((item) => {
              const checked = (draft.tfa ?? '') === item.value
              return (
                <button
                  key={item.key}
                  type="button"
                  role="radio"
                  className="ui-seg__item"
                  aria-checked={checked}
                  aria-pressed={checked}
                  onClick={() => setDraft((prev) => ({ ...prev, tfa: item.value || undefined }))}
                >
                  {t(`users.filter.twoFactorItems.${item.key}`)}
                </button>
              )
            })}
          </div>
        </div>

        <div className="ui-field">
          <label className="ui-label" htmlFor="f-last">
            {t('users.filter.lastActive')}
          </label>
          <Select
            id="f-last"
            value={draft.active ?? ''}
            onChange={(e) =>
              setDraft((prev) => ({
                ...prev,
                active: (e.target.value || undefined) as LastActiveFilter | undefined,
              }))
            }
          >
            <option value="">{t('users.filter.lastItems.any')}</option>
            <option value="week">{t('users.filter.lastItems.week')}</option>
            <option value="stale30">{t('users.filter.lastItems.stale30')}</option>
            <option value="never">{t('users.filter.lastItems.never')}</option>
          </Select>
        </div>
      </div>
      <div className={cn('ui-popover__foot', 'ui-popover__foot--actions')}>
        <Button variant="ghost" size="sm" onClick={() => setDraft(NO_FILTERS)}>
          {t('users.clearFilters')}
        </Button>
        <span className="ui-spacer" />
        <Button variant="secondary" size="sm" onClick={onCancel}>
          {t('users.filter.cancel')}
        </Button>
        <Button variant="primary" size="sm" onClick={() => onApply(draft)}>
          {matches === undefined
            ? t('users.filter.applyNoCount')
            : t('users.filter.apply', { count: matches })}
        </Button>
      </div>
    </div>
  )
}
