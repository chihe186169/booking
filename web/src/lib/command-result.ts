import type { BookingCommandResult, IntegrationMode } from './api-client'
import type { ToastTone } from './app-context'
import { BOOKING_STATUS_META, ROOM_STATUS_META } from './labels'

/**
 * Tóm tắt kết quả lệnh booking cho toast, gồm trạng thái gửi HotelOps thật.
 * Ở chế độ tích hợp, lệnh bị HotelOps từ chối trả lỗi (không tới đây); không che thành công giả:
 * chỉ báo thành công khi HotelOps đã xác nhận hoặc khi người dùng chủ động chạy độc lập.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-201
 */
export function describeCommandResult(
  action: string,
  result: BookingCommandResult,
  mode: IntegrationMode | undefined,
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
        detail: `${state}. ${result.outboundError ?? ''} Bấm trạng thái kết nối HotelOps để kiểm tra.`,
      }
    case 'ACKNOWLEDGED':
      return { tone: 'success', title: `${action} thành công`, detail: `${state}. HotelOps đã xác nhận.` }
    case 'PENDING':
      return mode === 'STANDALONE'
        ? { tone: 'success', title: `${action} thành công`, detail: `${state}. Chạy độc lập, không gửi HotelOps.` }
        : {
            tone: 'info',
            title: `${action}: mới lưu ở Booking`,
            detail: `${state}. Chưa gửi gì tới HotelOps vì thao tác này chưa đổi trạng thái phòng.`,
          }
    default:
      return { tone: 'success', title: `${action} thành công`, detail: state }
  }
}
