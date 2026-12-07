import { describe, expect, it } from 'vitest'
import { BOOKING_CHANNEL_LABEL, formatDateTime, formatVnd, todayIso } from './labels'
import { RESERVATION_CHANNELS } from './api-client'

describe('formatDateTime (Asia/Ho_Chi_Minh)', () => {
  it('đổi mốc UTC sang giờ Việt Nam, không theo múi giờ máy', () => {
    const text = formatDateTime('2026-12-06T17:30:00Z')
    expect(text).toContain('00:30')
    expect(text).toContain('07/12/2026')
  })
})

describe('todayIso (Asia/Ho_Chi_Minh)', () => {
  it('rolls to the next Vietnam day after 17:00 UTC', () => {
    expect(todayIso(new Date('2026-12-06T17:30:00Z'))).toBe('2026-12-07')
  })

  it('stays on the same Vietnam day before 17:00 UTC', () => {
    expect(todayIso(new Date('2026-12-06T16:59:00Z'))).toBe('2026-12-06')
  })

  it('crosses month and year boundaries in Vietnam time', () => {
    expect(todayIso(new Date('2026-12-31T18:00:00Z'))).toBe('2027-01-01')
  })
})

describe('formatVnd', () => {
  it('formats without decimals and groups thousands', () => {
    expect(formatVnd(1500000)).toBe('1.500.000 ₫')
    expect(formatVnd(500000.4)).toBe('500.000 ₫')
    expect(formatVnd(0)).toBe('0 ₫')
  })

  it('shows a dash when the value is missing', () => {
    expect(formatVnd(null)).toBe('—')
    expect(formatVnd(undefined)).toBe('—')
  })
})

describe('BOOKING_CHANNEL_LABEL', () => {
  it('has a Vietnamese label for every reservation channel and walk-in', () => {
    for (const channel of [...RESERVATION_CHANNELS, 'DIRECT_WALK_IN'] as const) {
      expect(BOOKING_CHANNEL_LABEL[channel]).toBeTruthy()
    }
    expect(BOOKING_CHANNEL_LABEL.DIRECT_WALK_IN).toBe('Khách đến trực tiếp')
  })
})
