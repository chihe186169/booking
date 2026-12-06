import type { ApiError, BookingInformation } from './api-client'

/** Ô còn thiếu khi nhận phòng: số giấy tờ và/hoặc số điện thoại. */
export interface MissingCheckInInfo {
  guestId: boolean
  guestPhone: boolean
}

export type CheckInDecision = { kind: 'DIRECT' } | { kind: 'ASK'; missing: MissingCheckInInfo }

/** Ô còn thiếu theo thông tin booking đã biết (REQ-131): chưa có giấy tờ hoặc chưa có số điện thoại. */
export function missingFromInfo(info: Pick<BookingInformation, 'hasGuestId' | 'guestPhone'>): MissingCheckInInfo {
  return { guestId: !info.hasGuestId, guestPhone: !(info.guestPhone ?? '').trim() }
}

/** Đủ thông tin thì nhận phòng ngay; thiếu thì hỏi bổ sung đúng ô còn thiếu. */
export function decideCheckIn(info: Pick<BookingInformation, 'hasGuestId' | 'guestPhone'>): CheckInDecision {
  const missing = missingFromInfo(info)
  return missing.guestId || missing.guestPhone ? { kind: 'ASK', missing } : { kind: 'DIRECT' }
}

/**
 * Lỗi backend cho biết còn thiếu ô nào: GUEST_ID_REQUIRED → giấy tờ; VALIDATION_ERROR nêu guestPhone → điện thoại.
 * Trả null nếu lỗi không liên quan tới thông tin bổ sung.
 */
export function missingFromError(error: Pick<ApiError, 'code' | 'message'>): MissingCheckInInfo | null {
  if (error.code === 'GUEST_ID_REQUIRED') return { guestId: true, guestPhone: false }
  if (error.code === 'VALIDATION_ERROR' && /guestPhone/.test(error.message)) {
    return { guestId: false, guestPhone: true }
  }
  return null
}
