/** Mirrors the backend's rules for template HTML so the editor can flag problems while typing. The server checks again on save. */
export type HtmlIssueCode =
  | 'required'
  | 'tooLarge'
  | 'unknown'
  | 'syntax'
  | 'missing'
  | 'forbiddenTag'
  | 'forbiddenAttribute'
  | 'forbiddenUrl'
  | 'forbiddenImage'
  | 'linkMustBeVariable'

export type HtmlIssue = {
  code: HtmlIssueCode
  variable?: string
  suggestion?: string
  line?: number
}

export type HtmlContext = { variables: string[]; required: string[]; links: string[] }

export const MAX_HTML_BYTES = 100 * 1024

const FORBIDDEN_TAGS = [
  'script',
  'iframe',
  'frame',
  'frameset',
  'form',
  'object',
  'embed',
  'applet',
  'base',
  'link',
  'meta',
  'style',
  'input',
  'button',
  'textarea',
  'select',
  'option',
  'svg',
  'math',
  'video',
  'audio',
  'canvas',
]
const URL_ATTRIBUTES = ['href', 'src', 'action', 'formaction', 'xlink:href', 'background', 'poster', 'srcset']

const VARIABLE = /\{\{([\s\S]*?)\}\}/g
const PLAIN_NAME = /^[a-z][a-z0-9_]*$/
const WHOLE_VARIABLE = /^\{\{\s*([a-z][a-z0-9_]*)\s*\}\}$/
const COMMENT = /<!--[\s\S]*?-->/g
const TAG = /<(\/?)([A-Za-z][A-Za-z0-9:-]*)((?:"[^"]*"|'[^']*'|[^'">])*)>/g
const ATTRIBUTE = /([^\s"'<>/=]+)(?:\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'=<>`]+)))?/g

const NAMED_ENTITIES: Record<string, string> = {
  amp: '&',
  lt: '<',
  gt: '>',
  quot: '"',
  apos: "'",
  colon: ':',
  tab: '\t',
  newline: '\n',
  lpar: '(',
  rpar: ')',
}

export function utf8Bytes(text: string): number {
  return new TextEncoder().encode(text).length
}

function distance(a: string, b: string): number {
  let previous = Array.from({ length: b.length + 1 }, (_, index) => index)
  for (let i = 1; i <= a.length; i += 1) {
    const current = [i]
    for (let j = 1; j <= b.length; j += 1) {
      const cost = a[i - 1] === b[j - 1] ? 0 : 1
      current[j] = Math.min((previous[j] ?? 0) + 1, (current[j - 1] ?? 0) + 1, (previous[j - 1] ?? 0) + cost)
    }
    previous = current
  }
  return previous[b.length] ?? 0
}

/** The closest known variable when the typo is small enough to be a typo. */
export function suggestVariable(name: string, variables: string[]): string | undefined {
  let best: string | undefined
  let bestDistance = 4
  for (const variable of variables) {
    const d = distance(name.toLowerCase(), variable)
    if (d < bestDistance) {
      best = variable
      bestDistance = d
    }
  }
  return best
}

// Browsers ignore whitespace, control characters and entities inside a scheme, so the check must too.
function normalize(value: string): string {
  const decoded = value.replace(
    /&(?:#x([0-9a-f]+)|#(\d+)|([a-z]+));?/gi,
    (whole, hex?: string, dec?: string, name?: string) => {
      if (hex) {
        return String.fromCodePoint(Number.parseInt(hex, 16))
      }
      if (dec) {
        return String.fromCodePoint(Number.parseInt(dec, 10))
      }
      return NAMED_ENTITIES[(name ?? '').toLowerCase()] ?? whole
    },
  )
  let out = ''
  for (const char of decoded) {
    const code = char.codePointAt(0) ?? 0
    if (!/\s/.test(char) && code > 31 && code !== 127) {
      out += char.toLowerCase()
    }
  }
  return out
}

function blank(value: string): string {
  return value.replace(/[^\n]/g, ' ')
}

export function checkHtml(html: string, context: HtmlContext): HtmlIssue[] {
  if (html.trim() === '') {
    return [{ code: 'required' }]
  }
  const issues: HtmlIssue[] = []
  if (utf8Bytes(html) > MAX_HTML_BYTES) {
    issues.push({ code: 'tooLarge' })
  }
  const starts = [0]
  for (let i = 0; i < html.length; i += 1) {
    if (html[i] === '\n') {
      starts.push(i + 1)
    }
  }
  const lineOf = (index: number): number => {
    let low = 0
    let high = starts.length - 1
    while (low < high) {
      const mid = Math.ceil((low + high) / 2)
      if ((starts[mid] ?? 0) <= index) {
        low = mid
      } else {
        high = mid - 1
      }
    }
    return low + 1
  }
  const masked = html.replace(COMMENT, blank)
  const used = new Set<string>()

  let rest = masked
  for (const match of masked.matchAll(VARIABLE)) {
    const index = match.index ?? 0
    const inner = (match[1] ?? '').trim()
    if (!PLAIN_NAME.test(inner)) {
      issues.push({ code: 'syntax', variable: inner, line: lineOf(index) })
    } else if (!context.variables.includes(inner)) {
      issues.push({
        code: 'unknown',
        variable: inner,
        suggestion: suggestVariable(inner, context.variables),
        line: lineOf(index),
      })
    } else {
      used.add(inner)
    }
    rest = rest.slice(0, index) + blank(match[0]) + rest.slice(index + match[0].length)
  }
  const open = rest.indexOf('{{')
  if (open >= 0) {
    issues.push({ code: 'syntax', variable: '{{', line: lineOf(open) })
  }

  for (const tag of masked.matchAll(TAG)) {
    if (tag[1] === '/') {
      continue
    }
    const line = lineOf(tag.index ?? 0)
    const name = (tag[2] ?? '').toLowerCase()
    if (name === 'img') {
      issues.push({ code: 'forbiddenImage', variable: name, line })
    } else if (FORBIDDEN_TAGS.includes(name)) {
      issues.push({ code: 'forbiddenTag', variable: name, line })
    }
    for (const attribute of (tag[3] ?? '').matchAll(ATTRIBUTE)) {
      const attributeName = (attribute[1] ?? '').toLowerCase()
      const value = attribute[2] ?? attribute[3] ?? attribute[4] ?? ''
      if (attributeName.startsWith('on')) {
        issues.push({ code: 'forbiddenAttribute', variable: attributeName, line })
        continue
      }
      const normalized = normalize(value)
      if (
        normalized.includes('javascript:') ||
        normalized.includes('vbscript:') ||
        normalized.includes('expression(') ||
        normalized.includes('url(') ||
        (URL_ATTRIBUTES.includes(attributeName) && normalized.startsWith('data:'))
      ) {
        issues.push({ code: 'forbiddenUrl', variable: attributeName, line })
        continue
      }
      if (name === 'a' && attributeName === 'href') {
        const whole = WHOLE_VARIABLE.exec(value.trim())
        if (!whole || !context.links.includes(whole[1] ?? '')) {
          issues.push({ code: 'linkMustBeVariable', suggestion: context.links[0], line })
        }
      }
    }
  }

  for (const name of context.required) {
    if (!used.has(name)) {
      issues.push({ code: 'missing', variable: name })
    }
  }

  const seen = new Set<string>()
  return issues
    .filter((issue) => {
      const id = `${issue.code}|${issue.variable ?? ''}|${issue.line ?? ''}`
      if (seen.has(id)) {
        return false
      }
      seen.add(id)
      return true
    })
    .sort((a, b) => (a.line ?? Number.MAX_SAFE_INTEGER) - (b.line ?? Number.MAX_SAFE_INTEGER))
}
