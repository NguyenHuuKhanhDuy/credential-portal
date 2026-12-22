import type { TFunction } from 'i18next'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { useGetApiDashboard } from '@/shared/api/generated/endpoints/dashboard/dashboard'
import type { DashboardActivity, DashboardSetup, DashboardTodo } from '@/shared/api/generated/models'
import { useAuth } from '@/shared/auth/authStore'
import { AppLink } from '@/shared/lib/AppLink'
import { Dash, DescriptionList, ItemList, ListItem, Slot, Stat, Widget } from '@/shared/ui/admin'
import { Avatar, initialsOf, Progress, Skeleton, toneFor } from '@/shared/ui/controls'
import {
  IconAlertCircle,
  IconBuilding,
  IconCheckCircle,
  IconClock,
  IconLock,
  IconUserPlus,
} from '@/shared/ui/icons'
import { formatDate } from '@/shared/i18n'
import { Page, PageHead } from '@/shared/ui/layout'
import { greetingKey, greetingName, longDate, activityTime } from './format'

const TODO_VIEW: Record<string, { icon: ReactNode; to: string; search?: Record<string, unknown> }> = {
  pending_invites: { icon: <IconUserPlus />, to: '/admin/users', search: { status: 'pending' } },
  missing_two_factor: { icon: <IconLock />, to: '/admin/users' },
  no_department: { icon: <IconBuilding />, to: '/admin/departments' },
  locked_accounts: { icon: <IconAlertCircle />, to: '/admin/users', search: { status: 'locked' } },
}

const FALLBACK_TODO: { icon: ReactNode; to: string; search?: Record<string, unknown> } = {
  icon: <IconAlertCircle />,
  to: '/admin/users',
}

const SETUP_VIEW: Record<string, { to: string }> = {
  company: { to: '/admin/settings' },
  department: { to: '/admin/departments' },
  invite_users: { to: '/admin/users/import' },
  two_factor: { to: '/admin/settings' },
}

function WidgetHead({
  title,
  desc,
  link,
}: {
  title: string
  desc?: string
  link?: { to: string; label: string }
}) {
  return (
    <div className="ui-card__header">
      {desc ? (
        <div>
          <h2 className="ui-card__title">{title}</h2>
          <p className="ui-card__desc">{desc}</p>
        </div>
      ) : (
        <h2 className="ui-card__title">{title}</h2>
      )}
      {link ? (
        <div className="ui-card__actions">
          <AppLink to={link.to} className="ui-link">
            {link.label}
          </AppLink>
        </div>
      ) : null}
    </div>
  )
}

function TodoWidget({ todos }: { todos: DashboardTodo[] }) {
  const { t } = useTranslation('admin')
  return (
    <Widget size={8}>
      <WidgetHead title={t('dashboard.todo.title')} desc={t('dashboard.todo.desc')} />
      <div className="ui-card__body">
        {todos.length === 0 ? (
          <p className="ui-muted">{t('dashboard.todo.empty')}</p>
        ) : (
          <ItemList>
            {todos.map((todo) => {
              const view = TODO_VIEW[todo.key ?? ''] ?? FALLBACK_TODO
              const sub = todoSub(todo, t)
              return (
                <li key={todo.key} className="ui-list__item">
                  {view.icon}
                  <span className="ui-list__text">
                    <span className="ui-strong">
                      {t(`dashboard.todo.${todo.key}.title`, { count: todo.count })}
                    </span>
                    {sub ? <span className="ui-list__sub">{sub}</span> : null}
                  </span>
                  <AppLink to={view.to} search={view.search} className="ui-btn ui-btn--secondary ui-btn--sm">
                    {t(`dashboard.todo.${todo.key}.action`)}
                  </AppLink>
                </li>
              )
            })}
          </ItemList>
        )}
      </div>
    </Widget>
  )
}

function todoSub(todo: DashboardTodo, t: TFunction): string | null {
  if (todo.key === 'pending_invites' && (todo.extra ?? 0) > 0) {
    return t('dashboard.todo.pending_invites.sub', { count: todo.extra })
  }
  if (todo.key === 'missing_two_factor' && todo.deadline) {
    return t('dashboard.todo.missing_two_factor.sub', { date: formatDate(todo.deadline) })
  }
  if (todo.key === 'no_department') {
    return t('dashboard.todo.no_department.sub')
  }
  if (todo.key === 'locked_accounts' && (todo.extra ?? 0) > 0) {
    return t('dashboard.todo.locked_accounts.sub', { count: todo.extra })
  }
  return null
}

function ActivityWidget({ rows }: { rows: DashboardActivity[] }) {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  return (
    <Widget size={8}>
      <WidgetHead
        title={t('dashboard.activity.title')}
        link={{ to: '/admin/audit', label: t('dashboard.activity.open') }}
      />
      <div className="ui-card__body">
        {rows.length === 0 ? (
          <p className="ui-muted">{t('dashboard.activity.empty')}</p>
        ) : (
          <ItemList>
            {rows.map((row) => (
              <ListItem
                key={row.id}
                icon={
                  <Avatar
                    size="sm"
                    initials={initialsOf(row.actorName ?? '')}
                    tone={toneFor(row.actorName ?? '')}
                  />
                }
                title={row.summary ? `${row.actorName} · ${row.summary}` : row.actorName}
                sub={activityTime(row.at ?? '', me?.preferences?.timeZone, {
                  today: t('dashboard.activity.today'),
                  yesterday: t('dashboard.activity.yesterday'),
                })}
              />
            ))}
          </ItemList>
        )}
      </div>
    </Widget>
  )
}

function SetupWidget({ setup }: { setup: DashboardSetup }) {
  const { t } = useTranslation('admin')
  const completed = setup.completed ?? 0
  const total = setup.total ?? 4
  return (
    <Widget size={8}>
      <div className="ui-card__header">
        <div>
          <h2 className="ui-card__title">{t('dashboard.setup.title')}</h2>
          <p className="ui-card__desc">{t('dashboard.setup.desc', { done: completed, total })}</p>
        </div>
        <div className="ui-card__actions">
          <Progress
            percent={(completed / total) * 100}
            label={t('dashboard.setup.progress', { done: completed, total })}
          />
        </div>
      </div>
      <div className="ui-card__body">
        <ItemList>
          {(setup.steps ?? []).map((step) => {
            const key = step.key ?? ''
            return (
              <li key={key} className="ui-list__item">
                {step.done ? <IconCheckCircle /> : <IconClock />}
                <span className="ui-list__text">
                  <span className="ui-strong">{t(`dashboard.setup.steps.${key}.title`)}</span>
                  <span className="ui-list__sub">
                    {t(`dashboard.setup.steps.${key}.${step.done ? 'doneSub' : 'sub'}`)}
                  </span>
                </span>
                {step.done ? (
                  <span className="ui-status-text ui-status-text--success">{t('dashboard.setup.done')}</span>
                ) : (
                  <AppLink
                    to={SETUP_VIEW[key]?.to ?? '/admin/users'}
                    className="ui-btn ui-btn--secondary ui-btn--sm"
                  >
                    {t(`dashboard.setup.steps.${key}.action`)}
                  </AppLink>
                )}
              </li>
            )
          })}
        </ItemList>
      </div>
    </Widget>
  )
}

function DashboardSkeleton() {
  return (
    <Dash>
      <Widget size={8}>
        <div className="ui-card__header">
          <Skeleton width="160px" />
        </div>
        <div className="ui-card__body ui-stack">
          <Skeleton width="70%" />
          <Skeleton width="55%" />
        </div>
      </Widget>
      <Widget size={4}>
        <div className="ui-card__header">
          <Skeleton width="120px" />
        </div>
        <div className="ui-card__body ui-stack">
          <Skeleton width="80px" />
          <Skeleton width="100%" />
          <Skeleton width="100%" />
        </div>
      </Widget>
      <Widget size={8}>
        <div className="ui-card__header">
          <Skeleton width="180px" />
        </div>
        <div className="ui-card__body ui-stack">
          <Skeleton width="85%" />
          <Skeleton width="75%" />
          <Skeleton width="80%" />
        </div>
      </Widget>
    </Dash>
  )
}

export function DashboardPage() {
  const { t, i18n } = useTranslation('admin')
  const { me } = useAuth()
  const query = useGetApiDashboard()
  const data = query.data?.data.data
  const now = new Date()

  return (
    <Page>
      <PageHead
        title={t(`dashboard.greeting.${greetingKey(now.getHours())}`, {
          name: greetingName(me?.fullName ?? ''),
        })}
        desc={longDate(now, i18n.language, me?.preferences?.timeZone)}
      />
      {query.isPending ? (
        <div aria-busy="true">
          <DashboardSkeleton />
        </div>
      ) : (
        <Dash>
          {data?.setup ? (
            <SetupWidget setup={data.setup} />
          ) : (
            <>
              <TodoWidget todos={data?.todos ?? []} />
              {data?.users ? (
                <Widget size={4}>
                  <WidgetHead
                    title={t('dashboard.users.title')}
                    link={{ to: '/admin/users', label: t('dashboard.users.view') }}
                  />
                  <div className="ui-card__body ui-stack">
                    <Stat
                      value={data.users.total}
                      label={t('dashboard.users.caption', { count: data.users.addedLast7Days })}
                    />
                    <DescriptionList
                      items={[
                        { label: t('dashboard.users.active'), value: data.users.active },
                        { label: t('dashboard.users.pending'), value: data.users.pending },
                        { label: t('dashboard.users.locked'), value: data.users.locked },
                      ]}
                    />
                  </div>
                </Widget>
              ) : null}
              {data?.recentActivity ? <ActivityWidget rows={data.recentActivity} /> : null}
            </>
          )}
          <Slot>{t('dashboard.slot')}</Slot>
        </Dash>
      )}
    </Page>
  )
}
