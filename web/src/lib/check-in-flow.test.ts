import { describe, expect, it } from 'vitest'
import { decideCheckIn, missingFromError, missingFromInfo } from './check-in-flow'

describe('check-in decision (REQ-131)', () => {
  it('checks in directly when ID and phone exist', () => {
    expect(decideCheckIn({ hasGuestId: true, guestPhone: '0901234567' })).toEqual({ kind: 'DIRECT' })
  })

  it('asks only for the missing ID', () => {
    expect(decideCheckIn({ hasGuestId: false, guestPhone: '0901234567' })).toEqual({
      kind: 'ASK',
      missing: { guestId: true, guestPhone: false },
    })
  })

  it('asks for both on a pre-v3.0.0 booking', () => {
    expect(missingFromInfo({ hasGuestId: false, guestPhone: null })).toEqual({ guestId: true, guestPhone: true })
    expect(missingFromInfo({ hasGuestId: true, guestPhone: '  ' })).toEqual({ guestId: false, guestPhone: true })
  })
})

describe('missing fields from a backend error', () => {
  it('maps GUEST_ID_REQUIRED to the ID field', () => {
    expect(missingFromError({ code: 'GUEST_ID_REQUIRED', message: '' })).toEqual({ guestId: true, guestPhone: false })
  })

  it('maps a validation error naming guestPhone to the phone field', () => {
    expect(
      missingFromError({ code: 'VALIDATION_ERROR', message: 'Trường guestPhone không hợp lệ: bắt buộc.' }),
    ).toEqual({ guestId: false, guestPhone: true })
  })

  it('ignores unrelated errors', () => {
    expect(missingFromError({ code: 'BOOKING_OVERLAP', message: '' })).toBeNull()
    expect(missingFromError({ code: 'VALIDATION_ERROR', message: 'Trường note không hợp lệ.' })).toBeNull()
  })
})
