import type { BookingChannel } from './api-client'

/** Quy tắc kiểm tra khớp backend `BookingInputValidator`; hàm thuần, dùng chung Reservation, Walk-in và hộp thoại giấy tờ. */

export const MAX_NAME_LENGTH = 120
export const MAX_EMAIL_LENGTH = 254
export const MAX_NOTE_LENGTH = 500
export const MAX_OTA_LENGTH = 50
export const MAX_PHONE_LENGTH = 20
export const DEFAULT_ARRIVAL_TIME = '14:00'
export const DEFAULT_DEPARTURE_TIME = '12:00'

export const OTA_CHANNELS: readonly BookingChannel[] = ['BOOKING_COM', 'AGODA']

const PHONE_CHARS = /^[0-9+\-.() ]+$/
const EMAIL_SHAPE = /^[^@\s]+@[^@\s]+\.[^@\s]+$/
const ID_SHAPE = /^[A-Za-z0-9]{6,30}$/
const TIME_SHAPE = /^([01]\d|2[0-3]):[0-5]\d$/

export type BookingFormMode = 'RESERVATION' | 'WALK_IN'

export type BookingFormField =
  | 'guestName'
  | 'guestPhone'
  | 'guestEmail'
  | 'guestIdNumber'
  | 'bookingChannel'
  | 'otaReference'
  | 'adultCount'
  | 'childCount'
  | 'checkInDate'
  | 'checkOutDate'
  | 'expectedArrivalTime'
  | 'expectedDepartureTime'
  | 'roomCode'
  | 'depositAmount'
  | 'note'

export type FieldErrors = Partial<Record<BookingFormField, string>>

export interface BookingFormValues {
  guestName: string
  guestPhone: string
  guestEmail: string
  guestIdNumber: string
  bookingChannel: BookingChannel
  otaReference: string
  adultCount: number
  childCount: number
  checkInDate: string
  checkOutDate: string
  expectedArrivalTime: string
  expectedDepartureTime: string
  roomCode: string
  depositAmount: number | null
  note: string
}

/** Cắt khoảng trắng hai đầu; chuỗi rỗng sau khi cắt là `null`. */
export const trimToNull = (value: string | null | undefined): string | null => {
  const trimmed = value?.trim() ?? ''
  return trimmed === '' ? null : trimmed
}

export const validateGuestName = (raw: string): string | null => {
  const name = trimToNull(raw)
  return name === null || name.length > MAX_NAME_LENGTH ? 'Họ tên bắt buộc, 1..120 ký tự.' : null
}

export const validatePhone = (raw: string): string | null => {
  const phone = trimToNull(raw)
  const digits = phone?.replace(/\D/g, '').length ?? 0
  if (phone === null || phone.length > MAX_PHONE_LENGTH || !PHONE_CHARS.test(phone) || digits < 7 || digits > 15) {
    return 'Số điện thoại bắt buộc, 7..15 chữ số, tối đa 20 ký tự.'
  }
  return null
}

export const validateEmail = (raw: string): string | null => {
  const email = trimToNull(raw)
  if (email === null) return null
  return email.length > MAX_EMAIL_LENGTH || !EMAIL_SHAPE.test(email)
    ? 'Email tối đa 254 ký tự, đúng định dạng email.'
    : null
}

export const validateGuestId = (raw: string): string | null => {
  const id = trimToNull(raw)
  return id === null || !ID_SHAPE.test(id) ? 'Giấy tờ gồm 6..30 ký tự chữ và số.' : null
}

export const validateTime = (raw: string): string | null => {
  const text = trimToNull(raw)
  if (text === null) return null
  return TIME_SHAPE.test(text) ? null : 'Giờ theo định dạng HH:mm (00:00..23:59).'
}

export const isOtaChannel = (channel: BookingChannel) => OTA_CHANNELS.includes(channel)

export const validateOtaReference = (raw: string, channel: BookingChannel): string | null => {
  const ota = trimToNull(raw)
  if (ota === null) return null
  return ota.length > MAX_OTA_LENGTH || !isOtaChannel(channel)
    ? 'Mã OTA chỉ cho kênh Booking.com/Agoda, tối đa 50 ký tự.'
    : null
}

export const validateDeposit = (deposit: number | null, expectedTotal: number | null): string | null => {
  if (deposit === null) return null
  if (!Number.isFinite(deposit) || deposit < 0) return 'Tiền cọc không được âm.'
  if (expectedTotal !== null && deposit > expectedTotal) return 'Tiền cọc không vượt tổng dự kiến.'
  return null
}

/** Số khách khớp backend: người lớn ≥ 1, trẻ em ≥ 0, tổng không vượt sức chứa phòng (nếu đã chọn phòng). */
export const validateGuestCounts = (
  adults: number,
  children: number,
  capacity: number | null,
): Pick<FieldErrors, 'adultCount' | 'childCount'> => {
  const errors: Pick<FieldErrors, 'adultCount' | 'childCount'> = {}
  if (!Number.isInteger(adults) || adults < 1) errors.adultCount = 'Số người lớn phải từ 1 trở lên.'
  if (!Number.isInteger(children) || children < 0) errors.childCount = 'Số trẻ em không được âm.'
  if (!errors.adultCount && !errors.childCount && capacity !== null && adults + children > capacity) {
    errors.adultCount = `Tổng số khách vượt sức chứa phòng (${capacity}).`
  }
  return errors
}

/** Kiểm tra toàn bộ form booking; trả về lỗi theo từng trường, rỗng nếu hợp lệ. */
export function validateBookingForm(
  values: BookingFormValues,
  mode: BookingFormMode,
  context: { today: string; capacity: number | null; expectedTotal: number | null },
): FieldErrors {
  const errors: FieldErrors = {}
  const set = (field: BookingFormField, message: string | null) => {
    if (message) errors[field] = message
  }

  set('guestName', validateGuestName(values.guestName))
  set('guestPhone', validatePhone(values.guestPhone))
  set('guestEmail', validateEmail(values.guestEmail))

  if (mode === 'WALK_IN') {
    set('guestIdNumber', trimToNull(values.guestIdNumber) === null ? 'Walk-in bắt buộc nhập CCCD/hộ chiếu.' : validateGuestId(values.guestIdNumber))
  } else if (trimToNull(values.guestIdNumber) !== null) {
    set('guestIdNumber', validateGuestId(values.guestIdNumber))
  }

  set('otaReference', validateOtaReference(values.otaReference, values.bookingChannel))
  Object.assign(errors, validateGuestCounts(values.adultCount, values.childCount, context.capacity))

  if (!values.roomCode) errors.roomCode = 'Chọn phòng.'

  const checkIn = mode === 'WALK_IN' ? context.today : values.checkInDate
  if (!checkIn) errors.checkInDate = 'Chọn ngày nhận phòng.'
  else if (mode === 'RESERVATION' && checkIn < context.today) errors.checkInDate = 'Ngày nhận không được ở quá khứ.'
  if (!values.checkOutDate) errors.checkOutDate = 'Chọn ngày trả phòng.'
  else if (checkIn && values.checkOutDate <= checkIn) errors.checkOutDate = 'Ngày trả phải sau ngày nhận.'

  if (mode === 'RESERVATION') set('expectedArrivalTime', validateTime(values.expectedArrivalTime))
  set('expectedDepartureTime', validateTime(values.expectedDepartureTime))
  set('depositAmount', validateDeposit(values.depositAmount, context.expectedTotal))

  if (values.note.trim().length > MAX_NOTE_LENGTH) errors.note = 'Ghi chú tối đa 500 ký tự.'
  return errors
}

/** Hộp thoại bổ sung khi nhận phòng: chỉ kiểm tra ô còn thiếu. */
export function validateCheckInSupplement(
  input: { guestIdNumber: string; guestPhone: string },
  missing: { guestId: boolean; guestPhone: boolean },
): FieldErrors {
  const errors: FieldErrors = {}
  if (missing.guestId) {
    const message = validateGuestId(input.guestIdNumber)
    if (message) errors.guestIdNumber = message
  }
  if (missing.guestPhone) {
    const message = validatePhone(input.guestPhone)
    if (message) errors.guestPhone = message
  }
  return errors
}
