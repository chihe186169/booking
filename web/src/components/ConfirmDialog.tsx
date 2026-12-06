import { useState, type ReactNode } from 'react'
import type { ApiError } from '../lib/api-client'
import { inputClass, labelClass } from '../lib/styles'
import { Button } from './Button'
import { InlineError } from './Feedback'
import { Modal } from './Modal'

interface ConfirmDialogProps {
  open: boolean
  title: string
  children?: ReactNode
  confirmLabel: string
  tone?: 'primary' | 'danger'
  /** Bắt nhập đúng chuỗi này trước khi cho xác nhận (dùng cho thao tác phá hủy). */
  requireText?: string
  busy?: boolean
  error?: ApiError | null
  onConfirm: () => void
  onClose: () => void
}

export function ConfirmDialog(props: ConfirmDialogProps) {
  // Tách phần thân để ô nhập xác nhận tự reset mỗi lần mở.
  return (
    <Modal open={props.open} title={props.title} onClose={props.onClose} size="sm">
      {props.open && <ConfirmBody {...props} />}
    </Modal>
  )
}

function ConfirmBody({
  children,
  confirmLabel,
  tone = 'primary',
  requireText,
  busy = false,
  error = null,
  onConfirm,
  onClose,
}: ConfirmDialogProps) {
  const [typed, setTyped] = useState('')
  const blocked = requireText !== undefined && typed.trim() !== requireText

  return (
    <form
      className="space-y-4"
      onSubmit={(e) => {
        e.preventDefault()
        if (!blocked) onConfirm()
      }}
    >
      {children && <div className="text-sm text-muted">{children}</div>}
      {requireText && (
        <div>
          <label className={labelClass} htmlFor="confirm-text">
            Nhập <span className="font-mono font-semibold text-ink">{requireText}</span> để xác nhận
          </label>
          <input
            id="confirm-text"
            className={inputClass}
            autoComplete="off"
            value={typed}
            onChange={(e) => setTyped(e.target.value)}
          />
        </div>
      )}
      <InlineError error={error} />
      <div className="flex justify-end gap-2 pt-1">
        <Button onClick={onClose} disabled={busy}>
          Hủy bỏ
        </Button>
        <Button type="submit" variant={tone} loading={busy} disabled={blocked}>
          {confirmLabel}
        </Button>
      </div>
    </form>
  )
}
