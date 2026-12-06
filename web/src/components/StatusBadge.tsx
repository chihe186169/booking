import type { ReactNode } from 'react'
import type { BookingStatus, DeliveryStatus, RoomStatus, StatusSource } from '../lib/api-client'
import {
  BOOKING_STATUS_META,
  DELIVERY_STATUS_META,
  ROOM_STATUS_META,
  SOURCE_META,
  TONE_CLASS,
  type Tone,
} from '../lib/labels'

export function Badge({ tone, children, title }: { tone: Tone; children: ReactNode; title?: string }) {
  return (
    <span
      title={title}
      className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-xs font-medium whitespace-nowrap ring-1 ring-inset ${TONE_CLASS[tone]}`}
    >
      {children}
    </span>
  )
}

export function RoomStatusBadge({ status }: { status: RoomStatus }) {
  const meta = ROOM_STATUS_META[status]
  return <Badge tone={meta.tone}>{meta.label}</Badge>
}

export function BookingStatusBadge({ status }: { status: BookingStatus }) {
  const meta = BOOKING_STATUS_META[status]
  return <Badge tone={meta.tone}>{meta.label}</Badge>
}

export function DeliveryStatusBadge({ status }: { status: DeliveryStatus }) {
  const meta = DELIVERY_STATUS_META[status]
  return <Badge tone={meta.tone}>{meta.label}</Badge>
}

/** Chỉ hiển thị nguồn có ý nghĩa tích hợp: SIMULATED (giả lập) và HOTELOPS (thật). */
export function SourceBadge({ source, always = false }: { source: StatusSource; always?: boolean }) {
  if (!always && source !== 'SIMULATED' && source !== 'HOTELOPS') return null
  const meta = SOURCE_META[source]
  const title =
    source === 'SIMULATED'
      ? 'Trạng thái mô phỏng, không phải phản hồi thật từ HotelOps'
      : source === 'HOTELOPS'
        ? 'Trạng thái nhận từ HotelOps'
        : undefined
  return (
    <Badge tone={meta.tone} title={title}>
      {meta.label}
    </Badge>
  )
}
