import type { BookingCommandResult } from './api-client'
import type { ToastTone } from './app-context'
import { BOOKING_STATUS_META, ROOM_STATUS_META } from './labels'

/**
 * Tóm tắt kết quả lệnh booking cho toast, gồm trạng thái gửi HotelOps thật.
 * Gửi lỗi không làm lệnh cục bộ thất bại nhưng phải hiển thị rõ, không che thành công giả.
 */
export function describeCommandResult(
  action: string,
  result: BookingCommandResult,
): { tone: ToastTone; title: string; detail: string } {
  const state = `${result.bookingCode} · ${BOOKING_STATUS_META[result.status].label} · phòng ${result.roomCode} ${
    ROOM_STATUS_META[result.roomStatus].label.toLowerCase()
  }`
  if (result.idempotent) {
    return { tone: 'info', title: `${action}: đã thực hiện trước đó`, detail: state }
  }
  switch (result.outboundStatus) {
    case 'FAILED':
      return {
        tone: 'error',
        title: `${action} thành công, gửi HotelOps lỗi`,
        detail: `${state}. ${result.outboundError ?? ''} Có thể gửi lại ở Integration Data.`.trim(),
      }
    case 'ACKNOWLEDGED':
      return { tone: 'success', title: `${action} thành công`, detail: `${state}. HotelOps đã nhận sự kiện.` }
    case 'PENDING':
      return { tone: 'success', title: `${action} thành công`, detail: `${state}. Sự kiện chờ gửi (chạy độc lập).` }
    default:
      return { tone: 'success', title: `${action} thành công`, detail: state }
  }
}
