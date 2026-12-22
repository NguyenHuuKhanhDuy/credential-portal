import {
  forwardRef,
  useImperativeHandle,
  useLayoutEffect,
  useRef,
  type ChangeEvent,
  type KeyboardEvent,
  type ReactNode,
} from 'react'
import { cn } from '@/shared/lib/cn'

type TokenClass = 'ui-code__tag' | 'ui-code__attr' | 'ui-code__str' | 'ui-code__cmt' | 'ui-code__var'
type Token = { cls?: TokenClass; text: string }

const LINE_HEIGHT = 12.5 * 1.7
const PAD_TOP = 12
const VARIABLE = /\{\{[\s\S]*?\}\}/g

function plainRuns(text: string): Token[] {
  const tokens: Token[] = []
  let last = 0
  for (const match of text.matchAll(VARIABLE)) {
    const index = match.index ?? 0
    if (index > last) {
      tokens.push({ text: text.slice(last, index) })
    }
    tokens.push({ cls: 'ui-code__var', text: match[0] })
    last = index + match[0].length
  }
  if (last < text.length) {
    tokens.push({ text: text.slice(last) })
  }
  return tokens
}

/** Splits HTML into coloured pieces: comments, tag names, attribute names and values, and {{variables}}. */
export function tokenize(source: string): Token[] {
  const tokens: Token[] = []
  let i = 0
  let plainStart = 0
  const flush = (end: number) => {
    if (end > plainStart) {
      tokens.push(...plainRuns(source.slice(plainStart, end)))
    }
  }
  while (i < source.length) {
    if (source.startsWith('<!--', i)) {
      flush(i)
      const close = source.indexOf('-->', i + 4)
      const end = close < 0 ? source.length : close + 3
      tokens.push({ cls: 'ui-code__cmt', text: source.slice(i, end) })
      i = end
      plainStart = i
      continue
    }
    const next = source[i + 1] ?? ''
    if (source[i] === '<' && /[A-Za-z/]/.test(next)) {
      const nameMatch = /^<\/?([A-Za-z][A-Za-z0-9:-]*)/.exec(source.slice(i, i + 64))
      if (nameMatch) {
        flush(i)
        const open = nameMatch[0].length - (nameMatch[1] ?? '').length
        tokens.push({ text: source.slice(i, i + open) })
        tokens.push({ cls: 'ui-code__tag', text: nameMatch[1] ?? '' })
        i += nameMatch[0].length
        while (i < source.length && source[i] !== '>') {
          const char = source[i] ?? ''
          if (/\s/.test(char) || char === '/' || char === '=') {
            let j = i + 1
            while (j < source.length && /[\s/=]/.test(source[j] ?? '')) {
              j += 1
            }
            tokens.push({ text: source.slice(i, j) })
            i = j
          } else if (char === '"' || char === "'") {
            const close = source.indexOf(char, i + 1)
            const end = close < 0 ? source.length : close + 1
            tokens.push({ cls: 'ui-code__str', text: source.slice(i, end) })
            i = end
          } else {
            const attr = /^[^\s"'<>/=]+/.exec(source.slice(i, i + 128))
            const length = attr ? attr[0].length : 1
            tokens.push({ cls: attr ? 'ui-code__attr' : undefined, text: source.slice(i, i + length) })
            i += length
          }
        }
        if (i < source.length) {
          tokens.push({ text: '>' })
          i += 1
        }
        plainStart = i
        continue
      }
    }
    i += 1
  }
  flush(source.length)
  return tokens
}

function toLines(tokens: Token[]): Token[][] {
  const lines: Token[][] = [[]]
  for (const token of tokens) {
    const parts = token.text.split('\n')
    parts.forEach((part, index) => {
      if (index > 0) {
        lines.push([])
      }
      if (part !== '') {
        lines[lines.length - 1]?.push({ cls: token.cls, text: part })
      }
    })
  }
  return lines
}

function renderToken(token: Token, key: number): ReactNode {
  if (token.cls && token.cls !== 'ui-code__var' && token.text.includes('{{')) {
    return (
      <span key={key} className={token.cls}>
        {plainRuns(token.text).map((part, index) => renderToken(part, index))}
      </span>
    )
  }
  if (token.cls) {
    return (
      <span key={key} className={token.cls}>
        {token.text}
      </span>
    )
  }
  return token.text
}

export type HtmlEditorHandle = {
  insert: (text: string) => void
  jumpTo: (line: number) => void
  focus: () => void
}

type Props = {
  value: string
  onChange: (value: string) => void
  label: string
  id?: string
  errorLines?: number[]
  readOnly?: boolean
}

/**
 * A small code editor: a transparent text area on top of the coloured copy of its own text. Typing, selection, undo and
 * input methods are all the browser's own; the colours come from the kit's .ui-code__* classes.
 */
export const HtmlEditor = forwardRef<HtmlEditorHandle, Props>(function HtmlEditor(
  { value, onChange, label, id, errorLines = [], readOnly },
  ref,
) {
  const area = useRef<HTMLTextAreaElement>(null)
  const box = useRef<HTMLDivElement>(null)
  const caret = useRef<number | null>(null)
  const lines = toLines(tokenize(value))
  const failing = new Set(errorLines)

  const reveal = (line: number, center = false) => {
    const element = box.current
    if (!element) {
      return
    }
    const top = PAD_TOP + (line - 1) * LINE_HEIGHT
    const bottom = top + LINE_HEIGHT
    if (center) {
      element.scrollTop = Math.max(0, top - element.clientHeight / 2)
    } else if (top < element.scrollTop) {
      element.scrollTop = top - PAD_TOP
    } else if (bottom > element.scrollTop + element.clientHeight) {
      element.scrollTop = bottom - element.clientHeight + PAD_TOP
    }
  }

  const lineAt = (position: number): number => {
    return value.slice(0, position).split('\n').length
  }

  useLayoutEffect(() => {
    if (caret.current !== null && area.current) {
      area.current.setSelectionRange(caret.current, caret.current)
      reveal(lineAt(caret.current))
      caret.current = null
    }
  })

  useImperativeHandle(ref, () => ({
    insert: (text: string) => {
      const element = area.current
      const start = element?.selectionStart ?? value.length
      const end = element?.selectionEnd ?? value.length
      caret.current = start + text.length
      onChange(value.slice(0, start) + text + value.slice(end))
      element?.focus()
    },
    jumpTo: (line: number) => {
      const element = area.current
      if (!element) {
        return
      }
      const all = value.split('\n')
      let position = 0
      for (let i = 0; i < Math.min(line - 1, all.length); i += 1) {
        position += (all[i] ?? '').length + 1
      }
      element.focus()
      element.setSelectionRange(position, position + (all[line - 1] ?? '').length)
      reveal(line, true)
    },
    focus: () => area.current?.focus(),
  }))

  const handleChange = (event: ChangeEvent<HTMLTextAreaElement>) => {
    onChange(event.target.value)
    reveal(lineAt(event.target.selectionStart))
  }

  const handleKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.key === 'Tab' && !event.shiftKey && !event.ctrlKey && !event.altKey && !event.metaKey) {
      event.preventDefault()
      const element = event.currentTarget
      const start = element.selectionStart
      caret.current = start + 2
      onChange(value.slice(0, start) + '  ' + value.slice(element.selectionEnd))
    }
  }

  return (
    <div ref={box} className="ui-code" role="group" aria-label={label}>
      <div className="ui-code__gutter" aria-hidden="true">
        {lines.map((_, index) => (
          <span key={index} className={cn(failing.has(index + 1) && 'is-error')}>
            {index + 1}
          </span>
        ))}
      </div>
      <div className="ui-code__input">
        <pre className="ui-code__body" aria-hidden="true">
          {lines.map((line, index) => (
            <span
              key={index}
              className={cn('ui-code__line', failing.has(index + 1) && 'ui-code__line--error')}
            >
              {line.length === 0 ? '​' : line.map((token, position) => renderToken(token, position))}
            </span>
          ))}
        </pre>
        <textarea
          ref={area}
          id={id}
          className="ui-code__area"
          aria-label={label}
          value={value}
          readOnly={readOnly}
          spellCheck={false}
          autoCapitalize="off"
          autoCorrect="off"
          wrap="off"
          onChange={handleChange}
          onKeyDown={handleKeyDown}
        />
      </div>
    </div>
  )
})
