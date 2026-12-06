import { describe, expect, it } from 'vitest'
import {
  validateBookingForm,
  validateCheckInSupplement,
  validateDeposit,
  validateEmail,
  validateGuestCounts,
  validateGuestId,
  validateOtaReference,
  validatePhone,
  validateTime,
  trimToNull,
  type BookingFormValues,
} from './booking-validation'

const valid = (over: Partial<BookingFormValues> = {}): BookingFormValues => ({
  guestName: 'Khach Gia',
  guestPhone: '0901234567',
  guestEmail: '',
  guestIdNumber: '',
  bookingChannel: 'WALK_UP_HOTLINE',
  otaReference: '',
  adultCount: 2,
  childCount: 0,
  checkInDate: '2026-12-10',
  checkOutDate: '2026-12-12',
  expectedArrivalTime: '14:00',
  expectedDepartureTime: '12:00',
  roomCode: 'R101',
  depositAmount: null,
  note: '',
  ...over,
})
const ctx = { today: '2026-12-06', capacity: 3, expectedTotal: 1000000 }

describe('field rules', () => {
  it('trims and treats blank as null', () => {
    expect(trimToNull('  a ')).toBe('a')
    expect(trimToNull('   ')).toBeNull()
  })

  it('phone needs 7..15 digits, allowed characters and max 20 chars', () => {
    expect(validatePhone(' 0901 234 567 ')).toBeNull()
    expect(validatePhone('+84 (90) 123-4567')).toBeNull()
    expect(validatePhone('123456')).not.toBeNull()
    expect(validatePhone('1234567890123456')).not.toBeNull()
    expect(validatePhone('09012x4567')).not.toBeNull()
    expect(validatePhone('')).not.toBeNull()
    expect(validatePhone('0'.repeat(21))).not.toBeNull()
  })

  it('email is optional but must have a valid shape and length', () => {
    expect(validateEmail('')).toBeNull()
    expect(validateEmail('a@b.vn')).toBeNull()
    expect(validateEmail('a@b')).not.toBeNull()
    expect(validateEmail(`${'a'.repeat(250)}@b.vn`)).not.toBeNull()
  })

  it('guest id is 6..30 alphanumeric characters', () => {
    expect(validateGuestId('ab12cd')).toBeNull()
    expect(validateGuestId('ab12c')).not.toBeNull()
    expect(validateGuestId('ab 12cd')).not.toBeNull()
    expect(validateGuestId('a'.repeat(31))).not.toBeNull()
  })

  it('time uses HH:mm', () => {
    expect(validateTime('')).toBeNull()
    expect(validateTime('00:00')).toBeNull()
    expect(validateTime('23:59')).toBeNull()
    expect(validateTime('24:00')).not.toBeNull()
    expect(validateTime('9:30')).not.toBeNull()
  })

  it('OTA reference only for Booking.com/Agoda, max 50', () => {
    expect(validateOtaReference('', 'WALK_UP_HOTLINE')).toBeNull()
    expect(validateOtaReference('ABC', 'BOOKING_COM')).toBeNull()
    expect(validateOtaReference('ABC', 'AGODA')).toBeNull()
    expect(validateOtaReference('ABC', 'OTHER')).not.toBeNull()
    expect(validateOtaReference('x'.repeat(51), 'AGODA')).not.toBeNull()
  })

  it('deposit is non-negative and not above expected total', () => {
    expect(validateDeposit(null, 100)).toBeNull()
    expect(validateDeposit(0, 100)).toBeNull()
    expect(validateDeposit(100, 100)).toBeNull()
    expect(validateDeposit(-1, 100)).not.toBeNull()
    expect(validateDeposit(101, 100)).not.toBeNull()
    expect(validateDeposit(5000, null)).toBeNull()
  })

  it('guest counts: adults >= 1, children >= 0, total within capacity', () => {
    expect(validateGuestCounts(2, 1, 3)).toEqual({})
    expect(validateGuestCounts(0, 0, 3).adultCount).toBeDefined()
    expect(validateGuestCounts(1, -1, 3).childCount).toBeDefined()
    expect(validateGuestCounts(3, 1, 3).adultCount).toMatch(/sức chứa/)
    expect(validateGuestCounts(5, 0, null)).toEqual({})
  })
})

describe('validateBookingForm', () => {
  it('accepts a valid reservation with defaults', () => {
    expect(validateBookingForm(valid(), 'RESERVATION', ctx)).toEqual({})
  })

  it('reports each broken field separately', () => {
    const errors = validateBookingForm(
      valid({ guestName: ' ', guestPhone: '1', roomCode: '', otaReference: 'X', adultCount: 0 }),
      'RESERVATION',
      ctx,
    )
    expect(Object.keys(errors).sort()).toEqual(['adultCount', 'guestName', 'guestPhone', 'otaReference', 'roomCode'])
  })

  it('rejects past check-in and non-increasing dates for reservations', () => {
    expect(validateBookingForm(valid({ checkInDate: '2026-12-05' }), 'RESERVATION', ctx).checkInDate).toBeDefined()
    expect(validateBookingForm(valid({ checkOutDate: '2026-12-10' }), 'RESERVATION', ctx).checkOutDate).toBeDefined()
  })

  it('walk-in requires guest id and counts nights from today', () => {
    const base = valid({ guestIdNumber: '', checkInDate: '', checkOutDate: '2026-12-07', bookingChannel: 'DIRECT_WALK_IN' })
    expect(validateBookingForm(base, 'WALK_IN', ctx).guestIdNumber).toMatch(/bắt buộc/)
    expect(validateBookingForm({ ...base, guestIdNumber: 'ab12cd' }, 'WALK_IN', ctx)).toEqual({})
    expect(validateBookingForm({ ...base, guestIdNumber: 'ab12cd', checkOutDate: '2026-12-06' }, 'WALK_IN', ctx).checkOutDate).toBeDefined()
  })

  it('reservation id is optional but validated when present', () => {
    expect(validateBookingForm(valid({ guestIdNumber: 'bad' }), 'RESERVATION', ctx).guestIdNumber).toBeDefined()
  })
})

describe('validateCheckInSupplement', () => {
  it('only validates fields that are missing', () => {
    const input = { guestIdNumber: '', guestPhone: 'abc' }
    expect(validateCheckInSupplement(input, { guestId: true, guestPhone: false })).toEqual({
      guestIdNumber: expect.any(String),
    })
    expect(validateCheckInSupplement(input, { guestId: false, guestPhone: true })).toEqual({
      guestPhone: expect.any(String),
    })
    expect(validateCheckInSupplement({ guestIdNumber: 'ab12cd', guestPhone: '0901234567' }, { guestId: true, guestPhone: true })).toEqual({})
  })
})
