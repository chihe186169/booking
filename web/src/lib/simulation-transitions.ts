import type { RoomStatus } from './api-client'

/**
 * Bảng chuyển trạng thái mô phỏng SPEC §5.5 (khớp backend); OCCUPIED và OUT_OF_SERVICE không mô phỏng được.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-108 #REQ-114 #REQ-115
 */
export const SIMULATION_TRANSITIONS: Partial<Record<RoomStatus, RoomStatus[]>> = {
  DIRTY: ['CLEANING', 'INSPECTION', 'READY', 'MAINTENANCE'],
  CLEANING: ['CLEANING', 'INSPECTION', 'READY', 'MAINTENANCE'],
  INSPECTION: ['CLEANING', 'INSPECTION', 'READY', 'DIRTY', 'MAINTENANCE'],
  MAINTENANCE: ['DIRTY', 'CLEANING', 'INSPECTION', 'READY', 'OUT_OF_SERVICE'],
  READY: ['MAINTENANCE'],
  RESERVED: ['MAINTENANCE'],
}

/** MAINTENANCE → READY cần xác nhận đã xử lý xong bảo trì. */
export const needsMaintenanceResolved = (from: RoomStatus | undefined, to: RoomStatus | '') =>
  from === 'MAINTENANCE' && to === 'READY'
