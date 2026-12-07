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
} from './support/e2e-helpers'

/**
 * Thông tin booking v3.0.x qua giao diện, trên API cổng 5230 và database cô lập:
 * Reservation đủ trường, nhận phòng có/không có GuestIdDialog, Walk-in thiếu rồi đủ giấy tờ,
 * khách tạo trước v3.0.0 (chèn trực tiếp vào DB cô lập), và bố cục 1440px/390px không cuộn ngang.
 * Mỗi kịch bản dùng một phòng riêng; dữ liệu khách là dữ liệu giả.
 */

const DIALOG_SUPPLEMENT = 'Bổ sung thông tin nhận phòng'

test.describe.configure({ mode: 'serial' })

test.describe('thông tin booking trên DB cô lập', () => {
  test.beforeEach(async ({ request }) => {
    test.skip(!isolatedDb() || !(await apiAvailable(request)), BLOCKED_REASON)
  })

  test('Reservation đủ trường → năm nhóm thông tin → nhận phòng không bị hỏi lại', async ({ page, request }) => {
    await page.goto('/')
    await roomTile(page, '102').getByRole('button', { name: 'Đặt phòng' }).click()
    const form = page.getByRole('dialog', { name: 'Đặt phòng trước' })
    await expect(form).toBeVisible()
    await page.locator('#bf-guest').fill('Khach E2E Day Du')
    await page.locator('#bf-phone').fill(FAKE_PHONE)
    await page.locator('#bf-email').fill('khach.e2e@example.test')
    await page.locator('#bf-id').fill(FAKE_ID)
    await page.locator('#bf-adults').fill('1')
    await page.locator('#bf-children').fill('1')
    await page.locator('#bf-deposit').fill('100000')
    await page.locator('#bf-note').fill('Ghi chu E2E')
    await expect(form.getByRole('group', { name: /Tài chính \(mô phỏng\)/ })).toBeVisible()
    await expect(form.getByTestId('booking-finance')).toContainText('₫')
    await page.getByRole('button', { name: 'Tạo đặt phòng' }).click()

    const drawer = page.getByRole('region', { name: /^Booking BK-/ })
    await expect(drawer).toBeVisible()
    for (const group of ['Thông tin khách', 'Nguồn đặt', 'Phòng và lưu trú', 'Tài chính (mô phỏng)', 'Ghi chú']) {
      await expect(drawer.getByRole('region', { name: group })).toBeVisible()
    }
    await expect(drawer.getByRole('region', { name: 'Tài chính (mô phỏng)' })).toContainText('₫')
    await expect(drawer.getByRole('region', { name: 'Thông tin khách' })).not.toContainText(FAKE_ID)
    await expect(drawer.getByRole('region', { name: 'Thông tin khách' })).not.toContainText('Chưa có thông tin')

    expect((await roomOnApi(request, '102')).status).toBe('RESERVED')
    await page.keyboard.press('Escape')
    await page.goto('/')
    await roomTile(page, '102').getByRole('button', { name: 'Nhận phòng' }).click()
    await expect(roomTile(page, '102').getByRole('button', { name: 'Trả phòng' })).toBeVisible()
    await expect(page.getByRole('dialog', { name: DIALOG_SUPPLEMENT })).toHaveCount(0)
    expect((await roomOnApi(request, '102')).status).toBe('OCCUPIED')
  })

  test('Reservation thiếu giấy tờ → GuestIdDialog chỉ hỏi giấy tờ → nhận phòng', async ({ page, request }) => {
    await page.goto('/')
    await roomTile(page, '201').getByRole('button', { name: 'Đặt phòng' }).click()
    await expect(page.getByRole('dialog', { name: 'Đặt phòng trước' })).toBeVisible()
    await page.locator('#bf-guest').fill('Khach E2E Thieu Giay To')
    await page.locator('#bf-phone').fill(FAKE_PHONE)
    await page.getByRole('button', { name: 'Tạo đặt phòng' }).click()
    await expect(page.getByRole('region', { name: /^Booking BK-/ })).toBeVisible()
    await page.keyboard.press('Escape')

    await page.goto('/')
    await roomTile(page, '201').getByRole('button', { name: 'Nhận phòng' }).click()
    const dialog = page.getByRole('dialog', { name: DIALOG_SUPPLEMENT })
    await expect(dialog).toBeVisible()
    await expect(dialog.locator('#gi-id')).toBeVisible()
    await expect(dialog.locator('#gi-phone')).toHaveCount(0)

    await dialog.getByRole('button', { name: 'Nhận phòng' }).click()
    await expect(dialog.getByRole('alert')).toBeVisible()
    expect((await roomOnApi(request, '201')).status).toBe('RESERVED')

    await dialog.locator('#gi-id').fill('CD987654')
    await dialog.getByRole('button', { name: 'Nhận phòng' }).click()
    await expect(roomTile(page, '201').getByRole('button', { name: 'Trả phòng' })).toBeVisible()
    expect((await roomOnApi(request, '201')).status).toBe('OCCUPIED')
  })

  test('Walk-in thiếu rồi đủ giấy tờ', async ({ page, request }) => {
    await page.goto('/')
    await roomTile(page, '301').getByRole('button', { name: 'Walk-in' }).click()
    const form = page.getByRole('dialog', { name: 'Walk-in: nhận phòng ngay' })
    await expect(form).toBeVisible()
    await page.locator('#bf-guest').fill('Khach E2E Walk-in')
    await page.locator('#bf-phone').fill(FAKE_PHONE)

    await page.getByRole('button', { name: 'Nhận phòng ngay' }).click()
    await expect(form.getByText('Walk-in bắt buộc nhập CCCD/hộ chiếu.')).toBeVisible()
    expect((await roomOnApi(request, '301')).status).toBe('READY')

    await page.locator('#bf-id').fill('WK123456')
    await page.getByRole('button', { name: 'Nhận phòng ngay' }).click()
    await expect(page.getByRole('region', { name: /^Booking BK-/ })).toBeVisible()
    expect((await roomOnApi(request, '301')).status).toBe('OCCUPIED')
  })

  test('khách tạo trước v3.0.0 → "Chưa có thông tin" → bổ sung điện thoại và giấy tờ khi nhận phòng', async ({
    page,
    request,
  }) => {
    const code = 'BK-LEGACY-E2E'
    runIsolatedSql(
      "UPDATE [Rooms] SET [Status]=N'READY', [IsBlocked]=0 WHERE [RoomCode]=N'101';" +
        'INSERT INTO [Bookings] ([BookingCode],[RoomId],[GuestName],[GuestCount],[CheckInDate],[CheckOutDate],[Status],[Source],[Note],[CreatedAt],[UpdatedAt]) ' +
        `SELECT N'${code}',[RoomId],N'Khach Cu E2E',2,'${isoDate(0)}','${isoDate(1)}',N'RESERVED',N'RESERVATION',NULL,SYSUTCDATETIME(),SYSUTCDATETIME() FROM [Rooms] WHERE [RoomCode]=N'101';` +
        "UPDATE r SET r.[Status]=N'RESERVED', r.[CurrentBookingId]=b.[BookingId] FROM [Rooms] r JOIN [Bookings] b ON b.[RoomId]=r.[RoomId] " +
        `WHERE b.[BookingCode]=N'${code}';`,
    )

    await page.goto(`/bookings?booking=${code}`)
    const drawer = page.getByRole('region', { name: `Booking ${code}` })
    await expect(drawer).toBeVisible()
    await expect(drawer.getByRole('region', { name: 'Thông tin khách' })).toContainText('Chưa có thông tin')
    await expect(drawer.getByRole('region', { name: 'Tài chính (mô phỏng)' })).toBeVisible()
    await page.keyboard.press('Escape')

    await page.goto('/')
    await roomTile(page, '101').getByRole('button', { name: 'Nhận phòng' }).click()
    const dialog = page.getByRole('dialog', { name: DIALOG_SUPPLEMENT })
    await expect(dialog.locator('#gi-id')).toBeVisible()
    await expect(dialog.locator('#gi-phone')).toBeVisible()

    await dialog.getByRole('button', { name: 'Nhận phòng' }).click()
    await expect(dialog.getByRole('alert')).toHaveCount(2)
    expect((await roomOnApi(request, '101')).status).toBe('RESERVED')

    await dialog.locator('#gi-id').fill('LG123456')
    await dialog.locator('#gi-phone').fill(FAKE_PHONE)
    await dialog.getByRole('button', { name: 'Nhận phòng' }).click()
    await expect(roomTile(page, '101').getByRole('button', { name: 'Trả phòng' })).toBeVisible()
    expect((await roomOnApi(request, '101')).status).toBe('OCCUPIED')

    await page.goto(`/bookings?booking=${code}`)
    const after = page.getByRole('region', { name: `Booking ${code}` })
    await expect(after.getByRole('region', { name: 'Thông tin khách' })).not.toContainText('LG123456')
    await expect(after.getByRole('region', { name: 'Thông tin khách' })).toContainText('******56')
  })

  for (const viewport of [
    { name: '1440px', width: 1440, height: 900 },
    { name: '390px', width: 390, height: 844 },
  ]) {
    test(`không cuộn ngang ở ${viewport.name}`, async ({ page }) => {
      await page.setViewportSize({ width: viewport.width, height: viewport.height })
      const noHorizontalScroll = () =>
        page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth)

      for (const path of ['/', '/bookings']) {
        await page.goto(path)
        await expect(page.getByRole('heading', { level: 1 })).toBeVisible()
        expect(await noHorizontalScroll(), `${path} @ ${viewport.name}`).toBe(true)
      }

      for (const kind of ['reservation', 'walk-in']) {
        await page.goto(`/bookings?new=${kind}`)
        const form = page.getByRole('dialog')
        await expect(form.locator('#bf-guest')).toBeVisible()
        expect(await noHorizontalScroll(), `${kind} form @ ${viewport.name}`).toBe(true)
        expect(
          await form.evaluate((el) => el.scrollWidth <= el.clientWidth),
          `${kind} dialog @ ${viewport.name}`,
        ).toBe(true)
      }

      await page.goto('/bookings?booking=BK-LEGACY-E2E')
      const drawer = page.getByRole('region', { name: 'Booking BK-LEGACY-E2E' })
      await expect(drawer.getByRole('region', { name: 'Thông tin khách' })).toBeVisible()
      expect(await noHorizontalScroll(), `drawer @ ${viewport.name}`).toBe(true)
      expect(await drawer.evaluate((el) => el.scrollWidth <= el.clientWidth), `drawer dialog @ ${viewport.name}`).toBe(true)
    })
  }

  // AC-119: hai cột từ 1024px trở lên, một cột (thông tin → thao tác → lịch sử) ở màn hẹp.
  for (const viewport of [
    { name: '1440px', width: 1440, height: 900, columns: 2 },
    { name: '1024px', width: 1024, height: 800, columns: 2 },
    { name: '390px', width: 390, height: 844, columns: 1 },
  ]) {
    test(`trang chi tiết booking: ${viewport.columns} cột ở ${viewport.name}`, async ({ page }) => {
      await page.setViewportSize({ width: viewport.width, height: viewport.height })
      await page.goto('/bookings/BK-LEGACY-E2E')
      const info = page.getByRole('region', { name: 'Thông tin booking' })
      const actions = page.getByRole('region', { name: 'Thao tác' })
      const history = page.getByRole('region', { name: /Lịch sử/ })
      await expect(info).toBeVisible()
      await expect(actions).toBeVisible()
      await expect(history).toBeVisible()

      const [i, a, h] = await Promise.all([info.boundingBox(), actions.boundingBox(), history.boundingBox()])
      if (viewport.columns === 2) {
        expect(a!.x, 'thao tác nằm bên phải thông tin').toBeGreaterThan(i!.x + i!.width - 1)
        expect(h!.x, 'lịch sử nằm bên phải thông tin').toBeGreaterThan(i!.x + i!.width - 1)
        expect(h!.y, 'lịch sử dưới thao tác').toBeGreaterThan(a!.y)
      } else {
        expect(a!.y, 'thao tác dưới thông tin').toBeGreaterThanOrEqual(i!.y + i!.height - 1)
        expect(h!.y, 'lịch sử dưới thao tác').toBeGreaterThanOrEqual(a!.y + a!.height - 1)
      }
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth)).toBe(true)
    })
  }

  // AC-120: thu gọn thanh bên, nhớ trạng thái sau khi tải lại, mở rộng lại.
  test('thanh bên thu gọn, nhớ trạng thái sau khi tải lại và mở rộng lại', async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 900 })
    await page.goto('/')
    const collapse = page.getByRole('button', { name: 'Thu gọn thanh bên' })
    await expect(collapse).toHaveAttribute('aria-expanded', 'true')
    const wide = (await page.locator('aside').first().boundingBox())!.width

    await collapse.click()
    const expand = page.getByRole('button', { name: 'Mở rộng thanh bên' })
    await expect(expand).toHaveAttribute('aria-expanded', 'false')
    await expect.poll(async () => (await page.locator('aside').first().boundingBox())!.width).toBeLessThan(wide - 100)
    expect(await page.evaluate(() => localStorage.getItem('booking-simulator.sidebar-collapsed'))).toBeTruthy()

    await page.reload()
    await expect(page.getByRole('button', { name: 'Mở rộng thanh bên' })).toHaveAttribute('aria-expanded', 'false')
    await expect(page.getByRole('link', { name: 'Booking', exact: false }).first()).toBeVisible()

    await page.getByRole('button', { name: 'Mở rộng thanh bên' }).click()
    await expect(page.getByRole('button', { name: 'Thu gọn thanh bên' })).toHaveAttribute('aria-expanded', 'true')
    await page.reload()
    await expect(page.getByRole('button', { name: 'Thu gọn thanh bên' })).toHaveAttribute('aria-expanded', 'true')
  })
})
