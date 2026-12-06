import type { ReactNode } from 'react'
import { CircleAlert, Inbox, LoaderCircle, RotateCw } from 'lucide-react'
import type { ApiError } from '../lib/api-client'
import { Button } from './Button'

export function LoadingState({ label = 'Đang tải dữ liệu…' }: { label?: string }) {
  return (
    <div role="status" className="flex items-center justify-center gap-2 py-16 text-sm text-muted">
      <LoaderCircle className="size-4 animate-spin" aria-hidden />
      {label}
    </div>
  )
}

export function ErrorState({ error, onRetry }: { error: ApiError; onRetry?: () => void }) {
  return (
    <div role="alert" className="flex flex-col items-center gap-3 px-4 py-14 text-center">
      <span className="grid size-10 place-items-center rounded-full bg-danger-soft text-danger">
        <CircleAlert className="size-5" aria-hidden />
      </span>
      <div>
        <p className="font-semibold text-ink">{error.title}</p>
        <p className="mt-1 max-w-md text-sm text-muted">{error.message}</p>
        {error.requestId && (
          <p className="mt-1 font-mono text-xs text-subtle">request_id: {error.requestId}</p>
        )}
      </div>
      {onRetry && (
        <Button size="sm" icon={<RotateCw className="size-3.5" aria-hidden />} onClick={onRetry}>
          Thử lại
        </Button>
      )}
    </div>
  )
}

export function EmptyState({
  title,
  description,
  action,
}: {
  title: string
  description?: string
  action?: ReactNode
}) {
  return (
    <div className="flex flex-col items-center gap-3 px-4 py-14 text-center">
      <span className="grid size-10 place-items-center rounded-full bg-sunken text-subtle">
        <Inbox className="size-5" aria-hidden />
      </span>
      <div>
        <p className="font-semibold text-ink">{title}</p>
        {description && <p className="mt-1 max-w-md text-sm text-muted">{description}</p>}
      </div>
      {action}
    </div>
  )
}

/** Lỗi inline trong form/modal, hiển thị theo error_code. */
export function InlineError({ error }: { error: ApiError | null }) {
  if (!error) return null
  return (
    <div role="alert" className="flex gap-2 rounded-md bg-danger-soft px-3 py-2 text-sm text-danger">
      <CircleAlert className="mt-0.5 size-4 shrink-0" aria-hidden />
      <div>
        <p className="font-medium">{error.title}</p>
        {error.message && <p className="text-danger/90">{error.message}</p>}
      </div>
    </div>
  )
}
