import type { Room, RoomBoardItem, RoomStatus } from './api-client'

export interface RoomFilter {
  search: string
  branchCode: string
  floor: string
  roomTypeCode: string
  status: string
}

/** Các nhóm lọc của HotelOps, theo đúng thứ tự. */
export const STATUS_GROUPS = ['READY', 'RESERVED', 'OCCUPIED', 'NEEDS_CLEANING', 'MAINTENANCE'] as const satisfies readonly RoomStatus[]
export type StatusGroup = (typeof STATUS_GROUPS)[number]

/** @ears .sdd/features/booking-simulator/SPEC.md#REQ-204 */
export function inGroup(room: Room, group: string): boolean {
  if (group === 'MAINTENANCE') return room.status === 'MAINTENANCE' || room.isBlocked
  if (group === 'NEEDS_CLEANING') return room.status === 'NEEDS_CLEANING' || room.status === 'OUT_OF_SERVICE'
  return room.status === group
}

export function filterRooms(items: RoomBoardItem[], filter: RoomFilter): RoomBoardItem[] {
  const search = filter.search.trim().toLowerCase()
  return items.filter(
    ({ room }) =>
      room.roomCode.toLowerCase().includes(search) &&
      (!filter.branchCode || room.branchCode === filter.branchCode) &&
      (!filter.floor || String(room.floor) === filter.floor) &&
      (!filter.roomTypeCode || room.roomTypeCode === filter.roomTypeCode) &&
      (!filter.status || inGroup(room, filter.status)),
  )
}

const roomTypeNames = new Map([
  ['standard', 'Tiêu chuẩn'],
  ['suite', 'Phòng cao cấp'],
  ['deluxe', 'Cao cấp'],
  ['superior', 'Nâng cao'],
])

export function roomTypeLabel(room: Room) {
  const name = room.roomTypeName?.trim() || room.roomTypeCode
  return roomTypeNames.get(name.toLowerCase()) ?? name
}

/** Tùy chọn bộ lọc `[giá trị, nhãn]`, lấy từ toàn bộ phòng. */
export function roomOptions(items: RoomBoardItem[]) {
  const unique = (pairs: [string, string][]) =>
    [...new Map(pairs)].sort(([a], [b]) => a.localeCompare(b, 'vi', { numeric: true }))
  return {
    branches: unique(items.map(({ room }) => [room.branchCode, room.branchName || room.branchCode])),
    floors: unique(items.map(({ room }) => [String(room.floor), room.floorName || `Tầng ${room.floor}`])),
    types: unique(items.map(({ room }) => [room.roomTypeCode, roomTypeLabel(room)])),
  }
}

export function groupCounts(items: RoomBoardItem[]) {
  return Object.fromEntries(
    STATUS_GROUPS.map((group) => [group, items.filter(({ room }) => inGroup(room, group)).length]),
  ) as Record<StatusGroup, number>
}
