import { useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Button, Checkbox, ConfirmDialog, OtpInput, Pager } from '@/shared/ui'

function OtpHarness({ onComplete }: { onComplete: (v: string) => void }) {
  const [v, setV] = useState('')
  return <OtpInput label="Mã" value={v} onChange={setV} onComplete={onComplete} />
}

describe('UI Kit components', () => {
  it('Checkbox mixed đặt aria-checked=mixed và indeterminate', () => {
    render(<Checkbox mixed aria-label="all" />)
    const box = screen.getByLabelText('all') as HTMLInputElement
    expect(box.indeterminate).toBe(true)
    expect(box).toHaveAttribute('aria-checked', 'mixed')
    expect(box).toHaveClass('ui-check', 'is-mixed')
  })

  it('OtpInput: dán 6 số điền đủ ô và gọi onComplete', async () => {
    const done = vi.fn()
    render(<OtpHarness onComplete={done} />)
    const first = screen.getByLabelText('Mã 1')
    first.focus()
    await userEvent.paste('123456')
    expect(done).toHaveBeenCalledWith('123456')
    expect((screen.getByLabelText('Mã 6') as HTMLInputElement).value).toBe('6')
  })

  it('OtpInput: gõ từng số tự chuyển ô', async () => {
    const done = vi.fn()
    render(<OtpHarness onComplete={done} />)
    await userEvent.click(screen.getByLabelText('Mã 1'))
    await userEvent.keyboard('123456')
    expect(done).toHaveBeenCalledWith('123456')
  })

  it('ConfirmDialog: Esc đóng và nút xác nhận gọi onConfirm', async () => {
    const onOpenChange = vi.fn()
    const onConfirm = vi.fn()
    render(
      <ConfirmDialog
        open
        onOpenChange={onOpenChange}
        title="Khoá?"
        confirmLabel="Khoá"
        cancelLabel="Huỷ"
        onConfirm={onConfirm}
      />,
    )
    expect(screen.getByRole('dialog')).toHaveClass('ui-dialog')
    await userEvent.click(screen.getByRole('button', { name: 'Khoá' }))
    expect(onConfirm).toHaveBeenCalled()
    await userEvent.keyboard('{Escape}')
    expect(onOpenChange).toHaveBeenCalledWith(false)
  })

  it('Pager: đánh dấu trang hiện tại và chặn nút trước ở trang 1', async () => {
    const onPage = vi.fn()
    render(
      <Pager page={1} totalPages={5} onPage={onPage} labels={{ nav: 'nav', prev: 'prev', next: 'next' }} />,
    )
    expect(screen.getByRole('button', { name: 'prev' })).toBeDisabled()
    expect(screen.getByRole('button', { name: '1' })).toHaveAttribute('aria-current', 'page')
    await userEvent.click(screen.getByRole('button', { name: 'next' }))
    expect(onPage).toHaveBeenCalledWith(2)
  })

  it('Button loading vô hiệu hoá và hiện spinner', () => {
    render(<Button loading>Lưu</Button>)
    expect(screen.getByRole('button')).toBeDisabled()
    expect(document.querySelector('.ui-spinner')).not.toBeNull()
  })
})
