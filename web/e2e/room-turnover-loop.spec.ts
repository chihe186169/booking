import { expect, test } from '@playwright/test'
import {
  apiAvailable,
  BLOCKED_REASON,
  FAKE_ID,
  FAKE_PHONE,
  isoDate,
  isolatedDb,
  roomOnApi,
  roomTile,
  runIsolatedSql,
  type RoomSummary,
} from './support/e2e-helpers'

/**
 * Vòng đời một phòng qua giao diện, trên API cổng 5230 và database cô lập BookingSimulatorDB_Test_*:
 * READY → walk-in (nhận phòng) → OCCUPIED → trả phòng → DIRTY → mô phỏng CLEANING/INSPECTION/READY
 * → đặt phòng hôm nay (RESERVED) → nhận phòng lần hai từ RESERVED → chuyển phòng với `sourceRoomCondition = USED`.
 * Mô phỏng mang nhãn SIMULATED, không phải bằng chứng tích hợp HotelOps.
 * Khách có đủ điện thoại và giấy tờ nên nhận phòng không hiện GuestIdDialog. Dữ liệu khách là dữ liệu giả.
 * Test không reset database; chỉ tạo booking mới và trả chế độ tích hợp về giá trị ban đầu.
 */

interface IntegrationSetting {
  mode: 'STANDALONE' | 'INTEGRATED'
  hotelOpsBaseUrl: string
}

test.describe('vòng quay phòng trên dữ liệu thật', () => {
  let original: IntegrationSetting | null = null

  test.beforeAll(async ({ request }) => {
    if (!isolatedDb() || !(await apiAvailable(request))) return
    // Hai phòng READY trống (nguồn và đích) cho vòng đời; chỉ chạm DB cô lập, các phòng DIRTY không có booking.
    runIsolatedSql("UPDATE [Rooms] SET [Status]=N'READY' WHERE [RoomCode] IN (N'103',N'202') AND [CurrentBookingId] IS NULL AND [Status]=N'DIRTY';")
    original = (await (await request.get('/api/simulation/mode')).json()) as IntegrationSetting
    const res = await request.put('/api/simulation/mode', {
      data: { mode: 'STANDALONE', hotelOpsBaseUrl: original.hotelOpsBaseUrl },
    })
    expect(res.ok()).toBeTruthy()
  })

  test.afterAll(async ({ request }) => {
    if (original) await request.put('/api/simulation/mode', { data: original })
  })

  test('READY → walk-in → DIRTY → mô phỏng READY → đặt phòng hôm nay → nhận phòng từ RESERVED', async ({ page, request }) => {
    test.skip(!isolatedDb() || !(await apiAvailable(request)), BLOCKED_REASON)

    const board = (await (await request.get('/api/rooms')).json()) as { items: RoomSummary[] }
    const room = board.items.find(
      (r) => r.status === 'READY' && !r.isBlocked && r.availableActions.includes('WALK_IN') && !r.upcomingBooking,
    )
    test.skip(!room, 'Không có phòng READY trống để chạy vòng đời; cần reset dữ liệu mô phỏng.')
    const code = room!.roomCode
    const startTurnover = room!.turnoverNo

    // 1. Walk-in từ Room Board: khách nhận phòng ngay.
    await page.goto('/')
    await roomTile(page, code).getByRole('button', { name: 'Walk-in' }).click()
    await expect(page.getByRole('dialog', { name: 'Walk-in: nhận phòng ngay' })).toBeVisible()
    await page.locator('#bf-guest').fill('Khách E2E thứ nhất')
    await page.locator('#bf-phone').fill(FAKE_PHONE)
    await page.locator('#bf-id').fill(FAKE_ID)
    await page.getByRole('button', { name: 'Nhận phòng ngay' }).click()
    await expect(page.getByRole('region', { name: /^Booking BK-/ })).toBeVisible()
    expect((await roomOnApi(request, code)).status).toBe('OCCUPIED')

    // 2. Trả phòng từ Room Board: phòng chuyển DIRTY, turnover tăng.
    await page.goto('/')
    await roomTile(page, code).getByRole('button', { name: 'Trả phòng' }).click()
    await page.getByRole('dialog', { name: 'Xác nhận trả phòng' }).getByRole('button', { name: 'Trả phòng' }).click()
    await expect(roomTile(page, code).getByText('Cần dọn dẹp', { exact: true })).toBeVisible()
    const dirty = await roomOnApi(request, code)
    expect(dirty.status).toBe('DIRTY')
    expect(dirty.turnoverNo).toBe(startTurnover + 1)

    // 3. Mô phỏng phản hồi trạng thái phòng trong hộp cài đặt.
    await page.getByRole('button', { name: 'Chạy độc lập' }).click()
    const panel = page.getByRole('region', { name: 'Mô phỏng phản hồi trạng thái phòng' })
    for (const [value, label] of [['CLEANING', 'Đang dọn'], ['INSPECTION', 'Chờ kiểm tra'], ['READY', 'Sẵn sàng']]) {
      await panel.locator('#sim-room').selectOption(code)
      await panel.locator('#sim-status').selectOption(value)
      await panel.getByRole('button', { name: 'Mô phỏng' }).click()
      await expect(page.getByText(new RegExp(`Phòng ${code} → ${label} \\(SIMULATED`))).toBeVisible()
    }
    const ready = await roomOnApi(request, code)
    expect(ready.status).toBe('READY')
    expect(ready.turnoverNo).toBe(startTurnover + 1)

    // 4. Đặt phòng hôm nay cho khách thứ hai: phòng READY được giữ (RESERVED, không phải DIRTY).
    await page.goto('/')
    await roomTile(page, code).getByRole('button', { name: 'Đặt phòng' }).click()
    await expect(page.getByRole('dialog', { name: 'Đặt phòng trước' })).toBeVisible()
    await page.locator('#bf-guest').fill('Khách E2E thứ hai')
    await page.locator('#bf-phone').fill(FAKE_PHONE)
    await page.locator('#bf-id').fill(FAKE_ID)
    await page.locator('#bf-in').fill(isoDate(0))
    await page.locator('#bf-out').fill(isoDate(1))
    await page.getByRole('button', { name: 'Tạo đặt phòng' }).click()
    await expect(page.getByRole('region', { name: /^Booking BK-/ })).toBeVisible()
    const reserved = await roomOnApi(request, code)
    expect(reserved.status).toBe('RESERVED')
    expect(reserved.availableActions).toContain('CHECK_IN')

    // 5. Nhận phòng từ Room Board cho chính booking đang giữ phòng (không nhận phòng sớm).
    await page.goto('/')
    await roomTile(page, code).getByRole('button', { name: 'Nhận phòng' }).click()
    await expect(roomTile(page, code).getByRole('button', { name: 'Trả phòng' })).toBeVisible()

    const occupied = await roomOnApi(request, code)
    expect(occupied.status).toBe('OCCUPIED')
    expect(occupied.currentBooking).toBeTruthy()

    // 6. Chuyển phòng nhánh "Cần vệ sinh lại": nguồn DIRTY, turnover nguồn +1; đích OCCUPIED, turnover đích giữ nguyên.
    const afterCheckIn = (await (await request.get('/api/rooms')).json()) as { items: RoomSummary[] }
    const target = afterCheckIn.items.find(
      (r) => r.roomCode !== code && r.status === 'READY' && !r.isBlocked && !r.upcomingBooking && !r.currentBooking,
    )
    test.skip(!target, 'Không có phòng READY trống làm phòng đích; cần reset dữ liệu mô phỏng.')
    const targetTurnover = target!.turnoverNo

    await page.goto('/')
    await roomTile(page, code).getByRole('button', { name: 'Chuyển phòng' }).click()
    const drawer = page.getByRole('region', { name: /^Booking BK-/ })
    await expect(drawer).toBeVisible()
    await expect(drawer.getByRole('radio', { name: 'Khách đã sử dụng phòng' })).toBeChecked()
    await drawer.locator('#move-target').selectOption(target!.roomCode)
    await drawer.getByRole('radio', { name: 'Khách thấy phòng không sạch' }).check()
    await drawer.locator('#move-reason').fill('Mùi ẩm')
    await drawer.getByRole('button', { name: 'Chuyển phòng' }).click()
    await expect(drawer.locator('#move-target')).toBeHidden()
    await expect(drawer.getByText('Khách thấy phòng không sạch: Mùi ẩm')).toBeVisible()

    const source = await roomOnApi(request, code)
    expect(source.status).toBe('DIRTY')
    expect(source.turnoverNo).toBe(startTurnover + 2)
    const moved = await roomOnApi(request, target!.roomCode)
    expect(moved.status).toBe('OCCUPIED')
    expect(moved.turnoverNo).toBe(targetTurnover)
  })
})
