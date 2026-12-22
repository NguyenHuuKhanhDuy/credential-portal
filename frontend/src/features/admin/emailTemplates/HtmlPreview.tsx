import { useEffect, useRef } from 'react'
import { cn } from '@/shared/lib/cn'

const DESKTOP_MIN = 640
const PHONE = 375

/**
 * The template as a reader would see it, in a sandboxed frame: no scripts, no outside requests (the document carries its
 * own policy). The frame keeps the width the email was written for and is scaled down, never cut or scrolled, when the
 * space is narrower. Its height follows the content.
 */
export function HtmlPreview({
  document: source,
  title,
  mobile,
}: {
  document: string
  title: string
  mobile: boolean
}) {
  const stage = useRef<HTMLDivElement>(null)
  const frame = useRef<HTMLIFrameElement>(null)

  useEffect(() => {
    const host = stage.current
    const element = frame.current
    if (!host || !element) {
      return undefined
    }
    const layout = () => {
      const available = host.parentElement?.clientWidth ?? host.clientWidth
      const natural = mobile ? PHONE : DESKTOP_MIN
      const width = Math.max(natural, mobile ? natural : available)
      const scale = Math.min(1, available / width)
      host.style.width = mobile ? `${Math.min(PHONE, available)}px` : '100%'
      element.style.width = `${mobile ? PHONE : Math.max(DESKTOP_MIN, available)}px`
      element.style.transform = scale < 1 ? `scale(${scale})` : ''
      const content = element.contentDocument?.documentElement.scrollHeight ?? 0
      if (content > 0) {
        element.style.height = `${content}px`
        host.style.height = `${Math.ceil(content * scale)}px`
      }
    }
    layout()
    const observer = new ResizeObserver(layout)
    if (host.parentElement) {
      observer.observe(host.parentElement)
    }
    element.addEventListener('load', layout)
    return () => {
      observer.disconnect()
      element.removeEventListener('load', layout)
    }
  }, [source, mobile])

  return (
    <div ref={stage} className={cn('ui-preview-frame__stage', mobile && 'ui-preview-frame__stage--mobile')}>
      <iframe ref={frame} title={title} sandbox="allow-same-origin" srcDoc={source} />
    </div>
  )
}
