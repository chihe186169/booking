import { useState } from 'react'
import { Navigate, useNavigate, useSearchParams } from 'react-router'
import { CalendarPlus, ChevronRight, RefreshCw, Search, UserRoundPlus, X } from 'lucide-react'
import { api, BOOKING_STATUSES, type BookingStatus } from '../lib/api-client'
import { useApp } from '../lib/app-context'
import { BOOKING_SOURCE_LABEL, BOOKING_STATUS_META, formatDate, formatDateTime } from '../lib/labels'
import { controlBase, labelClass } from '../lib/styles'
import { useDebounced } from '../lib/use-debounced'
import { useResource } from '../lib/use-resource'
import { PageHeader } from '../components/AppLayout'
import { BookingFormModal, type BookingFormKind } from '../components/BookingFormModal'
import { Button } from '../components/Button'
import { EmptyState, ErrorState, LoadingState } from '../components/Feedback'
import { BookingStatusBadge } from '../components/StatusBadge'

/**
 * Danh sách booking có tìm kiếm/lọc; form tạo và drawer chi tiết điều khiển bằng URL
 * để Room Board có thể mở thẳng thao tác.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-044 #REQ-045 #REQ-046 #REQ-138
 */
export function BookingsPage() {
  const { dataVersion, refreshAll } = useApp()
  const [params, setParams] = useSearchParams()
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState<BookingStatus | ''>('')
  const [roomCode, setRoomCode] = useState('')
  const debouncedSearch = useDebounced(search.trim(), 300)
  const debouncedRoom = useDebounced(roomCode.trim(), 300)

  const list = useResource(
    () =>
      api.bookings({
        search: debouncedSearch || undefined,
        status: status || undefined,
        roomCode: debouncedRoom || undefined,
      }),
    [debouncedSearch, status, debouncedRoom, dataVersion],
  )

  const formKind = (['reservation', 'walk-in'] as const).find((k) => k === params.get('new')) ?? null
  const navigate = useNavigate()
  const openBooking = (code: string) => navigate(`/bookings/${encodeURIComponent(code)}`)
  const legacy = params.get('booking')

  const update = (changes: Record<string, string | null>) => {
    setParams((prev) => {
      const next = new URLSearchParams(prev)
      for (const [key, value] of Object.entries(changes)) {
        if (value === null) next.delete(key)
        else next.set(key, value)
      }
      return next
    })
  }
  const openForm = (kind: BookingFormKind) => update({ new: kind, room: null, branch: null })

  const activeFilters = [
    search.trim() && `từ khóa “${search.trim()}”`,
    status && `trạng thái ${BOOKING_STATUS_META[status].label}`,
    roomCode.trim() && `phòng ${roomCode.trim()}`,
  ].filter(Boolean) as string[]
  const clearFilters = () => {
    setSearch('')
    setStatus('')
    setRoomCode('')
  }

  const items = list.data?.items ?? []

  // Liên kết cũ `/bookings?booking=CODE` chuyển sang trang chi tiết.
  if (legacy) {
    const action = params.get('action') === 'move' ? '?action=move' : ''
    return <Navigate to={`/bookings/${encodeURIComponent(legacy)}${action}`} replace />
  }

  return (
    <>
      <PageHeader
        title="Bookings"
        description="Đặt phòng, walk-in, nhận/trả phòng, chuyển phòng và hủy."
        actions={
          <>
            <Button icon={<RefreshCw className={`size-4 ${list.loading ? 'animate-spin' : ''}`} aria-hidden />} onClick={refreshAll}>
              Làm mới
            </Button>
            <Button icon={<UserRoundPlus className="size-4" aria-hidden />} onClick={() => openForm('walk-in')}>
              Walk-in
            </Button>
            <Button variant="primary" icon={<CalendarPlus className="size-4" aria-hidden />} onClick={() => openForm('reservation')}>
              Đặt phòng
            </Button>
          </>
        }
      />

      <section aria-label="Bộ lọc booking" className="mb-4 grid gap-3 sm:grid-cols-[minmax(0,2fr)_minmax(0,1fr)_minmax(0,1fr)]">
        <div>
          <label className={labelClass} htmlFor="booking-search">
            Tìm mã booking, tên khách
          </label>
          <div className="relative">
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-subtle" aria-hidden />
            <input id="booking-search" type="search" value={search} onChange={(e) => setSearch(e.target.value)}
              placeholder="VD: BK- hoặc Nguyễn" className={`${controlBase} w-full pl-9`} />
          </div>
        </div>
        <div>
          <label className={labelClass} htmlFor="booking-status">
            Trạng thái
          </label>
          <select id="booking-status" value={status} onChange={(e) => setStatus(e.target.value as BookingStatus | '')}
            className={`${controlBase} w-full`}>
            <option value="">Tất cả</option>
            {BOOKING_STATUSES.map((s) => (
              <option key={s} value={s}>
                {BOOKING_STATUS_META[s].label}
              </option>
            ))}
          </select>
        </div>
        <div>
          <label className={labelClass} htmlFor="booking-room">
            Phòng
          </label>
          <input id="booking-room" value={roomCode} onChange={(e) => setRoomCode(e.target.value)} placeholder="VD: 101"
            className={`${controlBase} w-full`} />
        </div>
      </section>

      <div className="mb-3 flex flex-wrap items-center justify-between gap-2 text-sm text-muted">
        <p className="num">{list.data ? `${list.data.total} booking` : ' '}</p>
        {activeFilters.length > 0 && (
          <Button size="sm" variant="ghost" icon={<X className="size-3.5" aria-hidden />} onClick={clearFilters}>
            Xóa bộ lọc
          </Button>
        )}
      </div>

      <div className="overflow-hidden rounded-lg border border-line bg-surface">
        {list.error && !list.data ? (
          <ErrorState error={list.error} onRetry={list.reload} />
        ) : !list.data ? (
          <LoadingState label="Đang tải booking…" />
        ) : items.length === 0 ? (
          <EmptyState
            title={activeFilters.length ? 'Không có booking khớp bộ lọc' : 'Chưa có booking'}
            description={
              activeFilters.length
                ? `Đang lọc: ${activeFilters.join(', ')}.`
                : 'Tạo đặt phòng trước hoặc walk-in để bắt đầu luồng tích hợp.'
            }
            action={
              activeFilters.length ? (
                <Button size="sm" onClick={clearFilters}>Xóa bộ lọc</Button>
              ) : (
                <Button size="sm" variant="primary" onClick={() => openForm('reservation')}>Đặt phòng</Button>
              )
            }
          />
        ) : (
          <div className="relative overflow-x-auto">
            <table className="w-full min-w-[720px] text-sm" aria-busy={list.loading}>
              <thead className="bg-canvas text-left text-xs text-muted">
                <tr>
                  <th scope="col" className="px-4 py-2.5 font-medium">Booking</th>
                  <th scope="col" className="px-4 py-2.5 font-medium">Khách</th>
                  <th scope="col" className="px-4 py-2.5 font-medium">Phòng</th>
                  <th scope="col" className="px-4 py-2.5 font-medium">Lưu trú</th>
                  <th scope="col" className="px-4 py-2.5 font-medium">Trạng thái</th>
                  <th scope="col" className="px-4 py-2.5 font-medium">Cập nhật</th>
                  <th scope="col" className="w-10 px-2 py-2.5"><span className="sr-only">Mở</span></th>
                </tr>
              </thead>
              <tbody className="divide-y divide-line">
                {items.map((b) => (
                  <tr key={b.bookingId} className="hover:bg-canvas">
                    <td className="px-4 py-3">
                      <button type="button" className="font-mono font-medium text-accent-hover hover:underline"
                        onClick={() => openBooking(b.bookingCode)}>
                        {b.bookingCode}
                      </button>
                      <p className="text-xs text-muted">{BOOKING_SOURCE_LABEL[b.source]}</p>
                    </td>
                    <td className="px-4 py-3">
                      <p className="font-medium">{b.guestName}</p>
                      <p className="num text-xs text-muted">{b.guestCount} khách</p>
                    </td>
                    <td className="num px-4 py-3">
                      <span className="font-medium">{b.room.roomCode}</span>
                      <p className="text-xs text-muted">{b.room.roomTypeName || b.room.roomTypeCode} · {b.room.branchName || b.room.branchCode}</p>
                    </td>
                    <td className="num px-4 py-3 whitespace-nowrap">
                      {formatDate(b.checkInDate)} → {formatDate(b.checkOutDate)}
                    </td>
                    <td className="px-4 py-3"><BookingStatusBadge status={b.status} /></td>
                    <td className="num px-4 py-3 text-xs whitespace-nowrap text-muted">{formatDateTime(b.updatedAt)}</td>
                    <td className="px-2 py-3">
                      <button type="button" aria-label={`Xem ${b.bookingCode}`}
                        className="grid size-8 place-items-center rounded-md text-subtle hover:bg-sunken hover:text-ink pointer-coarse:size-11"
                        onClick={() => openBooking(b.bookingCode)}>
                        <ChevronRight className="size-4" aria-hidden />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <BookingFormModal
        kind={formKind}
        initialRoom={params.get('room') ?? ''}
        initialBranch={params.get('branch') ?? ''}
        onClose={() => update({ new: null, room: null, branch: null })}
        onCreated={(code) => openBooking(code)}
      />
    </>
  )
}
