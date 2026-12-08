import { useCallback, useMemo, useRef, useState } from 'react'
import { CalendarPlus, LogIn, LogOut, RefreshCw, Search, X, XCircle } from 'lucide-react'
import {
  api,
  toApiError,
  type ApiError,
  type RoomAction,
  type RoomBoard,
  type RoomBoardItem,
} from '../lib/api-client'
import { formatDateTime, readinessMeta, ROOM_STATUS_META, TONE_CLASS, TONE_STRIP } from '../lib/labels'
import { filterRooms, groupCounts, roomOptions, STATUS_GROUPS, type RoomFilter } from '../lib/rooms'
import { controlBase, labelClass } from '../lib/styles'
import type { Resource } from '../lib/use-resource'
import { PageHeader } from '../components/AppLayout'
import { Button } from '../components/Button'
import { ConfirmDialog } from '../components/ConfirmDialog'
import { EmptyState, ErrorState, LoadingState } from '../components/Feedback'
import { Badge, RoomStatusBadge } from '../components/StatusBadge'
import { ToastViewport, type Toast } from '../components/ToastViewport'

const TOAST_MS = 6000
const NO_FILTER: RoomFilter = { search: '', branchCode: '', floor: '', roomTypeCode: '', status: '' }

const ACTION_META: Record<RoomAction, { label: string; icon: typeof LogIn; primary?: boolean }> = {
  RESERVE: { label: 'Đặt phòng', icon: CalendarPlus, primary: true },
  CHECK_IN: { label: 'Check-in', icon: LogIn, primary: true },
  CHECK_OUT: { label: 'Check-out', icon: LogOut, primary: true },
  CANCEL: { label: 'Hủy phòng', icon: XCircle },
}

/** Hai thao tác khó hoàn tác phải xác nhận trước. */
const CONFIRM_TEXT: Partial<Record<RoomAction, string>> = {
  CHECK_OUT: 'Phòng sẽ được trả trên HotelOps và chuyển sang chờ dọn.',
  CANCEL: 'Việc giữ phòng trên HotelOps sẽ bị hủy.',
}

/**
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-204
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-205
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-206
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-207
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-209
 */
export function RoomBoardPage({ board }: { board: Resource<RoomBoard> }) {
  const [filter, setFilter] = useState(NO_FILTER)
  const set = (patch: Partial<RoomFilter>) => setFilter((current) => ({ ...current, ...patch }))
  const [pending, setPending] = useState<{ action: RoomAction; item: RoomBoardItem } | null>(null)
  const [busyKey, setBusyKey] = useState<string | null>(null)
  const [actionError, setActionError] = useState<ApiError | null>(null)
  const [toasts, setToasts] = useState<Toast[]>([])
  const nextId = useRef(1)

  const dismiss = useCallback((id: number) => setToasts((list) => list.filter((t) => t.id !== id)), [])
  const notify = (toast: Omit<Toast, 'id'>) => {
    const id = nextId.current++
    setToasts((list) => [...list.slice(-3), { ...toast, id }])
    window.setTimeout(() => dismiss(id), TOAST_MS)
  }

  const all = useMemo(() => board.data?.rooms ?? [], [board.data])
  const items = filterRooms(all, filter)
  const options = useMemo(() => roomOptions(all), [all])
  const filtering = Object.values(filter).some((value) => value.trim() !== '')
  // Dữ liệu cũ còn trên màn hình chỉ để tham khảo, không được thao tác trên đó.
  const stale = board.data !== null && board.error !== null

  const run = async (action: RoomAction, item: RoomBoardItem) => {
    const label = `Phòng ${item.room.roomCode} · ${ACTION_META[action].label}`
    setBusyKey(`${item.room.hotelOpsRoomId}:${action}`)
    setActionError(null)
    try {
      await api.act(item.room.hotelOpsRoomId, action, item.rowVersion)
      notify({ tone: 'success', title: `${label}: HotelOps đã nhận` })
      setPending(null)
    } catch (err) {
      const error = toApiError(err)
      if (CONFIRM_TEXT[action]) setActionError(error)
      else notify({ tone: 'error', title: `${label}: ${error.title}`, detail: error.message })
    } finally {
      setBusyKey(null)
      board.reload()
    }
  }

  const onAction = (item: RoomBoardItem, action: RoomAction) => {
    if (!CONFIRM_TEXT[action]) {
      void run(action, item)
      return
    }
    setActionError(null)
    setPending({ action, item })
  }

  return (
    <>
      <PageHeader
        title="Room Board"
        description="Trạng thái phòng đọc trực tiếp từ HotelOps."
        actions={
          <Button
            icon={<RefreshCw className={`size-4 ${board.loading ? 'animate-spin' : ''}`} aria-hidden />}
            onClick={board.reload}
          >
            Làm mới
          </Button>
        }
      />

      {stale && (
        <p role="status" className="mb-4 rounded-md bg-warn-soft px-3 py-2 text-sm text-warn">
          {board.error!.title}. {board.error!.message} Đang hiển thị dữ liệu đọc lúc{' '}
          {formatDateTime(board.data!.readAt)}; tạm khóa thao tác.
        </p>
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
              value={filter.search}
              onChange={(e) => set({ search: e.target.value })}
              className={`${controlBase} w-full pl-9`}
            />
          </div>
        </div>
        <FilterSelect id="room-branch" label="Chi nhánh" value={filter.branchCode}
          onChange={(branchCode) => set({ branchCode })} options={options.branches} />
        <FilterSelect id="room-floor" label="Tầng" value={filter.floor}
          onChange={(floor) => set({ floor })} options={options.floors} />
        <FilterSelect id="room-type" label="Loại phòng" value={filter.roomTypeCode}
          onChange={(roomTypeCode) => set({ roomTypeCode })} options={options.types} />
        <FilterSelect id="room-status" label="Trạng thái phòng" value={filter.status}
          onChange={(status) => set({ status })}
          options={STATUS_GROUPS.map((s) => [s, ROOM_STATUS_META[s].label])} />
      </section>

      {board.data && (
        <StatusCounts rooms={filterRooms(all, { ...NO_FILTER, branchCode: filter.branchCode })} selected={filter.status}
          onSelect={(status) => set({ status: status === filter.status ? '' : status })} />
      )}

      <div className="mb-3 flex flex-wrap items-center justify-between gap-2 text-sm text-muted">
        <p className="num">{board.data ? `${items.length} / ${all.length} phòng` : ' '}</p>
        {filtering && (
          <Button size="sm" variant="ghost" icon={<X className="size-3.5" aria-hidden />} onClick={() => setFilter(NO_FILTER)}>
            Xóa bộ lọc
          </Button>
        )}
      </div>

      {board.error && !board.data ? (
        <div className="rounded-lg border border-line bg-surface">
          <ErrorState error={board.error} onRetry={board.reload} />
        </div>
      ) : !board.data ? (
        <LoadingState label="Đang tải danh sách phòng…" />
      ) : items.length === 0 ? (
        <div className="rounded-lg border border-line bg-surface">
          <EmptyState title={filtering ? 'Không có phòng khớp bộ lọc' : 'HotelOps chưa có phòng nào'} />
        </div>
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4">
          {items.map((item) => (
            <RoomTile key={item.room.hotelOpsRoomId} item={item} busyKey={busyKey} disabled={stale} onAction={onAction} />
          ))}
        </ul>
      )}

      <ConfirmDialog
        open={pending !== null}
        title={pending ? `Xác nhận ${ACTION_META[pending.action].label.toLowerCase()}` : ''}
        confirmLabel={pending ? ACTION_META[pending.action].label : ''}
        tone={pending?.action === 'CANCEL' ? 'danger' : 'primary'}
        busy={busyKey !== null}
        error={actionError}
        onClose={() => setPending(null)}
        onConfirm={() => {
          if (!pending) return
          // Dùng phiên bản phòng lúc mở hộp thoại: phòng đổi trong lúc chờ thì HotelOps sẽ từ chối.
          void run(pending.action, pending.item)
        }}
      >
        {pending && (
          <p>
            Phòng <span className="font-mono text-ink">{pending.item.room.roomCode}</span> ({pending.item.room.branchName}).{' '}
            {CONFIRM_TEXT[pending.action]}
          </p>
        )}
      </ConfirmDialog>
      <ToastViewport toasts={toasts} onDismiss={dismiss} />
    </>
  )
}

function StatusCounts({
  rooms,
  selected,
  onSelect,
}: {
  rooms: RoomBoardItem[]
  selected: string
  onSelect: (status: string) => void
}) {
  const counts = groupCounts(rooms)
  const chips = [
    { value: '', label: 'Tất cả', tone: 'neutral' as const, count: rooms.length },
    ...STATUS_GROUPS.map((s) => ({ value: s, ...ROOM_STATUS_META[s], count: counts[s] })),
  ]
  return (
    <section aria-label="Thống kê trạng thái phòng" className="mb-4 flex flex-wrap items-center gap-2 text-sm">
      {chips.map((chip) => (
        <button
          key={chip.value}
          type="button"
          aria-pressed={selected === chip.value}
          onClick={() => onSelect(chip.value)}
          className={`num inline-flex items-center gap-1.5 rounded-md px-2 py-1 text-xs ring-1 ring-inset ${TONE_CLASS[chip.tone]} ${
            selected === chip.value ? 'outline-2 outline-offset-1 outline-accent' : ''
          }`}
        >
          {chip.label}
          <span className="font-semibold">{chip.count}</span>
        </button>
      ))}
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

function RoomTile({
  item,
  busyKey,
  disabled,
  onAction,
}: {
  item: RoomBoardItem
  busyKey: string | null
  disabled: boolean
  onAction: (item: RoomBoardItem, action: RoomAction) => void
}) {
  const { room, availableActions } = item

  return (
    <li className="relative flex flex-col overflow-hidden rounded-lg border border-line bg-surface">
      <span className={`absolute inset-y-0 left-0 w-1 ${TONE_STRIP[ROOM_STATUS_META[room.status].tone]}`} aria-hidden />
      <div className="px-4 pt-3.5 pb-3 pl-5">
        <div className="flex items-baseline justify-between gap-3">
          <span className="num text-xl font-semibold tracking-tight">{room.roomCode}</span>
          <span className="num shrink-0 text-xs text-muted" title="Số lượt quay vòng phòng">
            Turnover <span className="font-semibold text-ink">{room.turnoverNo}</span>
          </span>
        </div>
        <p className="mt-0.5 text-xs text-muted">
          {room.roomTypeName || room.roomTypeCode} · {room.floorName || `Tầng ${room.floor}`} · {room.capacity} khách ·{' '}
          {room.branchName || room.branchCode}
        </p>
        <div className="mt-2 flex flex-wrap items-center gap-1.5">
          <RoomStatusBadge status={room.status} />
          {room.secondaryReadiness && (
            <Badge tone={readinessMeta(room.secondaryReadiness).tone}>
              {readinessMeta(room.secondaryReadiness).label}
            </Badge>
          )}
        </div>
      </div>

      <div className="mt-auto flex flex-wrap gap-1.5 border-t border-line px-4 py-3 pl-5">
        {availableActions.length === 0 ? (
          <span className="text-xs text-subtle">Không có thao tác khả dụng ở trạng thái này.</span>
        ) : (
          availableActions.map((action) => {
            const meta = ACTION_META[action]
            const Icon = meta.icon
            return (
              <Button
                key={action}
                size="sm"
                variant={meta.primary ? 'primary' : 'secondary'}
                icon={<Icon className="size-3.5" aria-hidden />}
                loading={busyKey === `${room.hotelOpsRoomId}:${action}`}
                disabled={disabled || busyKey !== null}
                onClick={() => onAction(item, action)}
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
