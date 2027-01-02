import type { RoomStatus, SyncStatus } from './api-client'

/** Màu trạng thái chỉ dùng cho badge và dải màu; nền vẫn trung tính. */
export type Tone = 'neutral' | 'success' | 'warn' | 'danger' | 'info' | 'violet'

export const TONE_CLASS: Record<Tone, string> = {
  neutral: 'bg-sunken text-muted ring-line-strong',
  success: 'bg-success-soft text-success ring-success/30',
  warn: 'bg-warn-soft text-warn ring-warn/35',
  danger: 'bg-danger-soft text-danger ring-danger/30',
  info: 'bg-sky-50 text-sky-800 ring-sky-700/25',
  violet: 'bg-[#e1cbff] text-[#502384] ring-[#502384]/30',
}

export const TONE_STRIP: Record<Tone, string> = {
  neutral: 'bg-line-strong',
  success: 'bg-success',
  warn: 'bg-warn',
  danger: 'bg-danger',
  info: 'bg-sky-600',
  violet: 'bg-[#502384]',
}

/** Tên và màu theo màn "Tình trạng phòng" của HotelOps. */
export const ROOM_STATUS_META: Record<RoomStatus, { label: string; tone: Tone }> = {
  READY: { label: 'Sẵn sàng', tone: 'success' },
  RESERVED: { label: 'Đã đặt', tone: 'violet' },
  OCCUPIED: { label: 'Có khách', tone: 'info' },
  NEEDS_CLEANING: { label: 'Cần dọn dẹp', tone: 'warn' },
  MAINTENANCE: { label: 'Bảo trì', tone: 'danger' },
  OUT_OF_SERVICE: { label: 'Ngưng sử dụng', tone: 'neutral' },
}

/** Trạng thái đồng bộ của một yêu cầu với HotelOps; APPLIED không hiện vì bảng phòng đã phản ánh. */
export const SYNC_STATUS_META: Record<SyncStatus, { label: string; tone: Tone }> = {
  PENDING_SYNC: { label: 'Chờ HotelOps đồng bộ', tone: 'warn' },
  APPLIED: { label: 'HotelOps đã áp dụng', tone: 'success' },
  REJECTED: { label: 'HotelOps từ chối', tone: 'danger' },
}

/** Lý do từ chối HotelOps hay gửi về; mã lạ hiện nguyên văn. */
const REJECTION_REASONS: Record<string, string> = {
  STALE_ROW_VERSION: 'Phòng vừa thay đổi trên HotelOps, hãy thử lại.',
  TRANSACTION_RETRY_REQUIRED: 'Phòng vừa thay đổi trên HotelOps, hãy thử lại.',
  ROOM_NOT_FOUND: 'HotelOps không tìm thấy phòng.',
  ROOM_NOT_READY: 'Phòng chưa sẵn sàng.',
  ROOM_NOT_RESERVED: 'Phòng chưa được giữ.',
  BRANCH_INACTIVE: 'Chi nhánh đã ngừng hoạt động.',
  ROOM_INACTIVE: 'Phòng đã ngừng hoạt động.',
}

export const rejectionReason = (code: string | null, message: string | null) =>
  message?.trim() || (code ? (REJECTION_REASONS[code] ?? code) : 'Không rõ lý do.')

/** Nhãn thứ hai của phòng đã đặt hoặc có khách: tên và màu theo huy hiệu của HotelOps. */
const READINESS_META: Record<string, { label: string; tone: Tone }> = {
  PENDING_CLEANING: { label: 'Chờ dọn phòng', tone: 'neutral' },
  CLEANING_IN_PROGRESS: { label: 'Đang dọn phòng', tone: 'neutral' },
  PENDING_INSPECTION: { label: 'Chờ kiểm tra', tone: 'warn' },
  REWORK_REQUIRED: { label: 'Cần làm lại', tone: 'danger' },
  BLOCKED: { label: 'Bảo trì', tone: 'danger' },
  INACTIVE: { label: 'Ngưng sử dụng', tone: 'neutral' },
}

/** @ears .sdd/features/booking-simulator/SPEC.md#REQ-204 */
export const readinessMeta = (code: string) => READINESS_META[code] ?? { label: code, tone: 'neutral' as const }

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
