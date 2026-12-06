import { useState } from 'react'
import { ChevronRight, Download, FlaskConical, PlugZap, RefreshCw, RotateCw } from 'lucide-react'
import {
  api,
  DELIVERY_STATUSES,
  toApiError,
  type ApiError,
  type DeliveryStatus,
  type EventDirection,
  type FieldClass,
  type IntegrationEvent,
  type RoomStatus,
} from '../lib/api-client'
import { useApp } from '../lib/app-context'
import { DELIVERY_STATUS_META, EVENT_TYPE_LABEL, formatDateTime, ROOM_STATUS_META, type Tone } from '../lib/labels'
import { cardClass, controlBase, inputClass, labelClass } from '../lib/styles'
import { useResource } from '../lib/use-resource'
import { PageHeader } from '../components/AppLayout'
import { Button } from '../components/Button'
import { EmptyState, ErrorState, InlineError, LoadingState } from '../components/Feedback'
import { Modal } from '../components/Modal'
import { Badge, DeliveryStatusBadge, SourceBadge } from '../components/StatusBadge'

const DIRECTION_LABEL: Record<EventDirection, string> = { OUTBOUND: 'Gửi đi', INBOUND: 'Nhận về' }

const FIELD_CLASS_META: Record<FieldClass, { label: string; tone: Tone }> = {
  VERIFIED_FROM_REPORT: { label: 'Đã xác minh từ Report', tone: 'success' },
  SIMULATOR_PROPOSED: { label: 'Simulator đề xuất', tone: 'warn' },
  NEW_INTEGRATION_CONTRACT: { label: 'Contract tích hợp mới', tone: 'info' },
}

/**
 * Bảng chuyển trạng thái mô phỏng SPEC §5.5 (khớp backend); OCCUPIED và OUT_OF_SERVICE không mô phỏng được.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-108 #REQ-114 #REQ-115
 */
export const SIMULATION_TRANSITIONS: Partial<Record<RoomStatus, RoomStatus[]>> = {
  DIRTY: ['CLEANING', 'INSPECTION', 'READY', 'MAINTENANCE'],
  CLEANING: ['CLEANING', 'INSPECTION', 'READY', 'MAINTENANCE'],
  INSPECTION: ['CLEANING', 'INSPECTION', 'READY', 'DIRTY', 'MAINTENANCE'],
  MAINTENANCE: ['DIRTY', 'CLEANING', 'INSPECTION', 'READY', 'OUT_OF_SERVICE'],
  READY: ['MAINTENANCE'],
  RESERVED: ['MAINTENANCE'],
}

/** MAINTENANCE → READY cần xác nhận đã xử lý xong bảo trì. */
export const needsMaintenanceResolved = (from: RoomStatus | undefined, to: RoomStatus | '') =>
  from === 'MAINTENANCE' && to === 'READY'

function downloadJson(fileName: string, value: unknown) {
  const blob = new Blob([JSON.stringify(value, null, 2)], { type: 'application/json' })
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = fileName
  link.click()
  URL.revokeObjectURL(url)
}

/**
 * Bản ghi trao đổi dữ liệu hai chiều với HotelOps: danh sách, payload, xuất JSON, gửi lại bản ghi lỗi
 * và mô phỏng phản hồi trạng thái phòng khi chạy độc lập.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-065 #REQ-074 #REQ-075 #REQ-076 #REQ-077 #REQ-079
 */
export function IntegrationDataPage() {
  const { dataVersion, refreshAll, notify, setting } = useApp()
  const [direction, setDirection] = useState<EventDirection | ''>('')
  const [status, setStatus] = useState<DeliveryStatus | ''>('')
  const [opened, setOpened] = useState<IntegrationEvent | null>(null)
  const [retrying, setRetrying] = useState<string | null>(null)

  const list = useResource(
    () => api.events({ direction: direction || undefined, status: status || undefined }),
    [direction, status, dataVersion],
  )
  const items = list.data?.items ?? []

  const retry = async (event: IntegrationEvent) => {
    setRetrying(event.eventId)
    try {
      const result = await api.retryEvent(event.eventId)
      notify(
        result.status === 'ACKNOWLEDGED'
          ? { tone: 'success', title: 'Gửi lại thành công', detail: `${event.eventId} · HotelOps đã nhận.` }
          : {
              tone: 'error',
              title: `Gửi lại: ${DELIVERY_STATUS_META[result.status].label}`,
              detail: result.lastError ?? event.eventId,
            },
      )
      refreshAll()
    } catch (err) {
      const error = toApiError(err)
      notify({ tone: 'error', title: `Gửi lại: ${error.title}`, detail: error.message })
    } finally {
      setRetrying(null)
    }
  }

  return (
    <>
      <PageHeader
        title="Integration Data"
        description="Bản ghi gửi đi và nhận về giữa Simulator và HotelOps."
        actions={
          <>
            <Button icon={<RefreshCw className={`size-4 ${list.loading ? 'animate-spin' : ''}`} aria-hidden />} onClick={refreshAll}>
              Làm mới
            </Button>
            <Button
              icon={<Download className="size-4" aria-hidden />}
              disabled={items.length === 0}
              onClick={() => downloadJson(`integration-events-${new Date().toISOString().slice(0, 19).replace(/:/g, '')}.json`, items)}
            >
              Xuất JSON
            </Button>
          </>
        }
      />

      {setting?.mode === 'STANDALONE' ? (
        <SimulationPanel />
      ) : setting?.mode === 'INTEGRATED' ? (
        <div className={`${cardClass} mb-5 flex items-start gap-3 p-4 text-sm`}>
          <PlugZap className="mt-0.5 size-4 shrink-0 text-accent" aria-hidden />
          <p className="text-muted">
            Đang tích hợp HotelOps tại <span className="font-mono text-ink">{setting.hotelOpsBaseUrl}</span>. Trạng thái
            phòng chỉ cập nhật từ phản hồi thật của HotelOps; mô phỏng chỉ khả dụng ở chế độ chạy độc lập.
          </p>
        </div>
      ) : null}

      <section aria-label="Bộ lọc bản ghi" className="mb-4 grid gap-3 sm:grid-cols-2 lg:max-w-xl">
        <div>
          <label className={labelClass} htmlFor="event-direction">Hướng</label>
          <select id="event-direction" className={`${controlBase} w-full`} value={direction}
            onChange={(e) => setDirection(e.target.value as EventDirection | '')}>
            <option value="">Tất cả</option>
            <option value="OUTBOUND">Gửi đi</option>
            <option value="INBOUND">Nhận về</option>
          </select>
        </div>
        <div>
          <label className={labelClass} htmlFor="event-status">Trạng thái xử lý</label>
          <select id="event-status" className={`${controlBase} w-full`} value={status}
            onChange={(e) => setStatus(e.target.value as DeliveryStatus | '')}>
            <option value="">Tất cả</option>
            {DELIVERY_STATUSES.map((s) => (
              <option key={s} value={s}>{DELIVERY_STATUS_META[s].label}</option>
            ))}
          </select>
        </div>
      </section>

      <p className="num mb-3 text-sm text-muted">{list.data ? `${list.data.total} bản ghi` : ' '}</p>

      <div className="overflow-hidden rounded-lg border border-line bg-surface">
        {list.error && !list.data ? (
          <ErrorState error={list.error} onRetry={list.reload} />
        ) : !list.data ? (
          <LoadingState label="Đang tải bản ghi trao đổi…" />
        ) : items.length === 0 ? (
          <EmptyState
            title={direction || status ? 'Không có bản ghi khớp bộ lọc' : 'Chưa có bản ghi trao đổi'}
            description={
              direction || status
                ? `Đang lọc: ${[direction && DIRECTION_LABEL[direction], status && DELIVERY_STATUS_META[status].label].filter(Boolean).join(', ')}.`
                : 'Bản ghi xuất hiện khi đặt phòng, nhận/trả phòng, chuyển phòng, hủy hoặc nhận trạng thái phòng.'
            }
          />
        ) : (
          <div className="relative overflow-x-auto">
            <table className="w-full min-w-[880px] text-sm" aria-busy={list.loading}>
              <thead className="bg-canvas text-left text-xs text-muted">
                <tr>
                  <th scope="col" className="px-4 py-2.5 font-medium">Thời điểm</th>
                  <th scope="col" className="px-4 py-2.5 font-medium">Hướng</th>
                  <th scope="col" className="px-4 py-2.5 font-medium">Sự kiện</th>
                  <th scope="col" className="px-4 py-2.5 font-medium">Phòng</th>
                  <th scope="col" className="px-4 py-2.5 font-medium">Turnover</th>
                  <th scope="col" className="px-4 py-2.5 font-medium">Trạng thái</th>
                  <th scope="col" className="px-4 py-2.5 font-medium">Lỗi</th>
                  <th scope="col" className="px-4 py-2.5"><span className="sr-only">Thao tác</span></th>
                </tr>
              </thead>
              <tbody className="divide-y divide-line">
                {items.map((e) => (
                  <tr key={`${e.direction}:${e.eventId}`} className="align-top hover:bg-canvas">
                    <td className="num px-4 py-3 text-xs whitespace-nowrap">{formatDateTime(e.occurredAt)}</td>
                    <td className="px-4 py-3 whitespace-nowrap">{DIRECTION_LABEL[e.direction]}</td>
                    <td className="px-4 py-3">
                      <p className="font-medium">{EVENT_TYPE_LABEL[e.eventType]}</p>
                      <div className="mt-1"><SourceBadge source={e.source} /></div>
                    </td>
                    <td className="num px-4 py-3 font-medium">{e.roomCode ?? '—'}</td>
                    <td className="num px-4 py-3">{e.turnoverNo ?? '—'}</td>
                    <td className="px-4 py-3">
                      <DeliveryStatusBadge status={e.status} />
                      <p className="num mt-1 text-xs text-subtle">{e.attempts} lần gửi</p>
                    </td>
                    <td className="max-w-[240px] px-4 py-3 text-xs break-words text-danger">{e.lastError ?? ''}</td>
                    <td className="px-4 py-3">
                      <div className="flex justify-end gap-1.5">
                        {e.canRetry && (
                          <Button size="sm" icon={<RotateCw className="size-3.5" aria-hidden />}
                            loading={retrying === e.eventId} disabled={retrying !== null} onClick={() => void retry(e)}>
                            Gửi lại
                          </Button>
                        )}
                        <Button size="sm" variant="ghost" aria-label={`Xem payload ${e.eventId}`}
                          icon={<ChevronRight className="size-3.5" aria-hidden />} onClick={() => setOpened(e)}>
                          Payload
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <Modal open={opened !== null} onClose={() => setOpened(null)} variant="drawer" size="lg"
        title={opened ? `${EVENT_TYPE_LABEL[opened.eventType]} · ${DIRECTION_LABEL[opened.direction]}` : 'Payload'}
        description={opened?.eventId}>
        {opened && <EventPayload key={`${opened.direction}:${opened.eventId}`} event={opened} />}
      </Modal>
    </>
  )
}

function EventPayload({ event }: { event: IntegrationEvent }) {
  const detail = useResource(() => api.event(event.eventId, event.direction), [event.eventId, event.direction])
  if (!detail.data) {
    return detail.error ? <ErrorState error={detail.error} onRetry={detail.reload} /> : <LoadingState />
  }
  const fields = Object.entries(detail.data.fieldClassification)
  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center gap-2">
        <DeliveryStatusBadge status={detail.data.event.status} />
        <SourceBadge source={detail.data.event.source} always />
        <span className="num text-xs text-muted">{detail.data.event.attempts} lần gửi</span>
      </div>
      {detail.data.event.lastError && (
        <p className="rounded-md bg-danger-soft px-3 py-2 text-sm text-danger">{detail.data.event.lastError}</p>
      )}
      {fields.length > 0 && (
        <section aria-labelledby="field-class-heading">
          <h3 id="field-class-heading" className="mb-2 text-sm font-semibold">Nguồn gốc trường dữ liệu</h3>
          <ul className="divide-y divide-line rounded-lg border border-line">
            {fields.map(([field, cls]) => (
              <li key={field} className="flex items-center justify-between gap-3 px-3 py-2 text-sm">
                <span className="font-mono text-xs">{field}</span>
                <Badge tone={FIELD_CLASS_META[cls]?.tone ?? 'neutral'}>{FIELD_CLASS_META[cls]?.label ?? cls}</Badge>
              </li>
            ))}
          </ul>
        </section>
      )}
      <section aria-labelledby="payload-heading">
        <div className="mb-2 flex items-center justify-between">
          <h3 id="payload-heading" className="text-sm font-semibold">Payload JSON</h3>
          <Button size="sm" icon={<Download className="size-3.5" aria-hidden />}
            onClick={() => downloadJson(`${event.eventId}.json`, detail.data)}>
            Tải JSON
          </Button>
        </div>
        <pre className="max-h-[50vh] overflow-auto rounded-lg bg-ink p-4 font-mono text-xs leading-relaxed text-white">
          {JSON.stringify(detail.data.payload, null, 2)}
        </pre>
      </section>
    </div>
  )
}

/** Mô phỏng phản hồi trạng thái phòng; chỉ hiển thị ở chế độ chạy độc lập và luôn gắn nhãn SIMULATED. */
function SimulationPanel() {
  const { dataVersion, notify, refreshAll } = useApp()
  const rooms = useResource(() => api.rooms(), [dataVersion])
  const [roomCode, setRoomCode] = useState('')
  const [target, setTarget] = useState<RoomStatus | ''>('')
  const [maintenanceResolved, setMaintenanceResolved] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const candidates = (rooms.data?.items ?? []).filter((r) => SIMULATION_TRANSITIONS[r.status] !== undefined)
  const room = candidates.find((r) => r.roomCode === roomCode)
  const targets = room ? (SIMULATION_TRANSITIONS[room.status] ?? []) : []
  const needsResolved = needsMaintenanceResolved(room?.status, target)

  const submit = async () => {
    setBusy(true)
    setError(null)
    try {
      if (!target) return
      const result = await api.simulateRoomStatus(roomCode, target, needsResolved && maintenanceResolved)
      notify({
        tone: 'success',
        title: 'Đã mô phỏng trạng thái phòng',
        detail: `Phòng ${result.roomCode} → ${ROOM_STATUS_META[result.roomStatus].label} (SIMULATED, turnover ${result.turnoverNo}).`,
      })
      setRoomCode('')
      setTarget('')
      setMaintenanceResolved(false)
      refreshAll()
    } catch (err) {
      setError(toApiError(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section aria-labelledby="simulation-heading" className={`${cardClass} mb-5 p-4`}>
      <div className="mb-3 flex flex-wrap items-center gap-2">
        <FlaskConical className="size-4 text-violet-700" aria-hidden />
        <h2 id="simulation-heading" className="text-sm font-semibold">Mô phỏng phản hồi trạng thái phòng</h2>
        <Badge tone="violet">SIMULATED</Badge>
      </div>
      <p className="mb-3 text-sm text-muted">
        Chạy độc lập: giả lập HotelOps báo trạng thái phòng theo bảng chuyển cho phép (gồm bảo trì). Phòng có khách
        không mô phỏng được. Kết quả không phải bằng chứng tích hợp thật.
      </p>
      {rooms.error ? (
        <InlineError error={rooms.error} />
      ) : (
        <div className="grid gap-3 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)_auto] sm:items-end">
          <div>
            <label className={labelClass} htmlFor="sim-room">Phòng</label>
            <select id="sim-room" className={inputClass} value={roomCode} disabled={!rooms.data}
              onChange={(e) => {
                setRoomCode(e.target.value)
                setTarget('')
                setMaintenanceResolved(false)
              }}>
              <option value="">{rooms.data ? (candidates.length ? '— Chọn phòng —' : 'Không có phòng phù hợp') : 'Đang tải…'}</option>
              {candidates.map((r) => (
                <option key={r.roomId} value={r.roomCode}>
                  {r.roomCode} · {ROOM_STATUS_META[r.status].label} · turnover {r.turnoverNo}
                </option>
              ))}
            </select>
          </div>
          <div>
            <label className={labelClass} htmlFor="sim-status">Trạng thái mô phỏng</label>
            <select id="sim-status" className={inputClass} value={target} disabled={!room}
              onChange={(e) => setTarget(e.target.value as RoomStatus | '')}>
              <option value="">— Chọn trạng thái —</option>
              {targets.map((s) => (
                <option key={s} value={s}>{ROOM_STATUS_META[s].label}</option>
              ))}
            </select>
          </div>
          <Button variant="primary" loading={busy} disabled={!room || !target || (needsResolved && !maintenanceResolved)}
            icon={<FlaskConical className="size-4" aria-hidden />} onClick={() => void submit()}>
            Mô phỏng
          </Button>
        </div>
      )}
      {needsResolved && (
        <label className="mt-3 flex items-start gap-2 text-sm">
          <input
            type="checkbox"
            className="mt-0.5"
            checked={maintenanceResolved}
            onChange={(e) => setMaintenanceResolved(e.target.checked)}
          />
          Xác nhận sự cố bảo trì của phòng {room?.roomCode} đã được xử lý xong (maintenanceResolved).
        </label>
      )}
      <div className="mt-3"><InlineError error={error} /></div>
    </section>
  )
}
