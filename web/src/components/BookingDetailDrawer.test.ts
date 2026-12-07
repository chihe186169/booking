import { describe, expect, it } from 'vitest'
import type { RoomBooking, RoomStatus, SourceRoomCondition } from '../lib/api-client'
import { composeMoveReason, isMoveTarget, moveFormError, previewMove, QUICK_MOVE_REASON } from './BookingDetailDrawer'

describe('previewMove (four room-move branches)', () => {
  it.each<[SourceRoomCondition, 'STANDALONE' | 'INTEGRATED', boolean, RoomStatus]>([
    ['UNUSED_CONFIRMED', 'STANDALONE', false, 'READY'],
    ['UNUSED_CONFIRMED', 'STANDALONE', true, 'INSPECTION'],
    ['UNUSED_CONFIRMED', 'INTEGRATED', false, 'INSPECTION'],
    ['USED', 'STANDALONE', false, 'DIRTY'],
    ['INSPECTION_REQUIRED', 'INTEGRATED', false, 'INSPECTION'],
    ['MAINTENANCE_REQUIRED', 'STANDALONE', false, 'MAINTENANCE'],
  ])('%s in %s (blocked=%s) leaves the source %s and the target OCCUPIED', (condition, mode, blocked, expected) => {
    expect(previewMove(condition, mode, blocked)).toEqual({ sourceAfter: expected, targetAfter: 'OCCUPIED' })
  })

  it('never previews READY when the mode is unknown', () => {
    expect(previewMove('UNUSED_CONFIRMED', undefined, false).sourceAfter).toBe('INSPECTION')
  })
})

describe('moveFormError', () => {
  it('requires a target, the unused confirmation and a maintenance reason', () => {
    expect(moveFormError('', 'INSPECTION_REQUIRED', false, '')).not.toBeNull()
    expect(moveFormError('102', 'UNUSED_CONFIRMED', false, '')).not.toBeNull()
    expect(moveFormError('102', 'UNUSED_CONFIRMED', true, '')).toBeNull()
    expect(moveFormError('102', 'MAINTENANCE_REQUIRED', false, '   ')).not.toBeNull()
    expect(moveFormError('102', 'MAINTENANCE_REQUIRED', false, 'Hỏng điều hòa')).toBeNull()
    expect(moveFormError('102', 'USED', false, 'x'.repeat(501))).not.toBeNull()
  })
})

describe('quick move reason (AC-094, AC-095)', () => {
  it('composes the stored reason', () => {
    expect(composeMoveReason(false, '  ghi chú ')).toBe('ghi chú')
    expect(composeMoveReason(true, '')).toBe(QUICK_MOVE_REASON)
    expect(composeMoveReason(true, 'Mùi ẩm')).toBe(`${QUICK_MOVE_REASON}: Mùi ẩm`)
  })
  it('limits the combined length to 500 characters', () => {
    const room = 500 - QUICK_MOVE_REASON.length - 2
    expect(moveFormError('102', 'USED', false, 'x'.repeat(room), true)).toBeNull()
    expect(moveFormError('102', 'USED', false, 'x'.repeat(room + 1), true)).not.toBeNull()
  })
  it('still requires a separate note for MAINTENANCE_REQUIRED', () => {
    expect(moveFormError('102', 'MAINTENANCE_REQUIRED', false, '', true)).not.toBeNull()
    expect(moveFormError('102', 'MAINTENANCE_REQUIRED', false, 'Hỏng', true)).toBeNull()
  })
})

describe('isMoveTarget', () => {
  const booking = { roomCode: '101', guestCount: 2, checkOutDate: '2026-12-10' }
  const today = '2026-12-06'
  const other = (status: RoomBooking['status'], checkInDate: string, checkOutDate: string): RoomBooking => ({
    bookingCode: 'B',
    guestName: 'G',
    guestCount: 1,
    status,
    checkInDate,
    checkOutDate,
    source: 'RESERVATION',
  })
  const room = (overrides: Partial<Parameters<typeof isMoveTarget>[0]> = {}) => ({
    roomCode: '102',
    status: 'READY' as RoomStatus,
    isBlocked: false,
    capacity: 2,
    currentBooking: null,
    upcomingBooking: null,
    ...overrides,
  })

  it('accepts an unblocked READY room with capacity and no overlapping booking', () => {
    expect(isMoveTarget(room(), booking, today)).toBe(true)
    expect(isMoveTarget(room({ upcomingBooking: other('RESERVED', '2026-12-10', '2026-12-12') }), booking, today)).toBe(true)
  })

  it('rejects non-READY, blocked, too small, same or overlapping rooms', () => {
    expect(isMoveTarget(room({ status: 'MAINTENANCE' }), booking, today)).toBe(false)
    expect(isMoveTarget(room({ isBlocked: true }), booking, today)).toBe(false)
    expect(isMoveTarget(room({ capacity: 1 }), booking, today)).toBe(false)
    expect(isMoveTarget(room({ roomCode: '101' }), booking, today)).toBe(false)
    expect(isMoveTarget(room({ upcomingBooking: other('RESERVED', '2026-12-08', '2026-12-09') }), booking, today)).toBe(false)
  })
})
