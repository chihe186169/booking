import axios, { AxiosError } from 'axios'

// ---- Kiểu dữ liệu khớp contract API Simulator (enum serialize dạng chuỗi) ----

export const ROOM_STATUSES = [
  'READY',
  'RESERVED',
  'OCCUPIED',
  'NEEDS_CLEANING',
  'MAINTENANCE',
  'OUT_OF_SERVICE',
] as const
export type RoomStatus = (typeof ROOM_STATUSES)[number]
export type RoomAction = 'RESERVE' | 'CANCEL'

export interface Room {
  hotelOpsRoomId: number
  branchCode: string
  branchName: string
  roomCode: string
  floor: number
  floorName: string
  roomTypeCode: string
  roomTypeName: string
  capacity: number
  status: RoomStatus
  isBlocked: boolean
  cleaningStatus: string | null
  secondaryReadiness: string | null
}

/** Vòng đời yêu cầu: chờ HotelOps đến lấy, rồi HotelOps báo đã áp dụng hoặc từ chối. */
export type SyncStatus = 'PENDING_SYNC' | 'APPLIED' | 'REJECTED'

export interface SyncRequest {
  requestId: string
  roomId: number
  action: RoomAction
  rowVersion: string
  status: SyncStatus
  createdAt: string
  resolvedAt: string | null
  errorCode: string | null
  message: string | null
}

export interface RoomBoardItem {
  room: Room
  rowVersion: string
  availableActions: RoomAction[]
  /** Yêu cầu đang chờ HotelOps hoặc vừa bị từ chối; null nếu phòng không có gì cần báo. */
  sync: SyncRequest | null
}

export interface RoomBoard {
  /** Lúc HotelOps đẩy danh sách phòng gần nhất sang Booking. */
  readAt: string
  /** Danh sách phòng đã cũ quá ngưỡng cho phép: bảng vẫn hiện nhưng khóa mọi thao tác. */
  stale: boolean
  rooms: RoomBoardItem[]
}

// ---- Lỗi chuẩn ENG-02: {error_code, message, request_id, timestamp} ----

const ERROR_TITLES: Record<string, string> = {
  VALIDATION_ERROR: 'Dữ liệu không hợp lệ',
  ROOMS_NOT_SYNCED: 'HotelOps chưa đẩy danh sách phòng',
  SYNC_PENDING: 'Phòng đang chờ HotelOps đồng bộ',
  INTERNAL_ERROR: 'Lỗi hệ thống Simulator',
  NETWORK_ERROR: 'Không kết nối được API Simulator',
}

export class ApiError extends Error {
  readonly code: string
  readonly title: string
  readonly requestId: string | null
  readonly httpStatus: number | null

  constructor(code: string, message: string, requestId: string | null, httpStatus: number | null) {
    super(message)
    this.name = 'ApiError'
    this.code = code
    this.title = ERROR_TITLES[code] ?? 'Yêu cầu thất bại'
    this.requestId = requestId
    this.httpStatus = httpStatus
  }
}

interface ErrorBody {
  error_code?: string
  message?: string
  request_id?: string
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error
  if (error instanceof AxiosError) {
    const body = error.response?.data as ErrorBody | undefined
    if (error.response && body?.error_code) {
      return new ApiError(
        body.error_code,
        body.message ?? '',
        body.request_id ?? null,
        error.response.status,
      )
    }
    if (!error.response || error.response.status >= 502) {
      return new ApiError(
        'NETWORK_ERROR',
        'Kiểm tra API Simulator đã chạy và địa chỉ proxy /api đúng.',
        null,
        error.response?.status ?? null,
      )
    }
    return new ApiError('INTERNAL_ERROR', error.message, null, error.response.status)
  }
  return new ApiError('INTERNAL_ERROR', error instanceof Error ? error.message : String(error), null, null)
}

// Base URL rỗng: gọi /api cùng origin, Vite dev/preview proxy tới API. Có thể đặt VITE_API_BASE_URL.
export const http = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? '',
  timeout: 25_000,
  headers: { 'Content-Type': 'application/json' },
})

http.interceptors.response.use(
  (response) => response,
  (error: unknown) => Promise.reject(toApiError(error)),
)

export const api = {
  rooms: () => http.get<RoomBoard>('/api/rooms').then((r) => r.data),
  /** Chỉ ghi nhận yêu cầu (202); HotelOps tự đến lấy và báo kết quả sau. */
  act: (roomId: number, action: RoomAction, rowVersion: string) =>
    http.post<SyncRequest>(`/api/rooms/${roomId}/actions`, { action, rowVersion }).then((r) => r.data),
}
