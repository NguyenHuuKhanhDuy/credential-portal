export type JsonProblem = {
  line: number
  column: number
  reason: 'comma' | 'colon' | 'key' | 'value' | 'string' | 'bracket' | 'extra'
}

class Stop {
  readonly reason: JsonProblem['reason']

  constructor(reason: JsonProblem['reason']) {
    this.reason = reason
  }
}

const SCALAR = /^(-?(0|[1-9]\d*)(\.\d+)?([eE][+-]?\d+)?|true|false|null)/
const ESCAPE = /^\\(["\\/bfnrt]|u[0-9a-fA-F]{4})/

/**
 * Where a JSON text first goes wrong. Browsers word their parse errors differently and not all of them give a
 * position, so the text is walked here.
 */
export function findJsonProblem(text: string): JsonProblem | null {
  try {
    JSON.parse(text)
    return null
  } catch {
    // Not valid; find the place.
  }

  let at = 0
  const stop = (reason: JsonProblem['reason']): never => {
    throw new Stop(reason)
  }
  const space = () => {
    while (' \t\r\n'.includes(text[at] ?? 'x')) {
      at++
    }
  }
  const string = () => {
    at++
    while (at < text.length) {
      const char = text[at]!
      if (char === '"') {
        at++
        return
      }
      if (char === '\\') {
        const escape = ESCAPE.exec(text.slice(at, at + 6)) ?? stop('string')
        at += escape[0].length
      } else if (char < ' ') {
        stop('string')
      } else {
        at++
      }
    }
    stop('string')
  }
  const list = (close: '}' | ']', item: () => void) => {
    at++
    space()
    if (text[at] === close) {
      at++
      return
    }
    for (;;) {
      item()
      space()
      if (text[at] === ',') {
        at++
      } else if (text[at] === close) {
        at++
        return
      } else {
        stop(at >= text.length ? 'bracket' : 'comma')
      }
    }
  }
  const value = () => {
    space()
    if (text[at] === '{') {
      list('}', () => {
        space()
        if (text[at] !== '"') {
          stop('key')
        }
        string()
        space()
        if (text[at] !== ':') {
          stop('colon')
        }
        at++
        value()
      })
    } else if (text[at] === '[') {
      list(']', value)
    } else if (text[at] === '"') {
      string()
    } else {
      const scalar = SCALAR.exec(text.slice(at)) ?? stop('value')
      at += scalar[0].length
    }
  }

  let reason: JsonProblem['reason']
  try {
    value()
    space()
    reason = 'extra'
  } catch (error) {
    reason = error instanceof Stop ? error.reason : 'value'
  }
  const before = text.slice(0, at).split('\n')
  return { line: before.length, column: before[before.length - 1]!.length + 1, reason }
}
