import { useState } from 'react'
import { FlaskConical } from 'lucide-react'
import { api, toApiError, type ApiError, type RoomStatus } from '../lib/api-client'
import { useApp } from '../lib/app-context'
import { ROOM_STATUS_META } from '../lib/labels'
import { needsMaintenanceResolved, SIMULATION_TRANSITIONS } from '../lib/simulation-transitions'
import { inputClass, labelClass } from '../lib/styles'
import { useResource } from '../lib/use-resource'
import { Button } from './Button'
import { InlineError } from './Feedback'
import { Badge } from './StatusBadge'

/**
 * Mô phỏng phản hồi trạng thái phòng; chỉ hiển thị ở chế độ chạy độc lập và luôn gắn nhãn SIMULATED.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-079
 */
export function SimulationPanel() {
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
    <section aria-labelledby="simulation-heading" className="border-t border-line pt-6">
      <div className="mb-3 flex flex-wrap items-center gap-2">
        <FlaskConical className="size-4 text-violet-700" aria-hidden />
        <h3 id="simulation-heading" className="text-base font-semibold">
          Mô phỏng phản hồi trạng thái phòng
        </h3>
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
