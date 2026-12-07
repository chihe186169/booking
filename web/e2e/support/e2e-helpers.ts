import { execFileSync } from 'node:child_process'
import type { APIRequestContext, Page } from '@playwright/test'

/**
 * Tiện ích E2E dùng chung. E2E chỉ chạy trên API cổng 5230 → database cô lập `BookingSimulatorDB_Test_*`
 * do runner đặt trong `E2E_ISOLATED_DB`; không có fallback sang `BookingSimulatorDB` và không có API key HotelOps.
 * Dữ liệu khách là dữ liệu giả; không in số giấy tờ/điện thoại ra log.
 */

export interface RoomSummary {
  roomCode: string
  status: string
  isBlocked: boolean
  turnoverNo: number
  availableActions: string[]
  upcomingBooking: unknown
  currentBooking: unknown
}

export const FAKE_PHONE = '0901234567'
export const FAKE_ID = 'AB123456'

const SQL_SERVER = process.env.E2E_SQL_SERVER ?? 'localhost,1433'
const TEST_DB_PREFIX = 'BookingSimulatorDB_Test_'

/** Ngày theo giờ Việt Nam, khớp `LocalTime.TodayLocal` của backend. */
export const isoDate = (offsetDays: number) => {
  const vn = new Date(Date.now() + 7 * 60 * 60 * 1000 + offsetDays * 24 * 60 * 60 * 1000)
  return vn.toISOString().slice(0, 10)
}

export const isolatedDb = (): string | null => {
  const db = process.env.E2E_ISOLATED_DB ?? ''
  return db.startsWith(TEST_DB_PREFIX) ? db : null
}

export async function apiAvailable(request: APIRequestContext) {
  try {
    return (await request.get('/api/rooms')).ok()
  } catch {
    return false
  }
}

/** Chạy SQL trên database cô lập; từ chối mọi database không có tiền tố test. */
export function runIsolatedSql(query: string): void {
  const db = isolatedDb()
  if (!db) throw new Error('E2E_ISOLATED_DB không phải database BookingSimulatorDB_Test_*; từ chối chạy SQL.')
  // -I: bảng Rooms có index lọc nên SQL Server từ chối ghi khi QUOTED_IDENTIFIER tắt (mặc định của sqlcmd).
  execFileSync('sqlcmd', ['-S', SQL_SERVER, '-E', '-C', '-I', '-d', db, '-b', '-Q', query], { stdio: 'pipe' })
}

export const roomTile = (page: Page, roomCode: string) =>
  page.getByRole('listitem').filter({ has: page.getByText(roomCode, { exact: true }) })

export async function roomOnApi(request: APIRequestContext, roomCode: string) {
  const board = (await (await request.get('/api/rooms')).json()) as { items: RoomSummary[] }
  return board.items.find((r) => r.roomCode === roomCode)!
}

export const BLOCKED_REASON =
  'BLOCKED: cần API Booking Simulator cổng 5230 trên database cô lập BookingSimulatorDB_Test_* (xem E2E_ISOLATED_DB).'
