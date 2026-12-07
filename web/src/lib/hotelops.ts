import type { ApiError, HotelOpsOperation, HotelOpsOperationKind, HotelOpsOperationStatus, HotelOpsStatus } from './api-client'
import type { Tone } from './labels'

export const OPERATION_KIND_LABEL: Record<HotelOpsOperationKind, string> = {
  RESERVE: 'Giữ phòng',
  CANCEL: 'Hủy giữ phòng',
  CHECK_IN: 'Nhận phòng',
  WALK_IN: 'Walk-in',
  CHECK_OUT: 'Trả phòng',
  MOVE: 'Chuyển phòng',
  CLOSE_LOCAL: 'Đóng booking (chỉ ở Simulator)',
}

export const OPERATION_STATUS_META: Record<HotelOpsOperationStatus, { label: string; tone: Tone }> = {
  PENDING: { label: 'Chưa rõ kết quả', tone: 'warn' },
  LOCAL_PENDING: { label: 'HotelOps xong, Booking chưa lưu', tone: 'warn' },
  SUCCEEDED: { label: 'Thành công', tone: 'success' },
  FAILED: { label: 'Thất bại', tone: 'danger' },
  ABANDONED: { label: 'Đã bỏ theo dõi', tone: 'neutral' },
}

export const isUnresolved = (operation: Pick<HotelOpsOperation, 'status'>) =>
  operation.status === 'PENDING' || operation.status === 'LOCAL_PENDING'

/**
 * Cảnh báo trên Room Board ở chế độ tích hợp: vì sao đang chỉ xem và dữ liệu phòng cũ tới mức nào.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-193
 */
export function boardNotice(
  status: HotelOpsStatus | null,
  error: ApiError | null,
  formatTime: (value: string) => string,
): string | null {
  const asOf = status?.lastSuccessAt
    ? `Bảng phòng đang là dữ liệu của lần đồng bộ lúc ${formatTime(status.lastSuccessAt)}.`
    : 'Chưa đồng bộ được danh mục phòng từ HotelOps.'
  if (error) return `Không đọc được trạng thái kết nối HotelOps. ${asOf}`
  if (!status) return null
  if (!status.hasApiKey) return `Chưa cấu hình API Key tích hợp HotelOps nên không thao tác được. ${asOf}`
  if (status.lastError) return `Mất đồng bộ với HotelOps: ${status.lastError} ${asOf}`
  return null
}

/**
 * Tình trạng kết nối hiển thị cho người dùng. Chỉ báo "đã đồng bộ" khi lần đọc HotelOps gần nhất thành công.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-193
 */
export function connectionMeta(status: HotelOpsStatus | null, error: ApiError | null): { label: string; tone: Tone } {
  if (error) return { label: 'Không đọc được trạng thái HotelOps', tone: 'danger' }
  if (!status) return { label: 'Đang kiểm tra HotelOps…', tone: 'neutral' }
  if (!status.hasApiKey) return { label: 'HotelOps: chưa cấu hình API Key', tone: 'warn' }
  if (status.lastError) return { label: 'HotelOps: lỗi đồng bộ', tone: 'danger' }
  if (!status.lastSuccessAt) return { label: 'HotelOps: chưa đồng bộ', tone: 'warn' }
  return { label: 'Đã đồng bộ HotelOps', tone: 'success' }
}
