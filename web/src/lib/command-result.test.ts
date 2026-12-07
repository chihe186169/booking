import { describe, expect, it } from 'vitest'
import type { BookingCommandResult } from './api-client'
import { describeCommandResult } from './command-result'

const result: BookingCommandResult = {
  bookingCode: 'BK-1',
  roomCode: '101',
  status: 'RESERVED',
  roomStatus: 'READY',
  turnoverNo: 1,
  outboundEventId: 'evt-1',
  outboundStatus: 'PENDING',
  outboundError: null,
}

describe('describeCommandResult', () => {
  it('does not claim success in integrated mode before HotelOps confirms', () => {
    const toast = describeCommandResult('Đặt phòng', result, 'INTEGRATED')

    expect(toast.tone).toBe('info')
    expect(toast.title).not.toContain('thành công')
    expect(toast.detail).not.toContain('Chạy độc lập')
  })

  it('reports success when HotelOps acknowledged the command', () => {
    const toast = describeCommandResult('Nhận phòng', { ...result, outboundStatus: 'ACKNOWLEDGED' }, 'INTEGRATED')

    expect(toast.tone).toBe('success')
    expect(toast.detail).toContain('HotelOps đã xác nhận')
  })

  it('keeps the standalone wording when the operator runs standalone', () => {
    expect(describeCommandResult('Nhận phòng', result, 'STANDALONE').detail).toContain('Chạy độc lập')
  })
})
