import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { watchScrollAreas } from './scrollAreas'

describe('watchScrollAreas', () => {
  let stop: () => void

  beforeEach(() => {
    vi.useFakeTimers()
    stop = watchScrollAreas()
  })

  afterEach(() => {
    stop()
    vi.useRealTimers()
    document.body.replaceChildren()
  })

  function add(className: string) {
    const element = document.createElement('div')
    element.className = className
    document.body.append(element)
    return element
  }

  it('marks an area until 800ms after the last scroll', () => {
    const list = add('ui-pick')

    list.dispatchEvent(new Event('scroll'))
    vi.advanceTimersByTime(500)
    list.dispatchEvent(new Event('scroll'))
    vi.advanceTimersByTime(799)
    expect(list.classList.contains('is-scrolling')).toBe(true)

    vi.advanceTimersByTime(1)
    expect(list.classList.contains('is-scrolling')).toBe(false)
  })

  it('leaves other scrolling elements alone', () => {
    const column = add('ui-tpl__main')

    column.dispatchEvent(new Event('scroll'))

    expect(column.classList.contains('is-scrolling')).toBe(false)
  })
})
