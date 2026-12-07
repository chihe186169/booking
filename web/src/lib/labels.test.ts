import { describe, expect, it } from 'vitest'
import { formatDateTime } from './labels'

// NFR-011
describe('formatDateTime (Asia/Ho_Chi_Minh)', () => {
  it('đổi mốc UTC sang giờ Việt Nam, không theo múi giờ máy', () => {
    const text = formatDateTime('2026-12-06T17:30:00Z')
    expect(text).toContain('00:30')
    expect(text).toContain('07/12/2026')
  })
})
