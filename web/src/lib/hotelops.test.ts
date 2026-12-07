import { describe, expect, it } from 'vitest'
import type { HotelOpsStatus } from './api-client'
import { boardNotice } from './hotelops'

const status: HotelOpsStatus = {
  mode: 'INTEGRATED',
  hotelOpsBaseUrl: 'http://127.0.0.1:5081',
  hasApiKey: true,
  lastAttemptAt: '2026-12-07T10:00:00Z',
  lastSuccessAt: '2026-12-07T10:00:00Z',
  lastError: null,
  branches: [{ branchId: 413, code: 'DVBV', name: 'Chi nhánh Bùi Viện' }],
  warnings: [],
}
const time = () => '17:00'

describe('boardNotice', () => {
  it('stays silent while HotelOps is in sync and a key is configured', () => {
    expect(boardNotice(status, null, time)).toBeNull()
  })

  it('says how old the board is when synchronisation fails', () => {
    const notice = boardNotice({ ...status, lastError: 'Không kết nối được.' }, null, time)

    expect(notice).toContain('Mất đồng bộ')
    expect(notice).toContain('17:00')
  })

  it('says the catalog was never synced when there is no successful read', () => {
    expect(boardNotice({ ...status, hasApiKey: false, lastSuccessAt: null }, null, time)).toContain('Chưa đồng bộ được')
  })

  it('asks for the integration key, never for a staff account', () => {
    const notice = boardNotice({ ...status, hasApiKey: false }, null, time)

    expect(notice).toContain('API Key')
    expect(notice).not.toContain('tài khoản')
  })
})
