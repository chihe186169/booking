import type {
  BookingChannel,
  BookingEventType,
  BookingSource,
  BookingStatus,
  DeliveryStatus,
  RoomStatus,
  SourceRoomCondition,
  StatusSource,
} from './api-client'

/** Màu trạng thái chỉ dùng cho badge và dải màu; nền vẫn trung tính. */
export type Tone = 'neutral' | 'accent' | 'success' | 'warn' | 'danger' | 'info' | 'violet'

export const TONE_CLASS: Record<Tone, string> = {
  neutral: 'bg-sunken text-muted ring-line-strong',
  accent: 'bg-accent-soft text-accent-hover ring-accent/30',
  success: 'bg-success-soft text-success ring-success/30',
  warn: 'bg-warn-soft text-warn ring-warn/35',
  danger: 'bg-danger-soft text-danger ring-danger/30',
  info: 'bg-sky-50 text-sky-800 ring-sky-700/25',
  violet: 'bg-violet-50 text-violet-800 ring-violet-700/25',
}

export const TONE_STRIP: Record<Tone, string> = {
  neutral: 'bg-line-strong',
  accent: 'bg-accent',
  success: 'bg-success',
  warn: 'bg-warn',
  danger: 'bg-danger',
  info: 'bg-sky-600',
  violet: 'bg-violet-600',
}

export const ROOM_STATUS_META: Record<RoomStatus, { label: string; tone: Tone }> = {
  READY: { label: 'Sẵn sàng', tone: 'success' },
  RESERVED: { label: 'Đã đặt', tone: 'info' },
  OCCUPIED: { label: 'Có khách', tone: 'accent' },
  DIRTY: { label: 'Cần dọn dẹp', tone: 'danger' },
  CLEANING: { label: 'Đang dọn', tone: 'warn' },
  INSPECTION: { label: 'Chờ kiểm tra', tone: 'violet' },
  MAINTENANCE: { label: 'Đang bảo trì', tone: 'warn' },
  OUT_OF_SERVICE: { label: 'Ngưng sử dụng', tone: 'neutral' },
}

export const BOOKING_STATUS_META: Record<BookingStatus, { label: string; tone: Tone }> = {
  RESERVED: { label: 'Đã đặt', tone: 'info' },
  IN_HOUSE: { label: 'Đang lưu trú', tone: 'accent' },
  CHECKED_OUT: { label: 'Đã trả phòng', tone: 'neutral' },
  CANCELLED: { label: 'Đã hủy', tone: 'danger' },
}

export const DELIVERY_STATUS_META: Record<DeliveryStatus, { label: string; tone: Tone }> = {
  // PENDING chỉ sinh ra khi chạy độc lập; sự kiện cũ không bao giờ được gửi lại sang HotelOps.
  PENDING: { label: 'Chưa gửi (chỉ lưu tại Booking)', tone: 'warn' },
  ACKNOWLEDGED: { label: 'HotelOps đã nhận', tone: 'success' },
  FAILED: { label: 'Gửi lỗi', tone: 'danger' },
  RECEIVED: { label: 'Đã nhận', tone: 'success' },
  REJECTED: { label: 'Từ chối', tone: 'danger' },
}

export const SOURCE_META: Record<StatusSource, { label: string; tone: Tone }> = {
  SEED: { label: 'Dữ liệu mẫu', tone: 'neutral' },
  SIMULATOR: { label: 'Simulator', tone: 'neutral' },
  SIMULATED: { label: 'SIMULATED', tone: 'violet' },
  HOTELOPS: { label: 'HOTELOPS', tone: 'accent' },
}

export const SOURCE_ROOM_CONDITION_LABEL: Record<SourceRoomCondition, string> = {
  INSPECTION_REQUIRED: 'Cần kiểm tra',
  UNUSED_CONFIRMED: 'Khách chưa sử dụng phòng',
  USED: 'Khách đã sử dụng phòng',
  MAINTENANCE_REQUIRED: 'Phòng cần bảo trì',
}

export const BOOKING_SOURCE_LABEL: Record<BookingSource, string> = {
  RESERVATION: 'Đặt trước',
  WALK_IN: 'Walk-in',
}

export const BOOKING_CHANNEL_LABEL: Record<BookingChannel, string> = {
  WALK_UP_HOTLINE: 'Hotline / khách vãng lai',
  BOOKING_COM: 'Booking.com',
  AGODA: 'Agoda',
  COMPANY: 'Công ty',
  ZALO_FACEBOOK: 'Zalo / Facebook',
  OTHER: 'Khác',
  DIRECT_WALK_IN: 'Khách đến trực tiếp',
}

/** Nhãn gắn cạnh số tiền do Simulator tự tính, không phải giao dịch thật. */
export const SIMULATED_LABEL = 'mô phỏng'

/** Placeholder cho thông tin booking cũ chưa có dữ liệu. */
export const NO_INFORMATION = 'Chưa có thông tin'

const vndFormat = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0, minimumFractionDigits: 0 })

/** Số tiền VND không phần thập phân, ví dụ `1.500.000 ₫`; thiếu giá trị → `—`. */
export const formatVnd = (value: number | null | undefined) =>
  value === null || value === undefined || !Number.isFinite(value) ? '—' : `${vndFormat.format(Math.round(value))} ₫`

export const EVENT_TYPE_LABEL: Record<BookingEventType, string> = {
  RESERVATION: 'Đặt phòng',
  CHECK_IN: 'Nhận phòng',
  CHECK_OUT: 'Trả phòng',
  ROOM_MOVE: 'Chuyển phòng',
  CANCELLATION: 'Hủy booking',
  ROOM_STATUS: 'Trạng thái phòng',
}

/** Múi giờ nghiệp vụ của khách sạn; ngày giờ hiển thị không theo múi giờ trình duyệt. */
export const BUSINESS_TIME_ZONE = 'Asia/Ho_Chi_Minh'

/** @ears .sdd/features/booking-simulator/SPEC.md#NFR-011 */
const dateTimeFormat = new Intl.DateTimeFormat('vi-VN', {
  timeZone: BUSINESS_TIME_ZONE,
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
})

export const formatDateTime = (iso: string | null | undefined) =>
  iso ? dateTimeFormat.format(new Date(iso)) : '—'

/** DateOnly `yyyy-MM-dd` → `dd/MM/yyyy`, không qua múi giờ. */
export const formatDate = (value: string | null | undefined) => {
  if (!value) return '—'
  const [y, m, d] = value.split('-')
  return `${d}/${m}/${y}`
}

const businessDateFormat = new Intl.DateTimeFormat('en-CA', {
  timeZone: BUSINESS_TIME_ZONE,
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
})

/**
 * Ngày nghiệp vụ `yyyy-MM-dd` theo `Asia/Ho_Chi_Minh`.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-113
 */
export const todayIso = (now: Date = new Date()) => {
  const parts = Object.fromEntries(businessDateFormat.formatToParts(now).map((p) => [p.type, p.value]))
  return `${parts.year}-${parts.month}-${parts.day}`
}

export const addDaysIso = (iso: string, days: number) => {
  const [y, m, d] = iso.split('-').map(Number)
  const date = new Date(y, m - 1, d + days)
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}
