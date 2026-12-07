import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router'
import {
  ArrowRightLeft,
  CalendarPlus,
  Clock,
  Lock,
  LogIn,
  LogOut,
  RefreshCw,
  Search,
  UserRound,
  UserRoundPlus,
  X,
  XCircle,
} from 'lucide-react'
import {
  api,
  ROOM_STATUSES,
  toApiError,
  type ApiError,
  type BookingCommandResult,
  type Room,
  type RoomAction,
  type RoomBoardCounts,
  type RoomBooking,
  type RoomFilter,
  type RoomStatus,
} from '../lib/api-client'
import { useApp } from '../lib/app-context'
import { describeCommandResult } from '../lib/command-result'
import { boardNotice } from '../lib/hotelops'
import { formatDate, formatDateTime, ROOM_STATUS_META, TONE_CLASS, TONE_STRIP } from '../lib/labels'
import { controlBase, labelClass } from '../lib/styles'
import { useDebounced } from '../lib/use-debounced'
import { useResource } from '../lib/use-resource'
import { PageHeader } from '../components/AppLayout'
import { useCheckIn } from '../components/use-check-in'
import { Button } from '../components/Button'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { EmptyState, ErrorState, LoadingState } from '../components/Feedback'
import { Badge, BookingStatusBadge, RoomStatusBadge, SourceBadge } from '../components/StatusBadge'

interface PendingAction {
  kind: 'CHECK_OUT' | 'CANCEL'
  room: Room
  booking: RoomBooking
}

/** Mã phòng có thể trùng giữa các chi nhánh nên luôn gửi kèm chi nhánh. */
const roomQuery = (room: Room) =>
  `room=${encodeURIComponent(room.roomCode)}&branch=${encodeURIComponent(room.branchCode)}`

/** Booking mà hành động nhanh áp dụng: đang lưu trú cho trả phòng/chuyển, đã đặt cho nhận/hủy. */
function bookingFor(room: Room, action: RoomAction): RoomBooking | null {
  const candidates = [room.currentBooking, room.upcomingBooking].filter((b): b is RoomBooking => b !== null)
  const wanted = action === 'CHECK_OUT' || action === 'MOVE' ? 'IN_HOUSE' : 'RESERVED'
  return candidates.find((b) => b.status === wanted) ?? null
}

/**
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-001 #REQ-002 #REQ-003 #REQ-004 #REQ-005 #REQ-006 #REQ-007 #REQ-098
 */
export function RoomBoardPage() {
  const navigate = useNavigate()
  const { dataVersion, notify, refreshAll, setting, hotelOps, hotelOpsError, openSettings } = useApp()
  const [search, setSearch] = useState('')
  const [branchCode, setBranchCode] = useState('')
  const [floor, setFloor] = useState('')
  const [roomTypeCode, setRoomTypeCode] = useState('')
  const [status, setStatus] = useState<RoomStatus | ''>('')
  const debouncedSearch = useDebounced(search.trim(), 300)

  const filter: RoomFilter = {
    search: debouncedSearch || undefined,
    branchCode: branchCode || undefined,
    floor: floor ? Number(floor) : undefined,
    roomTypeCode: roomTypeCode || undefined,
    status: status || undefined,
  }
  const rooms = useResource(
    () => api.rooms(filter),
    // Tải lại sau mỗi lần đồng bộ HotelOps để bảng phòng theo kịp trạng thái bên đó.
    [debouncedSearch, branchCode, floor, roomTypeCode, status, dataVersion, hotelOps?.lastSuccessAt],
  )
  // Tùy chọn bộ lọc lấy từ toàn bộ phòng, không phụ thuộc bộ lọc đang chọn.
  const allRooms = useResource(() => api.rooms(), [dataVersion, hotelOps?.lastSuccessAt])
  const options = useMemo(() => {
    const items = allRooms.data?.items ?? []
    const uniq = <T,>(values: T[]) =>
      [...new Set(values)].sort((a, b) => String(a).localeCompare(String(b), 'vi', { numeric: true }))
    return {
      branches: uniq(items.map((r) => r.branchCode)),
      branchNames: new Map(items.map((r) => [r.branchCode, r.branchName || r.branchCode])),
      floors: uniq(items.map((r) => r.floor)),
      floorNames: new Map(items.map((r) => [r.floor, r.floorName || `Tầng ${r.floor}`])),
      types: uniq(items.map((r) => r.roomTypeCode)),
      typeNames: new Map(items.map((r) => [r.roomTypeCode, r.roomTypeName || r.roomTypeCode])),
    }
  }, [allRooms.data])

  const [pending, setPending] = useState<PendingAction | null>(null)
  const [busyKey, setBusyKey] = useState<string | null>(null)
  const [actionError, setActionError] = useState<ApiError | null>(null)
  const checkIn = useCheckIn()

  const activeFilters = [
    search.trim() && `mã phòng chứa “${search.trim()}”`,
    branchCode && `chi nhánh ${options.branchNames.get(branchCode) ?? branchCode}`,
    floor && `tầng ${floor}`,
    roomTypeCode && `loại ${options.typeNames.get(roomTypeCode) ?? roomTypeCode}`,
    status && `trạng thái ${ROOM_STATUS_META[status].label}`,
  ].filter(Boolean) as string[]

  const clearFilters = () => {
    setSearch('')
    setBranchCode('')
    setFloor('')
    setRoomTypeCode('')
    setStatus('')
  }

  const runCommand = async (key: string, label: string, command: () => Promise<BookingCommandResult>) => {
    setBusyKey(key)
    setActionError(null)
    try {
      const result = await command()
      notify(describeCommandResult(label, result, setting?.mode))
      setPending(null)
      refreshAll()
    } catch (err) {
      const error = toApiError(err)
      if (pending) setActionError(error)
      else notify({ tone: 'error', title: `${label}: ${error.title}`, detail: error.message })
    } finally {
      setBusyKey(null)
    }
  }

  const onAction = (room: Room, action: RoomAction) => {
    const booking = bookingFor(room, action)
    switch (action) {
      case 'RESERVE':
        navigate(`/bookings?new=reservation&${roomQuery(room)}`)
        return
      case 'WALK_IN':
        navigate(`/bookings?new=walk-in&${roomQuery(room)}`)
        return
      case 'MOVE':
        if (booking) navigate(`/bookings/${encodeURIComponent(booking.bookingCode)}?action=move`)
        return
      case 'CHECK_IN':
        if (booking) void checkIn.start(booking.bookingCode)
        return
      case 'CHECK_OUT':
      case 'CANCEL':
        if (booking) {
          setActionError(null)
          setPending({ kind: action, room, booking })
        }
        return
    }
  }

  const items = rooms.data?.items ?? []
  const integrated = setting?.mode === 'INTEGRATED'
  const notice = integrated ? boardNotice(hotelOps, hotelOpsError, formatDateTime) : null
  const nothingSynced = integrated && allRooms.data?.totalRooms === 0

  return (
    <>
      <PageHeader
        title="Room Board"
        description="Trạng thái vận hành và booking của từng phòng."
        actions={
          <>
            <Button
              icon={<RefreshCw className={`size-4 ${rooms.loading ? 'animate-spin' : ''}`} aria-hidden />}
              onClick={refreshAll}
            >
              Làm mới
            </Button>
            <Button
              variant="primary"
              icon={<CalendarPlus className="size-4" aria-hidden />}
              onClick={() => navigate('/bookings?new=reservation')}
            >
              Đặt phòng
            </Button>
          </>
        }
      />

      {notice && (
        <div role="status" className="mb-4 flex flex-wrap items-center justify-between gap-2 rounded-md bg-warn-soft px-3 py-2 text-sm text-warn">
          <p>{notice}</p>
          <Button size="sm" onClick={openSettings}>
            Xem kết nối
          </Button>
        </div>
      )}

      <section aria-label="Bộ lọc phòng" className="mb-4 grid grid-cols-2 gap-3 lg:grid-cols-[minmax(200px,1.4fr)_repeat(4,minmax(0,1fr))]">
        <div className="col-span-2 lg:col-span-1">
          <label className={labelClass} htmlFor="room-search">
            Tìm mã phòng
          </label>
          <div className="relative">
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-subtle" aria-hidden />
            <input
              id="room-search"
              type="search"
              placeholder="VD: 10"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className={`${controlBase} w-full pl-9`}
            />
          </div>
        </div>
        <FilterSelect id="room-branch" label="Chi nhánh" value={branchCode} onChange={setBranchCode}
          options={options.branches.map((b) => [b, options.branchNames.get(b) ?? b])} />
        <FilterSelect id="room-floor" label="Tầng" value={floor} onChange={setFloor}
          options={options.floors.map((f) => [String(f), options.floorNames.get(f) ?? `Tầng ${f}`])} />
        <FilterSelect id="room-type" label="Loại phòng" value={roomTypeCode} onChange={setRoomTypeCode}
          options={options.types.map((t) => [t, options.typeNames.get(t) ?? t])} />
        <FilterSelect id="room-status" label="Trạng thái phòng" value={status}
          onChange={(v) => setStatus(v as RoomStatus | '')}
          options={ROOM_STATUSES.map((s) => [s, ROOM_STATUS_META[s].label])} />
      </section>

      {(allRooms.data?.counts ?? rooms.data?.counts) && (
        <StatusCounts
          counts={(allRooms.data?.counts ?? rooms.data?.counts)!}
          selected={status}
          onSelect={(s) => setStatus(s === status ? '' : s)}
        />
      )}

      <div className="mb-3 flex flex-wrap items-center justify-between gap-2 text-sm text-muted">
        <p className="num">
          {rooms.data ? `${items.length} / ${allRooms.data?.totalRooms ?? rooms.data.totalRooms} phòng` : ' '}
        </p>
        {activeFilters.length > 0 && (
          <Button size="sm" variant="ghost" icon={<X className="size-3.5" aria-hidden />} onClick={clearFilters}>
            Xóa bộ lọc
          </Button>
        )}
      </div>

      {rooms.error && !rooms.data ? (
        <div className="rounded-lg border border-line bg-surface">
          <ErrorState error={rooms.error} onRetry={rooms.reload} />
        </div>
      ) : !rooms.data ? (
        <LoadingState label="Đang tải danh sách phòng…" />
      ) : nothingSynced ? (
        <div className="rounded-lg border border-line bg-surface">
          <EmptyState
            title="Chưa có phòng nào đồng bộ từ HotelOps"
            description="Kiểm tra kết nối và API Key tích hợp, rồi bấm Đồng bộ ngay."
            action={
              <Button size="sm" onClick={openSettings}>
                Xem kết nối
              </Button>
            }
          />
        </div>
      ) : items.length === 0 ? (
        <div className="rounded-lg border border-line bg-surface">
          <EmptyState
            title="Không có phòng khớp bộ lọc"
            description={`Đang lọc: ${activeFilters.join(', ') || 'không có'}.`}
            action={
              <Button size="sm" onClick={clearFilters}>
                Xóa bộ lọc
              </Button>
            }
          />
        </div>
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4" aria-busy={rooms.loading}>
          {items.map((room) => (
            <RoomTile key={room.roomId} room={room} busyKey={busyKey ?? (checkIn.busy ? '*' : null)} onAction={onAction} />
          ))}
        </ul>
      )}

      <ConfirmDialog
        open={pending !== null}
        title={pending?.kind === 'CHECK_OUT' ? 'Xác nhận trả phòng' : 'Xác nhận hủy booking'}
        confirmLabel={pending?.kind === 'CHECK_OUT' ? 'Trả phòng' : 'Hủy booking'}
        tone={pending?.kind === 'CANCEL' ? 'danger' : 'primary'}
        busy={busyKey !== null}
        error={actionError}
        onClose={() => setPending(null)}
        onConfirm={() => {
          if (!pending) return
          const code = pending.booking.bookingCode
          if (pending.kind === 'CHECK_OUT')
            void runCommand(`${pending.room.roomId}:CHECK_OUT`, 'Trả phòng', () => api.checkOut(code))
          else void runCommand(`${pending.room.roomId}:CANCEL`, 'Hủy booking', () => api.cancel(code))
        }}
      >
        {pending && (
          <p>
            Booking <span className="font-mono text-ink">{pending.booking.bookingCode}</span> của{' '}
            <span className="font-medium text-ink">{pending.booking.guestName}</span> tại phòng{' '}
            <span className="font-mono text-ink">{pending.room.roomCode}</span>.{' '}
            {pending.kind === 'CHECK_OUT'
              ? setting?.mode === 'INTEGRATED'
                ? 'Lệnh trả phòng được gửi cho HotelOps; booking chỉ đổi khi HotelOps chấp nhận.'
                : 'Phòng sẽ chuyển sang Cần dọn dẹp.'
              : 'Booking sẽ chuyển sang Đã hủy.'}
          </p>
        )}
      </ConfirmDialog>
      {checkIn.dialog}
    </>
  )
}

/**
 * Đếm tám trạng thái trên toàn bộ phòng và số phòng trống.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-098
 */
function StatusCounts({
  counts,
  selected,
  onSelect,
}: {
  counts: RoomBoardCounts
  selected: RoomStatus | ''
  onSelect: (status: RoomStatus) => void
}) {
  return (
    <section aria-label="Thống kê trạng thái phòng" className="mb-4 flex flex-wrap items-center gap-2 text-sm">
      {ROOM_STATUSES.map((s) => {
        const meta = ROOM_STATUS_META[s]
        return (
          <button
            key={s}
            type="button"
            aria-pressed={selected === s}
            onClick={() => onSelect(s)}
            className={`num inline-flex items-center gap-1.5 rounded-md px-2 py-1 text-xs ring-1 ring-inset ${TONE_CLASS[meta.tone]} ${
              selected === s ? 'outline-2 outline-offset-1 outline-accent' : ''
            }`}
          >
            {meta.label}
            <span className="font-semibold">{counts.byStatus[s] ?? 0}</span>
          </button>
        )
      })}
      <span className="mx-1 h-5 w-px bg-line" aria-hidden />
      <span className="num text-muted" title="Phòng không OCCUPIED và không RESERVED">
        Phòng trống: <span className="font-semibold text-ink">{counts.vacantRooms}</span>
      </span>
    </section>
  )
}

function FilterSelect({
  id,
  label,
  value,
  onChange,
  options,
}: {
  id: string
  label: string
  value: string
  onChange: (value: string) => void
  options: [string, string][]
}) {
  return (
    <div>
      <label className={labelClass} htmlFor={id}>
        {label}
      </label>
      <select id={id} value={value} onChange={(e) => onChange(e.target.value)} className={`${controlBase} w-full`}>
        <option value="">Tất cả</option>
        {options.map(([v, text]) => (
          <option key={v} value={v}>
            {text}
          </option>
        ))}
      </select>
    </div>
  )
}

const ACTION_META: Record<RoomAction, { label: string; icon: typeof LogIn; primary?: boolean }> = {
  CHECK_IN: { label: 'Nhận phòng', icon: LogIn, primary: true },
  CHECK_OUT: { label: 'Trả phòng', icon: LogOut, primary: true },
  WALK_IN: { label: 'Walk-in', icon: UserRoundPlus, primary: true },
  RESERVE: { label: 'Đặt phòng', icon: CalendarPlus },
  MOVE: { label: 'Chuyển phòng', icon: ArrowRightLeft },
  CANCEL: { label: 'Hủy', icon: XCircle },
}

function RoomTile({
  room,
  busyKey,
  onAction,
}: {
  room: Room
  busyKey: string | null
  onAction: (room: Room, action: RoomAction) => void
}) {
  const tone = ROOM_STATUS_META[room.status].tone
  const booking = room.currentBooking ?? room.upcomingBooking
  const bookingLabel = room.currentBooking ? 'Booking hiện tại' : 'Booking sắp tới'

  return (
    <li className="relative flex flex-col overflow-hidden rounded-lg border border-line bg-surface">
      <span className={`absolute inset-y-0 left-0 w-1 ${TONE_STRIP[tone]}`} aria-hidden />
      <div className="flex items-start justify-between gap-3 px-4 pt-3.5 pl-5">
        <div className="min-w-0">
          <p className="flex items-baseline gap-2">
            <span className="num text-xl font-semibold tracking-tight">{room.roomCode}</span>
            <span className="truncate text-xs text-muted">
              {room.roomTypeName ?? room.roomTypeCode} · {room.floorName ?? `Tầng ${room.floor}`} · {room.capacity} khách ·{' '}
              {room.branchName ?? room.branchCode}
            </span>
          </p>
          <div className="mt-1.5 flex flex-wrap items-center gap-1.5">
            <RoomStatusBadge status={room.status} />
            {room.isBlocked && (
              <Badge tone="danger" title="Phòng bị khóa">
                <Lock className="size-3" aria-hidden /> Khóa
              </Badge>
            )}
          </div>
        </div>
        <div className="shrink-0 text-right">
          <p className="num text-xs text-muted" title="Số lượt quay vòng phòng">
            Turnover <span className="font-semibold text-ink">{room.turnoverNo}</span>
          </p>
          <div className="mt-1">
            <SourceBadge source={room.lastStatusSource} always />
          </div>
        </div>
      </div>

      <div className="mx-4 mt-3 ml-5 min-h-[58px] rounded-md bg-canvas px-3 py-2 text-sm">
        {booking ? (
          <>
            <div className="flex items-center justify-between gap-2">
              <span className="text-xs text-muted">{bookingLabel}</span>
              <BookingStatusBadge status={booking.status} />
            </div>
            <p className="mt-0.5 flex items-center gap-1.5 truncate font-medium">
              <UserRound className="size-3.5 shrink-0 text-subtle" aria-hidden />
              <span className="truncate">{booking.guestName}</span>
              <span className="font-normal text-muted">· {booking.guestCount} khách</span>
            </p>
            <p className="num text-xs text-muted">
              {formatDate(booking.checkInDate)} → {formatDate(booking.checkOutDate)} ·{' '}
              <span className="font-mono">{booking.bookingCode}</span>
            </p>
          </>
        ) : (
          <p className="py-2 text-muted">Không có booking hiện tại hoặc sắp tới.</p>
        )}
      </div>

      <p className="mx-4 mt-2 mb-3 ml-5 flex items-center gap-1.5 text-xs text-subtle">
        <Clock className="size-3" aria-hidden />
        Cập nhật trạng thái: {formatDateTime(room.lastStatusAt)}
      </p>

      <div className="mt-auto flex flex-wrap gap-1.5 border-t border-line px-4 py-3 pl-5">
        {room.availableActions.length === 0 ? (
          <span className="text-xs text-subtle">Không có thao tác khả dụng ở trạng thái này.</span>
        ) : (
          room.availableActions.map((action) => {
            const meta = ACTION_META[action]
            const Icon = meta.icon
            return (
              <Button
                key={action}
                size="sm"
                variant={meta.primary ? 'primary' : 'secondary'}
                icon={<Icon className="size-3.5" aria-hidden />}
                loading={busyKey === `${room.roomId}:${action}`}
                disabled={busyKey !== null}
                onClick={() => onAction(room, action)}
              >
                {meta.label}
              </Button>
            )
          })
        )}
      </div>
    </li>
  )
}
