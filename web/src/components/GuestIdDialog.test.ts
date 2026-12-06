import { describe, expect, it } from 'vitest'
import { buildSupplement } from './GuestIdDialog'

describe('check-in supplement (REQ-131)', () => {
  const typed = { guestIdNumber: ' ab12cd ', guestPhone: ' 0901234567 ' }

  it('sends only the missing fields, trimmed', () => {
    expect(buildSupplement(typed, { guestId: true, guestPhone: false })).toEqual({ guestIdNumber: 'ab12cd' })
    expect(buildSupplement(typed, { guestId: false, guestPhone: true })).toEqual({ guestPhone: '0901234567' })
    expect(buildSupplement(typed, { guestId: true, guestPhone: true })).toEqual({
      guestIdNumber: 'ab12cd',
      guestPhone: '0901234567',
    })
  })

  it('sends nothing when nothing is missing', () => {
    expect(buildSupplement(typed, { guestId: false, guestPhone: false })).toEqual({})
  })
})
