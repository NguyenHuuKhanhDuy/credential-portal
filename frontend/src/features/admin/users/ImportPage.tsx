import { useQueryClient } from '@tanstack/react-query'
import { useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { postApiUsersImport, postApiUsersImportPreview } from '@/shared/api/generated/endpoints/users/users'
import type { ImportRowDto, ImportUsersResponse, UserImportPreview } from '@/shared/api/generated/models'
import { errorText } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { Badge, Button, Segmented } from '@/shared/ui/controls'
import { Dropzone, Steps } from '@/shared/ui/admin'
import { Table, TableWrap, Th } from '@/shared/ui/data'
import { SaveBar } from '@/shared/ui/domain'
import { Alert, useToast } from '@/shared/ui/feedback'
import { IconCheckCircle, IconChevronLeft, IconDownload, IconUpload } from '@/shared/ui/icons'
import { Page } from '@/shared/ui/layout'

const MAX_BYTES = 2_000_000
const VISIBLE_ROWS = 100
const TEMPLATE =
  'email,ho_ten,vai_tro,ma_phong,chuc_danh\nlan.vo@congty.vn,Võ Thị Lan,Nhân viên,KD,Nhân viên kinh doanh\n'

type Existing = 'skip' | 'update'
type Filter = 'all' | 'review'

function saveText(name: string, content: string) {
  const url = URL.createObjectURL(new Blob(['﻿' + content], { type: 'text/csv;charset=utf-8' }))
  const link = document.createElement('a')
  link.href = url
  link.download = name
  document.body.appendChild(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}

function cell(value: string): string {
  return /[",\r\n]/.test(value) ? `"${value.replace(/"/g, '""')}"` : value
}

export function ImportPage() {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const queryClient = useQueryClient()
  const input = useRef<HTMLInputElement>(null)
  const [step, setStep] = useState(0)
  const [content, setContent] = useState('')
  const [fileName, setFileName] = useState('')
  const [preview, setPreview] = useState<UserImportPreview | null>(null)
  const [fileError, setFileError] = useState<string | null>(null)
  const [existing, setExisting] = useState<Existing>('skip')
  const [filter, setFilter] = useState<Filter>('all')
  const [busy, setBusy] = useState(false)
  const [result, setResult] = useState<ImportUsersResponse | null>(null)

  const restart = () => {
    setStep(0)
    setContent('')
    setFileName('')
    setPreview(null)
    setFileError(null)
    setExisting('skip')
    setFilter('all')
    setResult(null)
  }

  const openPicker = () => {
    input.current?.click()
  }

  const readFile = async (file: File) => {
    setFileError(null)
    if (!file.name.toLowerCase().endsWith('.csv')) {
      setFileError(t('userImport.errors.notCsv'))
      return
    }
    if (file.size > MAX_BYTES) {
      setFileError(t('userImport.errors.tooLarge'))
      return
    }
    let text: string
    try {
      text = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer())
    } catch {
      setFileError(t('userImport.errors.notUtf8'))
      return
    }
    setBusy(true)
    try {
      const res = await postApiUsersImportPreview({ content: text })
      setContent(text)
      setFileName(file.name)
      setPreview(res.data.data ?? null)
      setFilter('all')
      setStep(1)
    } catch (error) {
      setFileError(error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'))
    } finally {
      setBusy(false)
    }
  }

  const onFiles = (files: FileList | null) => {
    const file = files?.[0]
    if (file) {
      void readFile(file)
    }
  }

  const commit = async () => {
    setBusy(true)
    try {
      const res = await postApiUsersImport({ content, existing })
      setResult(res.data.data ?? null)
      setStep(2)
      await queryClient.invalidateQueries({
        predicate: (q) => typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith('/api/users'),
      })
    } catch (error) {
      toast.show({
        tone: 'danger',
        title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
      })
    } finally {
      setBusy(false)
    }
  }

  const downloadErrors = () => {
    const bad = (preview?.rows ?? []).filter((r) => r.status === 'invalid')
    const header = ['email', 'ho_ten', 'vai_tro', 'ma_phong', 'chuc_danh', t('userImport.errorColumn')].join(
      ',',
    )
    const lines = bad.map((r) =>
      [
        r.email,
        r.fullName,
        r.role,
        r.department,
        r.jobTitle,
        (r.errors ?? []).map((e) => t(`userImport.cellErrors.${e.code}`)).join('; '),
      ]
        .map((v) => cell(v ?? ''))
        .join(','),
    )
    saveText('loi-nhap-nguoi-dung.csv', [header, ...lines].join('\n') + '\n')
  }

  const rows = preview?.rows ?? []
  const review = rows.filter((r) => r.status !== 'ready')
  const shown = (filter === 'review' ? review : rows).slice(0, VISIBLE_ROWS)
  const toInvite = preview?.toInvite ?? 0
  const invalid = preview?.invalid ?? 0
  const existingCount = preview?.existing ?? 0

  return (
    <Page>
      <div className="ui-page-head ui-page-head--top">
        <AppLink
          to="/admin/users"
          className="ui-btn ui-btn--secondary ui-btn--icon"
          aria-label={t('userImport.back')}
        >
          <IconChevronLeft />
        </AppLink>
        <div>
          <div className="ui-title-row">
            <h1 className="ui-page-title">{t('userImport.title')}</h1>
          </div>
          <p className="ui-page-desc">{t('userImport.desc')}</p>
          <p className="ui-meta">{t('userImport.meta')}</p>
        </div>
        <div className="ui-toolbar ui-spacer">
          <Button variant="secondary" onClick={() => saveText('mau-nhap-nguoi-dung.csv', TEMPLATE)}>
            <IconDownload />
            {t('userImport.template')}
          </Button>
        </div>
      </div>

      <Steps
        label={t('userImport.stepsLabel')}
        steps={t('userImport.steps', { returnObjects: true }) as unknown as string[]}
        current={step === 2 ? 3 : step}
      />

      <input
        ref={input}
        type="file"
        accept=".csv,text/csv"
        hidden
        data-testid="import-file"
        onChange={(e) => {
          onFiles(e.target.files)
          e.target.value = ''
        }}
      />

      {step === 0 ? (
        <>
          {fileError ? (
            <Alert tone="danger" title={t('userImport.wrongFile.title')}>
              {fileError}
            </Alert>
          ) : null}
          <Dropzone
            icon={<IconUpload />}
            title={busy ? t('userImport.checking') : t('userImport.dropzone.title')}
            text={t('userImport.dropzone.text')}
            state={fileError ? 'error' : undefined}
            onOpen={openPicker}
            onFiles={(files) => onFiles(files)}
          />
        </>
      ) : null}

      {step === 1 && preview ? (
        <>
          <div className="ui-toolbar">
            <span className="ui-strong">{fileName}</span>
            <span className="ui-muted">{t('userImport.rows', { count: preview.totalRows ?? 0 })}</span>
            <Badge tone="success">{t('userImport.willInvite', { count: toInvite })}</Badge>
            {invalid > 0 ? <Badge tone="danger">{t('userImport.invalid', { count: invalid })}</Badge> : null}
            {existingCount > 0 ? (
              <Badge tone="warning">{t('userImport.existing', { count: existingCount })}</Badge>
            ) : null}
            <Button variant="ghost" size="sm" className="ui-spacer" onClick={restart}>
              {t('userImport.pickOther')}
            </Button>
          </div>

          <div className="ui-toolbar">
            <Segmented<Filter>
              mode="tabs"
              label={t('userImport.filterLabel')}
              value={filter}
              onChange={setFilter}
              items={[
                { value: 'all', label: t('userImport.filterAll'), count: rows.length },
                { value: 'review', label: t('userImport.filterReview'), count: review.length },
              ]}
            />
            <span className="ui-muted">{t('userImport.hint')}</span>
          </div>

          <TableWrap>
            <Table>
              <thead>
                <tr>
                  <Th width={7} num>
                    {t('userImport.cols.line')}
                  </Th>
                  <Th width={24}>email</Th>
                  <Th width={18}>ho_ten</Th>
                  <Th width={16}>vai_tro</Th>
                  <Th width={15}>ma_phong</Th>
                  <Th width={20}>{t('userImport.cols.result')}</Th>
                </tr>
              </thead>
              <tbody>
                {shown.map((row) => (
                  <PreviewRow key={row.line} row={row} />
                ))}
              </tbody>
            </Table>
          </TableWrap>

          {existingCount > 0 ? (
            <section className="ui-card">
              <div className="ui-card__body ui-stack ui-stack--sm">
                <span className="ui-strong">
                  {t('userImport.existingCard.title', { count: existingCount })}
                </span>
                <label className="ui-choice">
                  <input
                    type="radio"
                    className="ui-radio"
                    name="dup"
                    checked={existing === 'skip'}
                    onChange={() => setExisting('skip')}
                  />
                  <span className="ui-label">{t('userImport.existingCard.skip')}</span>
                </label>
                <label className="ui-choice">
                  <input
                    type="radio"
                    className="ui-radio"
                    name="dup"
                    checked={existing === 'update'}
                    onChange={() => setExisting('update')}
                  />
                  <span className="ui-label">{t('userImport.existingCard.update')}</span>
                </label>
              </div>
            </section>
          ) : null}

          <SaveBar
            message={<strong>{t('userImport.savebar.main', { count: toInvite })}</strong>}
            meta={
              existing === 'update' && existingCount > 0
                ? t('userImport.savebar.metaUpdate', { invalid, existing: existingCount })
                : t('userImport.savebar.meta', { invalid, existing: existingCount })
            }
          >
            {invalid > 0 ? (
              <Button variant="ghost" onClick={downloadErrors}>
                <IconDownload />
                {t('userImport.downloadErrors')}
              </Button>
            ) : null}
            <Button
              variant="primary"
              loading={busy}
              disabled={toInvite === 0 && !(existing === 'update' && existingCount > 0)}
              onClick={() => void commit()}
            >
              {t('userImport.submit', { count: toInvite })}
            </Button>
          </SaveBar>
        </>
      ) : null}

      {step === 2 && result ? (
        <>
          <Alert tone="success" icon={<IconCheckCircle />} title={t('userImport.done.title')}>
            <div>{t('userImport.done.invited', { count: result.invited ?? 0 })}</div>
            {(result.updated ?? 0) > 0 ? (
              <div>{t('userImport.done.updated', { count: result.updated })}</div>
            ) : null}
            {(result.skippedInvalid ?? 0) + (result.skippedExisting ?? 0) > 0 ? (
              <div>
                {t('userImport.done.skipped', {
                  count: (result.skippedInvalid ?? 0) + (result.skippedExisting ?? 0),
                })}
              </div>
            ) : null}
          </Alert>
          <div className="ui-toolbar">
            <AppLink to="/admin/users" className="ui-btn ui-btn--primary">
              {t('userImport.done.toList')}
            </AppLink>
            <Button variant="secondary" onClick={restart}>
              {t('userImport.done.again')}
            </Button>
          </div>
        </>
      ) : null}
    </Page>
  )
}

function PreviewRow({ row }: { row: ImportRowDto }) {
  const { t } = useTranslation('admin')
  const errorFor = (field: string) => (row.errors ?? []).find((e) => e.field === field)
  const render = (field: string, value: string | null | undefined, mono?: boolean) => {
    const error = errorFor(field)
    const cls = [error ? 'ui-cell-error' : '', mono ? 'ui-mono' : ''].filter(Boolean).join(' ')
    return (
      <td className={cls || undefined}>
        {value}
        {error ? (
          <span className="ui-cell-error__msg">{t(`userImport.cellErrors.${error.code}`)}</span>
        ) : null}
      </td>
    )
  }
  const tone = row.status === 'ready' ? 'success' : row.status === 'exists' ? 'warning' : 'danger'
  return (
    <tr>
      <td className="ui-num ui-muted">{row.line}</td>
      {render('email', row.email, true)}
      {render('ho_ten', row.fullName)}
      {render('vai_tro', row.role)}
      {render('ma_phong', row.department, true)}
      <td>
        <Badge tone={tone}>{t(`userImport.results.${row.status ?? 'invalid'}`)}</Badge>
      </td>
    </tr>
  )
}
