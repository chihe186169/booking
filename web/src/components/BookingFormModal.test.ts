import { describe, expect, it } from 'vitest'
import {
  applyChannel,
  buildBookingRequest,
  createInitialState,
  decideSubmit,
  serverErrorField,
  toFormValues,
} from './BookingFormModal'

const catalog = {
  branches: ['HN', 'SG'],
  roomTypes: [
    { roomTypeCode: 'STD', maxCapacity: 3 },
    { roomTypeCode: 'DLX', maxCapacity: 4 },
  ],
  rooms: [
    { roomId: 1, roomCode: 'H101', branchCode: 'HN', floor: 1, roomTypeCode: 'STD', capacity: 3 },
    { roomId: 2, roomCode: 'S201', branchCode: 'SG', floor: 2, roomTypeCode: 'DLX', capacity: 4 },
  ],
}

describe('initial state (REQ-140)', () => {
  it('reservation defaults: hotline channel, 14:00 arrival, 12:00 departure, next-day checkout', () => {
    const state = createInitialState('reservation', '2026-12-06', catalog, '')
    expect(state.bookingChannel).toBe('WALK_UP_HOTLINE')
    expect(state.expectedArrivalTime).toBe('14:00')
    expect(state.expectedDepartureTime).toBe('12:00')
    expect(state.checkInDate).toBe('2026-12-06')
    expect(state.checkOutDate).toBe('2026-12-07')
    expect(state.adultCount).toBe('1')
    expect(state.childCount).toBe('0')
    expect(state.branchCode).toBe('HN')
    expect(state.roomTypeCode).toBe('STD')
  })

  it('walk-in is fixed to direct walk-in with no arrival time', () => {
    const state = createInitialState('walk-in', '2026-12-06', catalog, '')
    expect(state.bookingChannel).toBe('DIRECT_WALK_IN')
    expect(state.expectedArrivalTime).toBe('')
    expect(state.expectedDepartureTime).toBe('12:00')
    expect(state.checkOutDate).toBe('2026-12-07')
  })

  it('prefills branch, room type and room from the room board', () => {
    const state = createInitialState('reservation', '2026-12-06', catalog, 'S201')
    expect(state).toMatchObject({ branchCode: 'SG', roomTypeCode: 'DLX', roomCode: 'S201' })
  })

  it('ignores an unknown prefill room', () => {
    const state = createInitialState('reservation', '2026-12-06', catalog, 'ZZZ')
    expect(state.roomCode).toBe('')
    expect(state.branchCode).toBe('HN')
  })
})

describe('channel change', () => {
  const base = createInitialState('reservation', '2026-12-06', catalog, '')

  it('keeps the OTA reference for Booking.com and Agoda', () => {
    const ota = applyChannel({ ...base, otaReference: 'ABC123' }, 'BOOKING_COM')
    expect(ota.otaReference).toBe('ABC123')
    expect(applyChannel(ota, 'AGODA').otaReference).toBe('ABC123')
  })

  it('clears the OTA reference when switching to a non-OTA channel', () => {
    const ota = applyChannel({ ...base, otaReference: 'ABC123' }, 'AGODA')
    expect(applyChannel(ota, 'COMPANY').otaReference).toBe('')
  })
})

describe('request building (REQ-125)', () => {
  const filled = {
    ...createInitialState('reservation', '2026-12-06', catalog, 'H101'),
    guestName: ' Khach Gia ',
    guestPhone: ' 0901234567 ',
    guestIdNumber: '',
    adultCount: '2',
    childCount: '1',
    depositAmount: '100000',
    note: '  ',
  }

  it('reservation request has counts, trimmed text and no price, nights or total', () => {
    const request = buildBookingRequest(filled, 'reservation')
    expect(request).toMatchObject({
      roomCode: 'H101',
      guestName: 'Khach Gia',
      guestPhone: '0901234567',
      adultCount: 2,
      childCount: 1,
      depositAmount: 100000,
      checkInDate: '2026-12-06',
      checkOutDate: '2026-12-07',
      bookingChannel: 'WALK_UP_HOTLINE',
      expectedArrivalTime: '14:00',
    })
    expect(request.guestIdNumber).toBeUndefined()
    expect(request.note).toBeUndefined()
    expect(Object.keys(request)).not.toEqual(
      expect.arrayContaining(['nightlyRate', 'nights', 'expectedTotal', 'guestCount']),
    )
  })

  it('drops the OTA reference unless the channel is OTA', () => {
    const request = buildBookingRequest({ ...filled, bookingChannel: 'COMPANY', otaReference: 'X' }, 'reservation')
    expect(request.otaReference).toBeUndefined()
    const ota = buildBookingRequest({ ...filled, bookingChannel: 'AGODA', otaReference: 'X' }, 'reservation')
    expect(ota.otaReference).toBe('X')
  })

  it('walk-in request has no check-in date, arrival time or channel', () => {
    const request = buildBookingRequest(
      { ...createInitialState('walk-in', '2026-12-06', catalog, 'H101'), guestName: 'A', guestIdNumber: 'ab12cd' },
      'walk-in',
    )
    expect(request).not.toHaveProperty('checkInDate')
    expect(request).not.toHaveProperty('expectedArrivalTime')
    expect(request).not.toHaveProperty('bookingChannel')
    expect(request.guestIdNumber).toBe('ab12cd')
  })

  it('turns an empty deposit into null for validation', () => {
    expect(toFormValues({ ...filled, depositAmount: ' ' }).depositAmount).toBeNull()
  })
})

describe('submit state', () => {
  it('ignores a second submit while saving', () => {
    expect(decideSubmit(true, {})).toBe('IGNORE_DUPLICATE')
    expect(decideSubmit(true, { guestName: 'x' })).toBe('IGNORE_DUPLICATE')
  })

  it('shows errors instead of sending an invalid form', () => {
    expect(decideSubmit(false, { guestName: 'x' })).toBe('SHOW_ERRORS')
  })

  it('sends a valid form', () => {
    expect(decideSubmit(false, {})).toBe('SEND')
  })
})

describe('backend errors land under the right field', () => {
  it('maps error codes', () => {
    expect(serverErrorField({ code: 'GUEST_ID_REQUIRED', message: '' })).toBe('guestIdNumber')
    expect(serverErrorField({ code: 'ROOM_RATE_NOT_CONFIGURED', message: '' })).toBe('roomCode')
    expect(serverErrorField({ code: 'BOOKING_OVERLAP', message: '' })).toBe('roomCode')
  })

  it('maps validation errors by the field named in the message', () => {
    expect(
      serverErrorField({ code: 'VALIDATION_ERROR', message: 'Trường guestPhone không hợp lệ: bắt buộc.' }),
    ).toBe('guestPhone')
  })

  it('returns null when the field is unknown', () => {
    expect(serverErrorField({ code: 'INTERNAL_ERROR', message: 'boom' })).toBeNull()
    expect(serverErrorField({ code: 'VALIDATION_ERROR', message: 'Trường foo không hợp lệ: x.' })).toBeNull()
  })
})
