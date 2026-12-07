import { useState, type ReactNode } from 'react'
import { ArrowRightLeft, ClipboardCheck, LogIn, LogOut, XCircle } from 'lucide-react'
import {
  api,
  toApiError,
  type ApiError,
  type BookingCommandResult,
  type BookingDetail,
  type BookingListItem,
  type IntegrationMode,
  type Room,
  type RoomStatus,
  type SourceRoomCondition,
} from '../lib/api-client'
import { useApp } from '../lib/app-context'
import { describeCommandResult } from '../lib/command-result'
import {
  BOOKING_CHANNEL_LABEL,
  BOOKING_SOURCE_LABEL,
  EVENT_TYPE_LABEL,
  formatDate,
  formatDateTime,
  formatVnd,
  NO_INFORMATION,
  SIMULATED_LABEL,
  SOURCE_ROOM_CONDITION_LABEL,
  todayIso,
} from '../lib/labels'
import { inputClass, labelClass } from '../lib/styles'
import { useResource } from '../lib/use-resource'
import { Button } from './Button'
import { ConfirmDialog } from './ConfirmDialog'
import { ErrorState, InlineError, LoadingState } from './Feedback'
import { useCheckIn } from './use-check-in'
import { BookingStatusBadge, DeliveryStatusBadge, RoomStatusBadge } from './StatusBadge'

type Command = 'CHECK_OUT' | 'CANCEL' | 'CLOSE_DEPARTED'

const COMMANDS: Record<Command, { label: string; run: (code: string) => Promise<BookingCommandResult> }> = {
  CHECK_OUT: { label: 'Trả phòng', run: api.checkOut },
  CANCEL: { label: 'Hủy booking', run: api.cancel },
  CLOSE_DEPARTED: { label: 'Đóng booking', run: api.closeDeparted },
}

const CONFIRM_TITLE: Record<Command, string> = {
  CHECK_OUT: 'Xác nhận trả phòng',
  CANCEL: 'Xác nhận hủy booking',
  CLOSE_DEPARTED: 'Xác nhận đóng booking',
}

/**
 * Chi tiết booking (trang riêng): thông tin, lịch sử theo thời gian và chỉ các thao tác hợp lệ với trạng thái hiện tại.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-045 #REQ-046 #REQ-031 #REQ-040
 */
export function BookingDetailBody({ bookingCode, startMove }: { bookingCode: string; startMove: boolean }) {
  const { dataVersion, notify, refreshAll, setting } = useApp()
  const detail = useResource(() => api.booking(bookingCode), [bookingCode, dataVersion])
  const [confirm, setConfirm] = useState<Command | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const [moving, setMoving] = useState(startMove)
  const checkIn = useCheckIn()

  if (!detail.data) {
    return detail.error ? <ErrorState error={detail.error} onRetry={detail.reload} /> : <LoadingState />
  }
  const { booking, information } = detail.data

  const run = async (command: Command) => {
    setBusy(true)
    setError(null)
    try {
      const result = await COMMANDS[command].run(booking.bookingCode)
      notify(describeCommandResult(COMMANDS[command].label, result, setting?.mode))
      setConfirm(null)
      refreshAll()
    } catch (err) {
      setError(toApiError(err))
    } finally {
      setBusy(false)
    }
  }

  const reserved = booking.status === 'RESERVED'
  const inHouse = booking.status === 'IN_HOUSE'
  // REQ-090: chỉ hiện Nhận phòng khi checkInDate ≤ hôm nay < checkOutDate; backend vẫn kiểm tra lại.
  const today = todayIso()
  const checkInDue = reserved && booking.checkInDate <= today && today < booking.checkOutDate

  return (
    <div className="grid items-start gap-5 lg:grid-cols-[minmax(0,3fr)_minmax(0,2fr)]">
      <section aria-label="Thông tin booking" className="min-w-0 rounded-lg border border-line bg-surface p-5">
        <div className="mb-3 flex flex-wrap items-center gap-2">
          <BookingStatusBadge status={booking.status} />
          <span className="text-xs text-muted">{BOOKING_SOURCE_LABEL[booking.source]}</span>
        </div>
        <InformationGroups detail={detail.data} />
      </section>

      <div className="min-w-0 space-y-5 lg:sticky lg:top-4">
      <section aria-label="Thao tác" className="rounded-lg border border-line bg-surface p-5">
        {reserved || inHouse ? (
          <div className="flex flex-wrap gap-2">
            {checkInDue && (
              <Button variant="primary" icon={<LogIn className="size-4" aria-hidden />} loading={checkIn.busy}
                disabled={busy || checkIn.busy}
                onClick={() => void checkIn.start(booking.bookingCode, information)}>
                Nhận phòng
              </Button>
            )}
            {inHouse && (
              <Button variant="primary" icon={<LogOut className="size-4" aria-hidden />} disabled={busy}
                onClick={() => { setError(null); setConfirm('CHECK_OUT') }}>
                Trả phòng
              </Button>
            )}
            {inHouse && setting?.mode === 'INTEGRATED' && (
              // REQ-199: chỉ dùng khi HotelOps đã trả phòng; server đọc HotelOps rồi mới cho đóng.
              <Button icon={<ClipboardCheck className="size-4" aria-hidden />} disabled={busy}
                onClick={() => { setError(null); setConfirm('CLOSE_DEPARTED') }}>
                Đóng booking đã trả trên HotelOps
              </Button>
            )}
            {inHouse && !moving && (
              <Button icon={<ArrowRightLeft className="size-4" aria-hidden />} disabled={busy} onClick={() => setMoving(true)}>
                Chuyển phòng
              </Button>
            )}
            {reserved && (
              <Button icon={<XCircle className="size-4" aria-hidden />} disabled={busy}
                onClick={() => { setError(null); setConfirm('CANCEL') }}>
                Hủy booking
              </Button>
            )}
          </div>
        ) : (
          <p className="text-sm text-muted">Booking đã kết thúc, không còn thao tác khả dụng.</p>
        )}
        {confirm === null && <div className="mt-3"><InlineError error={error} /></div>}
        {checkIn.error && !checkIn.busy && <div className="mt-3"><InlineError error={checkIn.error} /></div>}
        {inHouse && moving && <MovePanel detail={detail.data} onDone={() => setMoving(false)} />}
      </section>

      <History detail={detail.data} />
      </div>

      <ConfirmDialog
        open={confirm !== null}
        title={CONFIRM_TITLE[confirm ?? 'CHECK_OUT']}
        confirmLabel={confirm ? COMMANDS[confirm].label : ''}
        tone={confirm === 'CANCEL' ? 'danger' : 'primary'}
        busy={busy}
        error={error}
        onConfirm={() => confirm && void run(confirm)}
        onClose={() => setConfirm(null)}
      >
        <p>
          Booking <span className="font-mono text-ink">{booking.bookingCode}</span> của{' '}
          <span className="font-medium text-ink">{booking.guestName}</span>, phòng{' '}
          <span className="font-mono text-ink">{booking.room.roomCode}</span>.{' '}
          {confirm === 'CANCEL'
            ? 'Booking sẽ chuyển sang Đã hủy.'
            : confirm === 'CLOSE_DEPARTED'
              ? 'Chỉ đóng booking ở Simulator khi HotelOps đã trả phòng; không gửi lệnh và không đổi trạng thái phòng. Nếu khách đã được chuyển sang phòng khác trên HotelOps, hãy kiểm tra trước khi đóng.'
              : setting?.mode === 'INTEGRATED'
              ? 'Lệnh trả phòng được gửi cho HotelOps; booking chỉ đổi khi HotelOps chấp nhận.'
              : 'Phòng sẽ chuyển sang Cần dọn dẹp.'}
        </p>
      </ConfirmDialog>
      {checkIn.dialog}
    </div>
  )
}

/**
 * Năm nhóm thông tin: khách, nguồn đặt, phòng và lưu trú, tài chính mô phỏng, ghi chú.
 * Booking tạo trước v3.0.0 hiển thị "Chưa có thông tin"; số CCCD luôn là bản che.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-045 #REQ-138
 */
function InformationGroups({ detail }: { detail: BookingDetail }) {
  const { booking, information: info } = detail
  const text = (value: string | null | undefined) => (value && value.trim() ? value : NO_INFORMATION)
  const finance = (value: number | null) => (value === null ? NO_INFORMATION : formatVnd(value))
  return (
    <div className="space-y-5">
      <InfoGroup title="Thông tin khách">
        <Info label="Họ tên" value={booking.guestName} wide />
        <Info label="Điện thoại" value={text(info.guestPhone)} />
        <Info label="Email" value={text(info.guestEmail)} />
        <Info label="CCCD / hộ chiếu" value={info.hasGuestId ? text(info.guestIdMasked) : NO_INFORMATION} />
        <Info label="Số khách" value={`${info.adultCount} người lớn · ${info.childCount} trẻ em`} />
      </InfoGroup>
      <InfoGroup title="Nguồn đặt">
        <Info label="Kênh" value={info.bookingChannel ? BOOKING_CHANNEL_LABEL[info.bookingChannel] : NO_INFORMATION} />
        <Info label="Mã OTA" value={text(info.otaReference)} />
        <Info label="Nguồn dữ liệu" value={BOOKING_SOURCE_LABEL[booking.source]} />
      </InfoGroup>
      <InfoGroup title="Phòng và lưu trú">
        <Info label="Phòng" value={`${booking.room.roomCode} · ${booking.room.roomTypeName || booking.room.roomTypeCode} · ${booking.room.floorName || `Tầng ${booking.room.floor}`} · ${booking.room.branchName || booking.room.branchCode}`} wide />
        <Info label="Nhận phòng" value={formatDate(booking.checkInDate)} />
        <Info label="Trả phòng" value={formatDate(booking.checkOutDate)} />
        <Info label="Giờ đến dự kiến" value={text(info.expectedArrivalTime)} />
        <Info label="Giờ đi dự kiến" value={text(info.expectedDepartureTime)} />
        <Info label="Nhận phòng thực tế" value={info.actualCheckInAt ? formatDateTime(info.actualCheckInAt) : NO_INFORMATION} wide />
      </InfoGroup>
      <InfoGroup title={`Tài chính (${SIMULATED_LABEL})`}>
        <Info label="Giá mỗi đêm" value={finance(info.nightlyRate)} />
        <Info label="Số đêm" value={String(info.nights)} />
        <Info label="Tổng dự kiến" value={finance(info.expectedTotal)} />
        <Info label="Tiền cọc" value={finance(info.depositAmount)} />
      </InfoGroup>
      <InfoGroup title="Ghi chú">
        <Info label="Ghi chú" value={text(booking.note)} wide />
        <Info label="Tạo lúc" value={formatDateTime(booking.createdAt)} />
        <Info label="Cập nhật" value={formatDateTime(booking.updatedAt)} />
      </InfoGroup>
    </div>
  )
}

function InfoGroup({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section aria-label={title}>
      <h3 className="mb-2 text-xs font-semibold tracking-wide text-muted uppercase">{title}</h3>
      <dl className="grid grid-cols-2 gap-x-4 gap-y-3 text-sm">{children}</dl>
    </section>
  )
}

function Info({ label, value, wide }: { label: string; value: string; wide?: boolean }) {
  return (
    <div className={wide ? 'col-span-2' : ''}>
      <dt className="text-xs text-muted">{label}</dt>
      <dd className="num mt-0.5 break-words">{value}</dd>
    </div>
  )
}

export const MOVE_REASON_MAX_LENGTH = 500
export const QUICK_MOVE_REASON = 'Khách thấy phòng không sạch'

/** Bốn lựa chọn tình trạng phòng nguồn; ánh xạ về `sourceRoomCondition` hiện có của API. */
export type MoveChoice = 'UNUSED' | 'USED' | 'UNCLEAN' | 'MAINTENANCE'
export const MOVE_CHOICES: { value: MoveChoice; label: string; condition: SourceRoomCondition }[] = [
  { value: 'UNUSED', label: 'Khách chưa sử dụng phòng', condition: 'UNUSED_CONFIRMED' },
  { value: 'USED', label: 'Khách đã sử dụng phòng', condition: 'USED' },
  { value: 'UNCLEAN', label: QUICK_MOVE_REASON, condition: 'USED' },
  { value: 'MAINTENANCE', label: 'Phòng cần bảo trì', condition: 'MAINTENANCE_REQUIRED' },
]

/**
 * Chuỗi lưu vào `reason`: `<lý do nhanh>` hoặc `<lý do nhanh>: <ghi chú>`; không chọn lý do nhanh thì chỉ là ghi chú.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-166 #REQ-167
 */
export function composeMoveReason(quick: boolean, note: string): string {
  const n = note.trim()
  if (!quick) return n
  return n ? `${QUICK_MOVE_REASON}: ${n}` : QUICK_MOVE_REASON
}

/**
 * Trạng thái phòng nguồn sau chuyển theo nhánh; phòng đích luôn thành OCCUPIED.
 * UNUSED_CONFIRMED chỉ về READY khi STANDALONE và phòng nguồn không bị block; INTEGRATED không gửi READY.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-100 #REQ-101 #REQ-102 #REQ-103 #REQ-104 #REQ-106
 */
export function previewMove(
  condition: SourceRoomCondition,
  mode: IntegrationMode | undefined,
  sourceBlocked: boolean,
): { sourceAfter: RoomStatus; targetAfter: RoomStatus } {
  const sourceAfter: RoomStatus =
    condition === 'UNUSED_CONFIRMED'
      ? mode === 'STANDALONE' && !sourceBlocked
        ? 'READY'
        : 'INSPECTION'
      : condition === 'USED'
        ? 'DIRTY'
        : condition === 'MAINTENANCE_REQUIRED'
          ? 'MAINTENANCE'
          : 'INSPECTION'
  return { sourceAfter, targetAfter: 'OCCUPIED' }
}

export const INTEGRATED_MOVE_REASON_MIN_LENGTH = 10

/**
 * Lỗi phía client của form chuyển phòng; server vẫn kiểm tra lại.
 * Tích hợp HotelOps chỉ nhận phòng nguồn đã sử dụng và lý do tối thiểu 10 ký tự.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-192
 */
export function moveFormError(
  target: string,
  condition: SourceRoomCondition,
  unusedConfirmed: boolean,
  reason: string,
  quick = false,
  integrated = false,
): string | null {
  if (!target) return 'Chọn phòng đích.'
  if (integrated && condition !== 'USED') return 'HotelOps chỉ hỗ trợ chuyển phòng khi khách đã sử dụng phòng nguồn.'
  if (integrated && composeMoveReason(quick, reason).length < INTEGRATED_MOVE_REASON_MIN_LENGTH)
    return `Tích hợp HotelOps yêu cầu lý do tối thiểu ${INTEGRATED_MOVE_REASON_MIN_LENGTH} ký tự.`
  if (condition === 'UNUSED_CONFIRMED' && !unusedConfirmed) return 'Xác nhận phòng nguồn chưa được sử dụng.'
  if (condition === 'MAINTENANCE_REQUIRED' && !reason.trim()) return 'Nhập mô tả sự cố cần bảo trì.'
  if (composeMoveReason(quick, reason).length > MOVE_REASON_MAX_LENGTH) return `Mô tả tối đa ${MOVE_REASON_MAX_LENGTH} ký tự.`
  return null
}

/**
 * Phòng đích hợp lệ: READY, không khóa, đủ sức chứa, khác phòng hiện tại và không có booking
 * RESERVED/IN_HOUSE đã biết giao với khoảng [hôm nay, ngày trả phòng).
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-106
 */
export function isMoveTarget(
  room: Pick<Room, 'roomCode' | 'status' | 'isBlocked' | 'capacity' | 'currentBooking' | 'upcomingBooking'>,
  booking: Pick<BookingListItem, 'guestCount' | 'checkOutDate'> & { roomCode: string },
  today: string,
) {
  if (room.status !== 'READY' || room.isBlocked) return false
  if (room.roomCode === booking.roomCode || room.capacity < booking.guestCount) return false
  return ![room.currentBooking, room.upcomingBooking].some(
    (b) =>
      b !== null &&
      (b.status === 'RESERVED' || b.status === 'IN_HOUSE') &&
      b.checkInDate < booking.checkOutDate &&
      b.checkOutDate > today,
  )
}

/** Form chuyển phòng bốn nhánh: tình trạng phòng nguồn, xác nhận/mô tả, xem trước và phòng đích hợp lệ. */
function MovePanel({ detail, onDone }: { detail: BookingDetail; onDone: () => void }) {
  const { notify, refreshAll, setting } = useApp()
  const { booking } = detail
  const rooms = useResource(() => api.rooms(), [])
  const [target, setTarget] = useState('')
  const [choice, setChoice] = useState<MoveChoice>('USED')
  const [reason, setReason] = useState('')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const today = todayIso()
  const integrated = setting?.mode === 'INTEGRATED'
  // Mã phòng có thể trùng giữa các chi nhánh; chỉ chuyển trong cùng chi nhánh.
  const branchRooms = (rooms.data?.items ?? []).filter((r) => r.branchCode === booking.room.branchCode)
  const source = branchRooms.find((r) => r.roomCode === booking.room.roomCode)
  const candidates = branchRooms.filter((r) => isMoveTarget(r, { ...booking, roomCode: booking.room.roomCode }, today))
  const condition = MOVE_CHOICES.find((c) => c.value === choice)!.condition
  const quick = choice === 'UNCLEAN'
  const preview = previewMove(condition, setting?.mode, source?.isBlocked ?? false)
  const formError = moveFormError(target, condition, true, reason, quick, integrated)

  const submit = async () => {
    setTouched(true)
    if (formError) return
    setBusy(true)
    setError(null)
    try {
      const result = await api.moveRoom(booking.bookingCode, {
        targetRoomCode: target,
        sourceRoomCondition: condition,
        unusedConfirmed: condition === 'UNUSED_CONFIRMED',
        reason: composeMoveReason(quick, reason) || undefined,
      })
      notify(describeCommandResult('Chuyển phòng', result, setting?.mode))
      refreshAll()
      onDone()
    } catch (err) {
      setError(toApiError(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="mt-4 space-y-3 rounded-lg border border-line bg-canvas p-4">
      <p className="text-sm font-medium">Chuyển từ phòng {booking.room.roomCode}</p>
      {rooms.error ? (
        <InlineError error={rooms.error} />
      ) : !rooms.data ? (
        <LoadingState label="Đang tìm phòng sẵn sàng…" />
      ) : candidates.length === 0 ? (
        <p className="text-sm text-muted">
          Không có phòng Sẵn sàng, không khóa, đủ chỗ cho {booking.guestCount} khách và không trùng booking.
        </p>
      ) : (
        <div>
          <label className={labelClass} htmlFor="move-target">
            Phòng đích
          </label>
          <select id="move-target" className={inputClass} value={target} onChange={(e) => setTarget(e.target.value)}>
            <option value="">— Chọn phòng sẵn sàng —</option>
            {candidates.map((r) => (
              <option key={r.roomId} value={r.roomCode}>
                {r.roomCode} · {r.roomTypeName || r.roomTypeCode} · {r.floorName || `Tầng ${r.floor}`} · {r.capacity} khách
              </option>
            ))}
          </select>
        </div>
      )}

      <fieldset>
        <legend className={labelClass}>Tình trạng phòng nguồn</legend>
        <div className="grid gap-1.5 sm:grid-cols-2">
          {MOVE_CHOICES.map((c) => (
            <label key={c.value} className="flex items-center gap-2 text-sm">
              <input
                type="radio"
                name="source-room-condition"
                value={c.value}
                checked={choice === c.value}
                disabled={integrated && c.condition !== 'USED'}
                onChange={() => setChoice(c.value)}
              />
              <span className={integrated && c.condition !== 'USED' ? 'text-subtle' : ''}>{c.label}</span>
            </label>
          ))}
        </div>
        {integrated && (
          <p className="mt-1.5 text-xs text-muted">
            HotelOps chỉ hỗ trợ chuyển phòng khi phòng nguồn đã được sử dụng; các lựa chọn khác chỉ dùng khi chạy độc lập.
          </p>
        )}
      </fieldset>

      <div>
        <label className={labelClass} htmlFor="move-reason">
          {condition === 'MAINTENANCE_REQUIRED'
            ? 'Mô tả sự cố (bắt buộc)'
            : integrated && !quick
              ? `Lý do (bắt buộc, tối thiểu ${INTEGRATED_MOVE_REASON_MIN_LENGTH} ký tự)`
              : 'Lý do (không bắt buộc)'}
        </label>
        <textarea
          id="move-reason"
          rows={2}
          maxLength={MOVE_REASON_MAX_LENGTH - (quick ? QUICK_MOVE_REASON.length + 2 : 0)}
          className={`${inputClass} h-auto py-2`}
          value={reason}
          onChange={(e) => setReason(e.target.value)}
        />
      </div>

      <p className="num rounded-md border border-line bg-surface px-3 py-2 text-sm" aria-live="polite">
        Sau chuyển: phòng {booking.room.roomCode} → <RoomStatusBadge status={preview.sourceAfter} />
        {target && (
          <>
            {' '}· phòng {target} → <RoomStatusBadge status={preview.targetAfter} />
          </>
        )}
      </p>

      {touched && formError && (
        <p className="text-xs text-danger" role="alert">
          {formError}
        </p>
      )}
      <InlineError error={error} />
      <div className="flex justify-end gap-2">
        <Button size="sm" variant="ghost" onClick={onDone} disabled={busy}>
          Bỏ qua
        </Button>
        <Button size="sm" variant="primary" loading={busy} disabled={!target}
          icon={<ArrowRightLeft className="size-3.5" aria-hidden />} onClick={() => void submit()}>
          Chuyển phòng
        </Button>
      </div>
    </div>
  )
}

type HistoryItem =
  | { kind: 'event'; at: string; event: BookingDetail['events'][number] }
  | { kind: 'move'; at: string; move: BookingDetail['roomMoves'][number] }

function History({ detail }: { detail: BookingDetail }) {
  const items: HistoryItem[] = [
    ...detail.events.map((event) => ({ kind: 'event' as const, at: event.createdAt, event })),
    ...detail.roomMoves.map((move) => ({ kind: 'move' as const, at: move.movedAt, move })),
  ].sort((a, b) => a.at.localeCompare(b.at))

  return (
    <section aria-labelledby="history-heading" className="rounded-lg border border-line bg-surface p-5">
      <h3 id="history-heading" className="mb-3 text-sm font-semibold">
        Lịch sử
      </h3>
      {items.length === 0 ? (
        <p className="text-sm text-muted">Chưa có sự kiện.</p>
      ) : (
        <ol className="relative space-y-4 border-l border-line pl-4">
          {items.map((item) => (
            <li key={item.kind === 'event' ? item.event.eventId : `move-${item.at}`} className="relative">
              <span className="absolute top-1.5 -left-[21px] size-2.5 rounded-full border-2 border-surface bg-line-strong" aria-hidden />
              <p className="num text-xs text-subtle">{formatDateTime(item.at)}</p>
              {item.kind === 'event' ? (
                <div className="mt-0.5 text-sm">
                  <p className="flex flex-wrap items-center gap-2">
                    <span className="font-medium">{EVENT_TYPE_LABEL[item.event.eventType]}</span>
                    <DeliveryStatusBadge status={item.event.status} />
                    <span className="text-xs text-muted">
                      {item.event.direction === 'OUTBOUND' ? 'Gửi HotelOps' : 'Nhận từ HotelOps'} · {item.event.attempts} lần
                    </span>
                  </p>
                  <p className="mt-0.5 font-mono text-xs break-all text-subtle">{item.event.eventId}</p>
                  {item.event.lastError && <p className="mt-0.5 text-xs text-danger">{item.event.lastError}</p>}
                </div>
              ) : (
                <p className="mt-0.5 text-sm">
                  <span className="font-medium">Chuyển phòng</span>{' '}
                  <span className="font-mono">{item.move.fromRoomCode ?? item.move.fromRoomId}</span> →{' '}
                  <span className="font-mono">{item.move.toRoomCode ?? item.move.toRoomId}</span>
                  {item.move.sourceRoomCondition && (
                    <span className="block text-xs text-muted">
                      {SOURCE_ROOM_CONDITION_LABEL[item.move.sourceRoomCondition]}
                      {item.move.reason ? ` · ${item.move.reason}` : ''}
                    </span>
                  )}
                </p>
              )}
            </li>
          ))}
        </ol>
      )}
    </section>
  )
}
