import { checkHtml, suggestVariable, type HtmlContext, type HtmlIssueCode } from './htmlRules'

/** Text by field name. Which fields exist comes from the backend, so a new field needs no change here. */
export type TemplateText = Record<string, string>

export type FieldName = string

export type FieldDef = { name: string; limit?: number | null; required?: boolean; multiline?: boolean }
export type TemplateLanguage = 'vi' | 'en'

export const LANGUAGES: TemplateLanguage[] = ['vi', 'en']

export const HTML_FIELD = 'html'

export type IssueCode = 'tooLong' | HtmlIssueCode
export type FieldIssue = {
  field: FieldName
  code: IssueCode
  variable?: string
  suggestion?: string
  line?: number
}

const VARIABLE = /\{\{([^{}]*)\}\}/g
const PLAIN_NAME = /^[a-z_][a-z0-9_]*$/

export function toText(value: Record<string, string> | undefined, fields: FieldDef[]): TemplateText {
  const text: TemplateText = {}
  for (const field of fields) {
    text[field.name] = value?.[field.name] ?? ''
  }
  return text
}

function checkVariables(field: FieldName, value: string, variables: string[], issues: FieldIssue[]) {
  for (const match of value.matchAll(VARIABLE)) {
    const name = (match[1] ?? '').trim()
    if (!PLAIN_NAME.test(name)) {
      issues.push({ field, code: 'syntax', variable: name })
    } else if (!variables.includes(name)) {
      issues.push({ field, code: 'unknown', variable: name, suggestion: suggestVariable(name, variables) })
    }
  }
  const rest = value.replace(VARIABLE, '')
  if (rest.includes('{{') || rest.includes('}}')) {
    issues.push({ field, code: 'syntax' })
  }
}

export function validateText(text: TemplateText, fields: FieldDef[], context: HtmlContext): FieldIssue[] {
  const issues: FieldIssue[] = []
  for (const definition of fields) {
    const field = definition.name
    const value = text[field] ?? ''
    if (field === HTML_FIELD) {
      for (const issue of checkHtml(value, context)) {
        issues.push({ ...issue, field })
      }
      continue
    }
    if (definition.required && value.trim() === '') {
      issues.push({ field, code: 'required' })
      continue
    }
    const limit = definition.limit ?? undefined
    if (limit !== undefined && value.length > limit) {
      issues.push({ field, code: 'tooLong' })
    }
    checkVariables(field, value, context.variables, issues)
  }
  return issues
}

const SERVER_CODES: Record<string, IssueCode> = {
  required: 'required',
  too_long: 'tooLong',
  too_large: 'tooLarge',
  unknown_variable: 'unknown',
  missing_variable: 'missing',
  forbidden_tag: 'forbiddenTag',
  forbidden_attribute: 'forbiddenAttribute',
  forbidden_url: 'forbiddenUrl',
  forbidden_image: 'forbiddenImage',
  link_must_be_variable: 'linkMustBeVariable',
}

/** Maps what the backend reports (snake_case codes) onto the same shape the form already shows. */
export function fromServerIssues(raw: unknown, fields: FieldDef[]): FieldIssue[] {
  if (!Array.isArray(raw)) {
    return []
  }
  const issues: FieldIssue[] = []
  for (const item of raw as Array<{
    field?: string
    code?: string
    variable?: string | null
    suggestion?: string | null
    line?: number | null
  }>) {
    const field = item.field
    if (!field || !fields.some((definition) => definition.name === field)) {
      continue
    }
    issues.push({
      field,
      code: SERVER_CODES[item.code ?? ''] ?? 'syntax',
      variable: item.variable ?? undefined,
      suggestion: item.suggestion ?? undefined,
      line: item.line ?? undefined,
    })
  }
  return issues
}

/** Plain-text fill, used for the subject line the mail client shows. */
export function fillPlain(text: string, sample: Record<string, string>): string {
  return text.replace(VARIABLE, (whole, raw: string) => {
    const name = raw.trim()
    return sample[name] ?? whole
  })
}

const ESCAPES: Record<string, string> = {
  '&': '&amp;',
  '<': '&lt;',
  '>': '&gt;',
  '"': '&quot;',
  "'": '&#39;',
}

/**
 * The document shown in the preview frame: the draft with sample values filled in (escaped, except ready-made markup),
 * under a policy that blocks scripts and every outside request.
 */
export function previewDocument(html: string, sample: Record<string, string>, raw: string[]): string {
  const filled = html.replace(VARIABLE, (whole, name: string) => {
    const key = name.trim()
    const value = sample[key]
    if (value === undefined) {
      return whole
    }
    return raw.includes(key) ? value : value.replace(/[&<>"']/g, (char) => ESCAPES[char] ?? char)
  })
  return [
    '<!DOCTYPE html><html><head><meta charset="utf-8">',
    '<meta http-equiv="Content-Security-Policy" content="default-src \'none\'; style-src \'unsafe-inline\'">',
    '<base target="_blank"></head><body style="margin:0;font-family:Arial,Helvetica,sans-serif">',
    filled,
    '</body></html>',
  ].join('')
}
