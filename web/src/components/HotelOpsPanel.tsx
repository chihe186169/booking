import { useState } from 'react'
import { PlugZap, RefreshCw } from 'lucide-react'
import { api, toApiError, type ApiError, type HotelOpsOperation } from '../lib/api-client'
import { useApp } from '../lib/app-context'
import { connectionMeta, isUnresolved, OPERATION_KIND_LABEL, OPERATION_STATUS_META } from '../lib/hotelops'
import { formatDateTime } from '../lib/labels'
import { cardClass } from '../lib/styles'
import { useResource } from '../lib/use-resource'
import { Button } from './Button'
import { ConfirmDialog } from './ConfirmDialog'
import { InlineError } from './Feedback'
import { Badge } from './StatusBadge'

/**
 * Kết nối HotelOps trong hộp cài đặt: đồng bộ, chi nhánh, cảnh báo và lệnh chưa rõ kết quả.
 * Lịch sử đầy đủ vẫn lưu ở backend.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-190 #REQ-193
 */
export function HotelOpsPanel() {
  const { hotelOps, hotelOpsError, dataVersion, refreshAll, notify } = useApp()
  const operations = useResource(() => api.hotelOpsOperations(), [dataVersion, hotelOps?.lastAttemptAt])
  const [syncing, setSyncing] = useState(false)
  const [syncError, setSyncError] = useState<ApiError | null>(null)
  const [resuming, setResuming] = useState<string | null>(null)
  const [abandoning, setAbandoning] = useState<HotelOpsOperation | null>(null)
  const [abandonBusy, setAbandonBusy] = useState(false)
  const [abandonError, setAbandonError] = useState<ApiError | null>(null)
  const connection = connectionMeta(hotelOps, hotelOpsError)

  const sync = async () => {
    setSyncing(true)
    setSyncError(null)
    try {
      const result = await api.hotelOpsSync()
      notify(
        result.lastError
          ? { tone: 'error', title: 'Đồng bộ HotelOps lỗi', detail: result.lastError }
          : { tone: 'success', title: 'Đã đồng bộ HotelOps', detail: `${result.branches.length} chi nhánh.` },
      )
      refreshAll()
    } catch (err) {
      setSyncError(toApiError(err))
    } finally {
      setSyncing(false)
    }
  }

  const resume = async (operation: HotelOpsOperation) => {
    setResuming(operation.operationId)
    try {
      await api.resumeOperation(operation.operationId)
      notify({ tone: 'success', title: 'Đã kiểm tra xong thao tác', detail: describeTarget(operation) })
    } catch (err) {
      const error = toApiError(err)
      notify({ tone: 'error', title: error.title, detail: error.message })
    } finally {
      setResuming(null)
      refreshAll()
    }
  }

  const abandon = async () => {
    if (!abandoning) return
    setAbandonBusy(true)
    setAbandonError(null)
    try {
      await api.abandonOperation(abandoning.operationId)
      setAbandoning(null)
      refreshAll()
    } catch (err) {
      setAbandonError(toApiError(err))
    } finally {
      setAbandonBusy(false)
    }
  }

  const unresolved = (operations.data ?? []).filter(isUnresolved)

  return (
    <section aria-labelledby="hotelops-heading" className={`${cardClass} p-4 text-sm`}>
      <div className="flex flex-wrap items-center gap-2">
        <PlugZap className="size-4 text-accent" aria-hidden />
        <h3 id="hotelops-heading" className="text-base font-semibold">Kết nối HotelOps</h3>
        <Badge tone={connection.tone}>{connection.label}</Badge>
        <span className="font-mono text-xs text-muted">{hotelOps?.hotelOpsBaseUrl}</span>
        <div className="ml-auto">
          <Button size="sm" loading={syncing} icon={<RefreshCw className="size-3.5" aria-hidden />} onClick={() => void sync()}>
            Đồng bộ ngay
          </Button>
        </div>
      </div>

      <p className="num mt-2 text-xs text-muted">
        Đồng bộ thành công gần nhất: {formatDateTime(hotelOps?.lastSuccessAt)} · Lần thử gần nhất:{' '}
        {formatDateTime(hotelOps?.lastAttemptAt)}
      </p>
      {hotelOps && !hotelOps.hasApiKey && (
        <p className="mt-2 rounded-md bg-warn-soft px-3 py-2 text-warn">
          Chưa có API Key tích hợp. Chạy scripts/set-hotelops-integration.ps1 một lần rồi khởi động lại API của cả hai hệ
          thống.
        </p>
      )}
      {hotelOps?.lastError && <p className="mt-2 rounded-md bg-danger-soft px-3 py-2 text-danger">{hotelOps.lastError}</p>}
      <div className="mt-2">
        <InlineError error={syncError ?? hotelOpsError} />
      </div>

      {hotelOps && hotelOps.branches.length > 0 && (
        <ul className="mt-2 flex flex-wrap gap-2" aria-label="Chi nhánh trên HotelOps">
          {hotelOps.branches.map((branch) => (
            <li key={branch.branchId} className="flex items-center gap-2 rounded-md border border-line px-2.5 py-1.5">
              <span className="font-medium">{branch.name}</span>
              <Badge tone={hotelOps.lastError ? 'neutral' : 'success'}>
                {hotelOps.lastError ? 'Mất đồng bộ: chỉ xem' : 'Được thao tác'}
              </Badge>
            </li>
          ))}
        </ul>
      )}

      {hotelOps && hotelOps.warnings.length > 0 && (
        <ul className="mt-3 list-disc space-y-1 pl-5 text-warn">
          {hotelOps.warnings.map((warning) => (
            <li key={warning}>{warning}</li>
          ))}
        </ul>
      )}

      <div className="mt-2">
        <InlineError error={operations.error} />
      </div>
      {unresolved.length > 0 && (
        <>
          <h4 className="mt-2 mb-2 font-semibold">Thao tác chưa rõ kết quả, cần xử lý</h4>
          <ul className="divide-y divide-line rounded-lg border border-line">
            {unresolved.map((operation) => (
              <li key={operation.operationId} className="px-3 py-2.5">
                <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
                  <span className="num text-xs text-muted">{formatDateTime(operation.createdAt)}</span>
                  <span className="font-medium">{OPERATION_KIND_LABEL[operation.kind]}</span>
                  <span className="num">{describeTarget(operation)}</span>
                  <Badge tone={OPERATION_STATUS_META[operation.status].tone}>
                    {OPERATION_STATUS_META[operation.status].label}
                  </Badge>
                  <span className="ml-auto flex gap-1.5">
                    <Button size="sm" variant="primary" loading={resuming === operation.operationId}
                      disabled={resuming !== null} onClick={() => void resume(operation)}>
                      Kiểm tra và hoàn tất
                    </Button>
                    <Button size="sm" disabled={resuming !== null} onClick={() => {
                      setAbandonError(null)
                      setAbandoning(operation)
                    }}>
                      Bỏ theo dõi
                    </Button>
                  </span>
                </div>
                {operation.lastError && <p className="mt-1 text-xs text-danger">{operation.lastError}</p>}
              </li>
            ))}
          </ul>
        </>
      )}

      <ConfirmDialog
        open={abandoning !== null}
        title="Bỏ theo dõi thao tác"
        confirmLabel="Bỏ theo dõi"
        tone="danger"
        busy={abandonBusy}
        error={abandonError}
        onConfirm={() => void abandon()}
        onClose={() => setAbandoning(null)}
      >
        Chỉ bỏ theo dõi sau khi bạn đã tự đối chiếu trạng thái phòng trên HotelOps. Booking Simulator không gửi lại lệnh
        và không tự sửa booking.
      </ConfirmDialog>
    </section>
  )
}

const describeTarget = (operation: HotelOpsOperation) =>
  [
    operation.bookingCode,
    `${operation.branchCode} · ${operation.roomCode}${operation.targetRoomCode ? ` → ${operation.targetRoomCode}` : ''}`,
  ]
    .filter(Boolean)
    .join(' · ')
