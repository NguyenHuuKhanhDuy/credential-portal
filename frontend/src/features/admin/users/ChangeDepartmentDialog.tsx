import { useEffect, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import {
  postApiDepartmentsIdMoveMembers,
  useGetApiDepartmentsTree,
} from '@/shared/api/generated/endpoints/departments/departments'
import type { DepartmentNode, UserDetail } from '@/shared/api/generated/models'
import { errorText } from '@/shared/i18n'
import { registerPendingWork } from '@/shared/lib/pendingWork'
import { Button, Select } from '@/shared/ui/controls'
import { Th } from '@/shared/ui/data'
import { Alert, useToast } from '@/shared/ui/feedback'
import { IconBuilding } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import {
  choicesComplete,
  type HeadChoices,
  HeadReplacementFields,
  leavingHeads,
  toReplacements,
} from '../departments/HeadReplacement'
import { indentedName } from '../departments/tree'
import { useGrants } from '../useGrants'
import { firstName } from './EditProfileDialog'

/** Number of departments directly below the given one, as the design counts "2 phòng con". */
function childCount(nodes: DepartmentNode[], parentId: string): number {
  return nodes.filter((n) => n.parentId === parentId).length
}

/** Moves one person to another department (design: "Đổi phòng ban"). */
export function ChangeDepartmentDialog({
  user,
  onClose,
  onDone,
}: {
  user: UserDetail | null
  onClose: () => void
  onDone: () => Promise<void>
}) {
  return user ? <ChangeDepartmentForm key={user.id} user={user} onClose={onClose} onDone={onDone} /> : null
}

function ChangeDepartmentForm({
  user,
  onClose,
  onDone,
}: {
  user: UserDetail
  onClose: () => void
  onDone: () => Promise<void>
}) {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const tree = useGetApiDepartmentsTree()
  const nodes = useMemo(() => tree.data?.data.data?.items ?? [], [tree.data])
  const grants = useGrants()
  // A limited administrator can only move someone into their own department.
  const choicesOfDepartment = grants.departmentLimited
    ? nodes.filter((n) => n.id === grants.departmentId || n.id === user.departmentId)
    : nodes
  const [targetId, setTargetId] = useState(user.departmentId ?? '')
  const [choices, setChoices] = useState<HeadChoices>({})
  const [busy, setBusy] = useState(false)

  const userId = user.id ?? ''
  const name = firstName(user.fullName)
  const current = nodes.find((n) => n.id === user.departmentId)
  const target = nodes.find((n) => n.id === targetId)
  const changed = !!target && targetId !== (user.departmentId ?? '')
  const movers = useMemo(() => [{ id: userId, name: user.fullName ?? '' }], [userId, user.fullName])
  const moverIds = useMemo(() => [userId], [userId])
  const leaving = useMemo(
    () => (changed ? leavingHeads(nodes, movers, targetId) : []),
    [changed, nodes, movers, targetId],
  )
  const decided = choicesComplete(leaving, choices)
  const pendingLabel = t('userDetail.deptDialog.title', { name: user.fullName ?? '' })

  useEffect(() => {
    if (!changed) {
      return undefined
    }
    return registerPendingWork(pendingLabel)
  }, [changed, pendingLabel])

  const scopeAfter = (node: DepartmentNode | undefined) => {
    if (!node) {
      return '—'
    }
    const count = childCount(nodes, node.id ?? '')
    return count > 0
      ? t('userDetail.deptDialog.scopeWithChildren', { name: node.name, count })
      : t('userDetail.deptDialog.scopeOnly', { name: node.name })
  }

  const rows: Array<{ key: string; field: string; before: string; after: string }> = []
  if (changed && target) {
    rows.push({
      key: 'department',
      field: t('userDetail.deptDialog.diff.department'),
      before: user.department || '—',
      after: target.name ?? '',
    })
    if (leaving.length > 0) {
      rows.push({
        key: 'position',
        field: t('userDetail.deptDialog.diff.position'),
        before: t('userDetail.deptDialog.head'),
        after: t('userDetail.deptDialog.member'),
      })
    }
    if (user.dataScope === 'department') {
      rows.push({
        key: 'scope',
        field: t('userDetail.deptDialog.diff.scope'),
        before: scopeAfter(current),
        after: scopeAfter(target),
      })
    }
  }

  const save = async () => {
    if (!target) {
      return
    }
    setBusy(true)
    try {
      await postApiDepartmentsIdMoveMembers(targetId, {
        userIds: [userId],
        headReplacements: toReplacements(leaving, choices),
      })
      toast.show({
        tone: 'success',
        title: t('userDetail.deptDialog.done', { name: user.fullName ?? '', department: target.name ?? '' }),
      })
      onClose()
      await onDone()
    } catch (e) {
      const message = e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK')
      toast.show({
        tone: 'danger',
        title: t('common:feedback.saveFailed'),
        text: `${message} ${t('common:feedback.inputKept')}`,
        actionLabel: t('common:feedback.retry'),
        onAction: () => void save(),
      })
    } finally {
      setBusy(false)
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(open) => {
        if (!open) {
          onClose()
        }
      }}
      size="md"
      icon={<IconBuilding />}
      iconTone="primary"
      title={pendingLabel}
      description={t('userDetail.deptDialog.desc')}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            {t('userDetail.deptDialog.cancel')}
          </Button>
          <Button
            variant="primary"
            loading={busy}
            disabled={!changed || !decided}
            onClick={() => void save()}
          >
            {changed && target
              ? t('userDetail.deptDialog.submit', { department: target.name ?? '' })
              : t('userDetail.deptDialog.submitIdle')}
          </Button>
        </>
      }
    >
      <div className="ui-field">
        <label className="ui-label" htmlFor="ud-to">
          {t('userDetail.deptDialog.to')}
          <span className="ui-label__req">*</span>
        </label>
        <Select id="ud-to" value={targetId} onChange={(e) => setTargetId(e.target.value)}>
          {!user.departmentId ? <option value="">{t('userDetail.deptDialog.choose')}</option> : null}
          {choicesOfDepartment.map((n) => (
            <option key={n.id} value={n.id}>
              {indentedName(n)}
            </option>
          ))}
        </Select>
        <span className="ui-help">
          {grants.departmentLimited ? t('grants.departmentHelp') : t('userDetail.deptDialog.help')}
        </span>
      </div>
      <HeadReplacementFields
        leaving={leaving}
        moverIds={moverIds}
        choices={choices}
        onChange={(id, value) => setChoices((c) => ({ ...c, [id]: value }))}
      />
      {rows.length > 0 ? (
        <div className="ui-stack ui-stack--sm">
          <span className="ui-label">{t('userDetail.roleDialog.diff.title')}</span>
          <table className="ui-diff">
            <thead>
              <tr>
                <Th width={30}>{t('userDetail.roleDialog.diff.item')}</Th>
                <Th width={35}>{t('userDetail.roleDialog.diff.before')}</Th>
                <Th width={35}>{t('userDetail.roleDialog.diff.after')}</Th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={row.key}>
                  <th scope="row">{row.field}</th>
                  <td className="ui-diff__old">{row.before}</td>
                  <td className="ui-diff__new">{row.after}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : null}
      <Alert tone="info" role="note">
        {t('userDetail.deptDialog.note', { name })}
      </Alert>
    </Dialog>
  )
}
