import { useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import {
  deleteApiDepartmentsId,
  getApiDepartmentsId,
} from '@/shared/api/generated/endpoints/departments/departments'
import type { DepartmentDetail, DepartmentNode } from '@/shared/api/generated/models'
import { errorText } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { Button } from '@/shared/ui/controls'
import { useToast } from '@/shared/ui/feedback'
import { IconTrash, IconWarning } from '@/shared/ui/icons'
import { ConfirmDialog, Dialog } from '@/shared/ui/overlays'
import { DepartmentFormDialog } from './DepartmentFormDialog'
import { markOf, tintOf } from './marks'

type DialogState =
  | { kind: 'create'; parentId?: string }
  | { kind: 'edit'; department: DepartmentDetail }
  | { kind: 'confirm'; node: DepartmentNode }
  | { kind: 'blocked'; node: DepartmentNode }

type Options = {
  nodes: DepartmentNode[]
  refresh: () => Promise<void>
  onSaved: (id: string, created: boolean) => void
  onDeleted: () => void
}

function BlockedDialog({ node, onClose }: { node: DepartmentNode; onClose: () => void }) {
  const { t } = useTranslation('admin')
  const members = node.memberCount ?? 0
  const children = node.childCount ?? 0
  const description =
    members > 0 && children > 0
      ? t('departments.blocked.both', { children })
      : children > 0
        ? t('departments.blocked.children', { children })
        : t('departments.blocked.members')

  return (
    <Dialog
      open
      onOpenChange={(next) => {
        if (!next) {
          onClose()
        }
      }}
      icon={<IconWarning />}
      iconTone="warning"
      title={t('departments.blocked.title', { name: node.name })}
      description={description}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            {t('departments.blocked.close')}
          </Button>
          <AppLink
            to="/admin/departments/$departmentId"
            params={{ departmentId: node.id ?? '' }}
            className="ui-btn ui-btn--primary"
            onClick={onClose}
          >
            {t('departments.blocked.open')}
          </AppLink>
        </>
      }
    >
      <div className="ui-dialog__lead">
        <span className={`ui-role__mark ui-tint-${tintOf(node)}`}>{markOf(node)}</span>
        <span dangerouslySetInnerHTML={{ __html: t('departments.blocked.lead', { members, children }) }} />
      </div>
    </Dialog>
  )
}

/** Dialog state and actions shared by the department list and detail pages. */
export function useDepartmentActions({ nodes, refresh, onSaved, onDeleted }: Options): {
  create: (parentId?: string) => void
  edit: (id: string) => Promise<void>
  remove: (node: DepartmentNode) => void
  dialogs: ReactNode
} {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const [dialog, setDialog] = useState<DialogState | null>(null)
  const [busy, setBusy] = useState(false)
  const close = () => setDialog(null)

  const fail = (e: unknown) => {
    toast.show({
      tone: 'danger',
      title: e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'),
    })
  }

  const edit = async (id: string) => {
    try {
      const response = await getApiDepartmentsId(id)
      setDialog({ kind: 'edit', department: response.data.data as DepartmentDetail })
    } catch (e) {
      fail(e)
    }
  }

  const remove = (node: DepartmentNode) => {
    const inUse = (node.directMemberCount ?? 0) > 0 || (node.childCount ?? 0) > 0
    setDialog(inUse ? { kind: 'blocked', node } : { kind: 'confirm', node })
  }

  const confirmDelete = async (node: DepartmentNode) => {
    setBusy(true)
    try {
      await deleteApiDepartmentsId(node.id ?? '')
      toast.show({ tone: 'success', title: t('departments.remove.done', { name: node.name }) })
      close()
      await refresh()
      onDeleted()
    } catch (e) {
      if (e instanceof ApiError && e.code === 'DEPARTMENT_NOT_EMPTY') {
        setDialog({ kind: 'blocked', node })
        await refresh()
      } else {
        close()
        fail(e)
      }
    } finally {
      setBusy(false)
    }
  }

  const dialogs = (
    <>
      <DepartmentFormDialog
        open={dialog?.kind === 'create' || dialog?.kind === 'edit'}
        editing={dialog?.kind === 'edit' ? dialog.department : null}
        parentId={dialog?.kind === 'create' ? dialog.parentId : null}
        nodes={nodes}
        onClose={close}
        onSaved={(id, created, name) => {
          toast.show({
            tone: 'success',
            title: t(created ? 'departments.form.created' : 'departments.form.saved', { name }),
          })
          onSaved(id, created)
          void refresh()
        }}
      />
      {dialog?.kind === 'blocked' ? <BlockedDialog node={dialog.node} onClose={close} /> : null}
      <ConfirmDialog
        open={dialog?.kind === 'confirm'}
        onOpenChange={(next) => {
          if (!next) {
            close()
          }
        }}
        icon={<IconTrash />}
        title={t('departments.remove.title', { name: dialog?.kind === 'confirm' ? dialog.node.name : '' })}
        description={t('departments.remove.desc')}
        confirmLabel={t('departments.remove.confirm')}
        cancelLabel={t('departments.remove.cancel')}
        danger
        loading={busy}
        onConfirm={() => {
          if (dialog?.kind === 'confirm') {
            void confirmDelete(dialog.node)
          }
        }}
      />
    </>
  )

  return {
    create: (parentId) => setDialog({ kind: 'create', parentId }),
    edit,
    remove,
    dialogs,
  }
}
