import axios, { AxiosError } from 'axios'

// ---- Kiểu dữ liệu khớp contract API Simulator (enum serialize dạng chuỗi) ----

export type RoomStatus =
  | 'READY'
  | 'RESERVED'
  | 'OCCUPIED'
  | 'DIRTY'
  | 'CLEANING'
  | 'INSPECTION'
  | 'MAINTENANCE'
  | 'OUT_OF_SERVICE'
export type SourceRoomCondition =
  | 'UNUSED_CONFIRMED'
  | 'USED'
  | 'INSPECTION_REQUIRED'
  | 'MAINTENANCE_REQUIRED'
export type BookingStatus = 'RESERVED' | 'IN_HOUSE' | 'CHECKED_OUT' | 'CANCELLED'
export type BookingSource = 'RESERVATION' | 'WALK_IN'
export type BookingChannel =
  | 'WALK_UP_HOTLINE'
  | 'BOOKING_COM'
  | 'AGODA'
  | 'COMPANY'
  | 'ZALO_FACEBOOK'
  | 'OTHER'
  | 'DIRECT_WALK_IN'
export type AvailabilityMode = 'RESERVATION' | 'WALK_IN'
export type StatusSource = 'SEED' | 'SIMULATOR' | 'HOTELOPS' | 'SIMULATED'
export type DeliveryStatus = 'PENDING' | 'ACKNOWLEDGED' | 'FAILED' | 'RECEIVED' | 'REJECTED'
export type EventDirection = 'OUTBOUND' | 'INBOUND'
export type IntegrationMode = 'STANDALONE' | 'INTEGRATED'
export type RoomAction = 'RESERVE' | 'CHECK_IN' | 'CHECK_OUT' | 'WALK_IN' | 'MOVE' | 'CANCEL'
export type BookingEventType =
  | 'RESERVATION'
  | 'CHECK_IN'
  | 'CHECK_OUT'
  | 'ROOM_MOVE'
  | 'CANCELLATION'
  | 'ROOM_STATUS'

export const ROOM_STATUSES: RoomStatus[] = [
  'READY',
  'RESERVED',
  'OCCUPIED',
  'DIRTY',
  'CLEANING',
  'INSPECTION',
  'MAINTENANCE',
  'OUT_OF_SERVICE',
]
export const SOURCE_ROOM_CONDITIONS: SourceRoomCondition[] = [
  'INSPECTION_REQUIRED',
  'UNUSED_CONFIRMED',
  'USED',
  'MAINTENANCE_REQUIRED',
]
/** Kênh chọn được ở popup Reservation; `DIRECT_WALK_IN` chỉ dành cho Walk-in. */
export const RESERVATION_CHANNELS: BookingChannel[] = [
  'WALK_UP_HOTLINE',
  'BOOKING_COM',
  'AGODA',
  'COMPANY',
  'ZALO_FACEBOOK',
  'OTHER',
]
export const BOOKING_STATUSES: BookingStatus[] = ['RESERVED', 'IN_HOUSE', 'CHECKED_OUT', 'CANCELLED']
export const DELIVERY_STATUSES: DeliveryStatus[] = [
  'PENDING',
  'ACKNOWLEDGED',
  'FAILED',
  'RECEIVED',
  'REJECTED',
]

export interface RoomBooking {
  bookingCode: string
  guestName: string
  guestCount: number
  status: BookingStatus
  checkInDate: string
  checkOutDate: string
  source: BookingSource
}

export interface Room {
  roomId: number
  roomCode: string
  branchCode: string
  floor: number
  roomTypeCode: string
  capacity: number
  status: RoomStatus
  isBlocked: boolean
  isReadyForGuest: boolean
  turnoverNo: number
  lastStatusSource: StatusSource
  lastStatusAt: string | null
  currentBooking: RoomBooking | null
  upcomingBooking: RoomBooking | null
  availableActions: RoomAction[]
}

export interface RoomBoardCounts {
  byStatus: Partial<Record<RoomStatus, number>>
  vacantRooms: number
  readyForGuest: number
}

export interface RoomBoard {
  items: Room[]
  totalRooms: number
  counts: RoomBoardCounts
}

export interface RoomFilter {
  search?: string
  branchCode?: string
  floor?: number
  roomTypeCode?: string
  status?: RoomStatus
}

export interface BookingListItem {
  bookingId: number
  bookingCode: string
  guestName: string
  guestCount: number
  checkInDate: string
  checkOutDate: string
  status: BookingStatus
  source: BookingSource
  note: string | null
  createdAt: string
  updatedAt: string
  room: { roomId: number; roomCode: string; branchCode: string; floor: number; roomTypeCode: string }
}

export interface BookingList {
  items: BookingListItem[]
  total: number
}

export interface BookingEvent {
  eventId: string
  eventType: BookingEventType
  direction: EventDirection
  status: DeliveryStatus
  attempts: number
  createdAt: string
  lastAttemptAt: string | null
  lastError: string | null
}

export interface BookingDetail {
  booking: BookingListItem
  events: BookingEvent[]
  information: BookingInformation
  roomMoves: {
    fromRoomId: number
    fromRoomCode: string | null
    toRoomId: number
    toRoomCode: string | null
    movedAt: string
    sourceRoomCondition: SourceRoomCondition | null
    sourceStatusAfter: RoomStatus | null
    reason: string | null
  }[]
}

/** Thông tin khách và tài chính mô phỏng; booking tạo trước v3.0.0 có nhiều trường null. */
export interface BookingInformation {
  guestPhone: string | null
  guestEmail: string | null
  guestIdMasked: string | null
  hasGuestId: boolean
  bookingChannel: BookingChannel | null
  otaReference: string | null
  adultCount: number
  childCount: number
  expectedArrivalTime: string | null
  expectedDepartureTime: string | null
  nightlyRate: number | null
  nights: number
  expectedTotal: number | null
  depositAmount: number | null
  actualCheckInAt: string | null
}

/** Kết quả chung của lệnh tạo/thao tác booking, gồm trạng thái gửi HotelOps. */
export interface BookingCommandResult {
  bookingCode: string
  roomCode: string
  status: BookingStatus
  roomStatus: RoomStatus
  turnoverNo: number
  outboundEventId: string | null
  outboundStatus: DeliveryStatus | null
  outboundError: string | null
  idempotent?: boolean
}

/** Trường thông tin khách/đặt phòng gửi kèm; backend tự tính đơn giá, số đêm, tổng tiền. */
export interface BookingExtrasInput {
  branchCode?: string
  roomTypeCode?: string
  guestPhone?: string
  guestEmail?: string
  guestIdNumber?: string
  bookingChannel?: BookingChannel
  otaReference?: string
  adultCount: number
  childCount: number
  expectedDepartureTime?: string
  depositAmount?: number
}

export interface ReservationInput extends BookingExtrasInput {
  roomCode: string
  guestName: string
  checkInDate: string
  checkOutDate: string
  expectedArrivalTime?: string
  note?: string
}

export type WalkInInput = Omit<ReservationInput, 'checkInDate' | 'expectedArrivalTime'>

export interface CheckInSupplementInput {
  guestIdNumber?: string
  guestPhone?: string
}

export interface RoomCatalog {
  branches: string[]
  roomTypes: { roomTypeCode: string; maxCapacity: number }[]
  rooms: { roomId: number; roomCode: string; branchCode: string; floor: number; roomTypeCode: string; capacity: number }[]
}

export interface AvailableRoom {
  roomId: number
  roomCode: string
  branchCode: string
  floor: number
  roomTypeCode: string
  capacity: number
  status: RoomStatus
  nightlyRate: number
  nights: number
  expectedTotal: number
}

export interface RoomAvailability {
  mode: AvailabilityMode
  checkInDate: string
  checkOutDate: string
  nights: number
  rooms: AvailableRoom[]
}

export interface AvailabilityQuery {
  branchCode?: string
  roomTypeCode?: string
  checkInDate?: string
  checkOutDate: string
  guestCount?: number
  mode: AvailabilityMode
}

export interface RoomMoveInput {
  targetRoomCode: string
  sourceRoomCondition: SourceRoomCondition
  unusedConfirmed: boolean
  reason?: string
}

export interface IntegrationEvent {
  eventId: string
  eventType: BookingEventType
  direction: EventDirection
  source: StatusSource
  roomCode: string | null
  turnoverNo: number | null
  occurredAt: string
  status: DeliveryStatus
  attempts: number
  lastAttemptAt: string | null
  lastError: string | null
  canRetry: boolean
}

export interface IntegrationEventList {
  items: IntegrationEvent[]
  total: number
}

export type FieldClass = 'VERIFIED_FROM_REPORT' | 'SIMULATOR_PROPOSED' | 'NEW_INTEGRATION_CONTRACT'

export interface IntegrationEventDetail {
  event: IntegrationEvent
  payload: unknown
  fieldClassification: Record<string, FieldClass>
}

export interface IntegrationSetting {
  mode: IntegrationMode
  hotelOpsBaseUrl: string
  apiKeyRef: string
  apiKeyConfigured: boolean
  updatedAt: string
}

export interface ResetScope {
  bookings: number
  bookingEvents: number
  roomMoveHistories: number
  inboundReceipts: number
  preservedHotelOpsRoomCodes: string[]
}

export interface SimulatedRoomStatus {
  eventId: string
  roomCode: string
  roomStatus: RoomStatus
  turnoverNo: number
}

// ---- Lỗi chuẩn ENG-02: {error_code, message, request_id, timestamp} ----

const ERROR_TITLES: Record<string, string> = {
  VALIDATION_ERROR: 'Dữ liệu không hợp lệ',
  GUEST_ID_REQUIRED: 'Cần số CCCD/hộ chiếu',
  ROOM_RATE_NOT_CONFIGURED: 'Loại phòng chưa có đơn giá',
  INVALID_DATE_RANGE: 'Khoảng ngày không hợp lệ',
  GUEST_COUNT_EXCEEDS_CAPACITY: 'Số khách vượt sức chứa phòng',
  BOOKING_OVERLAP: 'Phòng đã có booking trùng thời gian',
  BOOKING_NOT_FOUND: 'Không tìm thấy booking',
  BOOKING_STATUS_INVALID: 'Trạng thái booking không cho phép thao tác này',
  ROOM_NOT_FOUND: 'Không tìm thấy phòng',
  ROOM_NOT_READY: 'Phòng chưa sẵn sàng',
  ROOM_BLOCKED: 'Phòng đang bị khóa',
  READY_CONDITION_NOT_MET: 'Chưa đủ điều kiện READY',
  STALE_TURNOVER: 'Turnover đã cũ',
  DUPLICATE_EVENT: 'Sự kiện trùng lặp',
  DELIVERY_STATE_INVALID: 'Trạng thái gửi không cho phép thao tác này',
  UNAUTHORIZED: 'Không có quyền truy cập',
  HOTELOPS_UNREACHABLE: 'Không kết nối được HotelOps',
  HOTELOPS_REJECTED: 'HotelOps từ chối yêu cầu',
  RESET_CONFIRMATION_REQUIRED: 'Cần xác nhận reset',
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
  timeout: 20_000,
  headers: { 'Content-Type': 'application/json' },
})

http.interceptors.response.use(
  (response) => response,
  (error: unknown) => Promise.reject(toApiError(error)),
)

const clean = <T extends object>(params: T) =>
  Object.fromEntries(Object.entries(params).filter(([, v]) => v !== undefined && v !== '')) as Partial<T>

const data = <T>(promise: Promise<{ data: T }>) => promise.then((r) => r.data)

export const api = {
  rooms: (filter: RoomFilter = {}) => data<RoomBoard>(http.get('/api/rooms', { params: clean(filter) })),
  getRoomCatalog: () => data<RoomCatalog>(http.get('/api/rooms/catalog')),
  getAvailableRooms: (query: AvailabilityQuery) =>
    data<RoomAvailability>(http.get('/api/rooms/availability', { params: clean(query) })),

  bookings: (filter: { status?: BookingStatus; search?: string; roomCode?: string } = {}) =>
    data<BookingList>(http.get('/api/bookings', { params: clean(filter) })),
  booking: (code: string) => data<BookingDetail>(http.get(`/api/bookings/${encodeURIComponent(code)}`)),
  createReservation: (input: ReservationInput) =>
    data<BookingCommandResult>(http.post('/api/bookings', input)),
  walkIn: (input: WalkInInput) => data<BookingCommandResult>(http.post('/api/bookings/walk-in', input)),
  checkIn: (code: string, supplement?: CheckInSupplementInput) =>
    data<BookingCommandResult>(
      http.post(`/api/bookings/${encodeURIComponent(code)}/check-in`, supplement ? clean(supplement) : undefined),
    ),
  checkOut: (code: string) =>
    data<BookingCommandResult>(http.post(`/api/bookings/${encodeURIComponent(code)}/check-out`)),
  cancel: (code: string) =>
    data<BookingCommandResult>(http.post(`/api/bookings/${encodeURIComponent(code)}/cancel`)),
  moveRoom: (code: string, input: RoomMoveInput) =>
    data<BookingCommandResult>(http.post(`/api/bookings/${encodeURIComponent(code)}/room-move`, input)),

  events: (filter: { direction?: EventDirection; status?: DeliveryStatus } = {}) =>
    data<IntegrationEventList>(http.get('/api/integration/events', { params: clean(filter) })),
  event: (eventId: string, direction?: EventDirection) =>
    data<IntegrationEventDetail>(
      http.get(`/api/integration/events/${encodeURIComponent(eventId)}`, { params: clean({ direction }) }),
    ),
  retryEvent: (eventId: string) =>
    data<{ eventId: string; status: DeliveryStatus; lastError: string | null }>(
      http.post(`/api/integration/events/${encodeURIComponent(eventId)}/retry`),
    ),

  mode: () => data<IntegrationSetting>(http.get('/api/simulation/mode')),
  updateMode: (mode: IntegrationMode, hotelOpsBaseUrl: string) =>
    data<IntegrationSetting>(http.put('/api/simulation/mode', { mode, hotelOpsBaseUrl })),
  simulateRoomStatus: (roomCode: string, roomStatus: RoomStatus, maintenanceResolved = false) =>
    data<SimulatedRoomStatus>(
      http.post('/api/simulation/room-status', { roomCode, roomStatus, maintenanceResolved }),
    ),
  resetPreview: () => data<ResetScope>(http.get('/api/simulation/reset')),
  reset: () => data<ResetScope>(http.post('/api/simulation/reset', { confirm: true })),
}
