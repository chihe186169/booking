import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import {
  api,
  ApiError,
  type RoomAction,
  type RoomBoard,
  type RoomBoardItem,
  type RoomStatus,
  type SyncRequest,
} from '../lib/api-client'
import type { Resource } from '../lib/use-resource'
import { RoomBoardPage } from './RoomBoardPage'

const item = (id: number, status: RoomStatus, availableActions: RoomAction[]): RoomBoardItem => ({
  rowVersion: `v${id}`,
  availableActions,
  sync: null,
  room: {
    hotelOpsRoomId: id,
    branchCode: 'CN1',
    branchName: 'Chi nhánh 1',
    roomCode: `10${id}`,
    floor: 1,
    floorName: 'Tầng 1',
    roomTypeCode: 'STD',
    roomTypeName: 'Standard',
    capacity: 2,
    status,
    isBlocked: false,
    cleaningStatus: null,
    secondaryReadiness: null,
  },
})

const syncRequest = (patch: Partial<SyncRequest> = {}): SyncRequest => ({
  requestId: '6f1c0f0e-0000-4000-8000-000000000001',
  roomId: 1,
  action: 'RESERVE',
  rowVersion: 'v1',
  status: 'PENDING_SYNC',
  createdAt: '2026-12-30T02:00:00Z',
  resolvedAt: null,
  errorCode: null,
  message: null,
  ...patch,
})

const board = (error: ApiError | null = null): Resource<RoomBoard> => ({
  data: {
    readAt: '2026-12-07T01:00:00Z',
    stale: false,
    rooms: [
      item(1, 'READY', ['RESERVE']),
      item(2, 'RESERVED', ['CANCEL']),
      item(3, 'OCCUPIED', []),
    ],
  },
  error,
  loading: false,
  reload: vi.fn(),
})

afterEach(() => {
  cleanup()
  vi.restoreAllMocks()
})

describe('RoomBoardPage', () => {
  it('dùng nhãn tiếng Việt và phân biệt Đã đặt với Cần dọn dẹp như HotelOps', () => {
    render(<RoomBoardPage board={board()} />)
    expect(screen.getByRole('heading', { name: 'Tình trạng phòng' })).toBeTruthy()
    expect(screen.getByRole('option', { name: 'Tiêu chuẩn' })).toBeTruthy()
    const tile = screen.getByText('102').closest('li')!
    expect(tile.textContent).toContain('Tiêu chuẩn')
    expect(tile.textContent).not.toContain('Lượt')
    const counts = within(screen.getByRole('region', { name: 'Thống kê trạng thái phòng' }))
    const reserved = counts.getByRole('button', { name: /Đã đặt/ })
    expect(reserved.className).toContain('bg-[#e1cbff]')
    expect(within(tile).getByText('Đã đặt').className).toContain('bg-[#e1cbff]')
    expect(counts.getByRole('button', { name: /Cần dọn dẹp/ }).className).not.toContain('bg-[#e1cbff]')
  })

  // REQ-205, AC-144, AC-145
  it('chỉ cho đặt và hủy phòng', () => {
    render(<RoomBoardPage board={board()} />)
    for (const name of ['Đặt phòng', 'Hủy phòng']) {
      expect(screen.getByRole('button', { name })).toBeTruthy()
    }
    expect(screen.queryByRole('button', { name: /chuyển phòng|walk-in|check-in|check-out/i })).toBeNull()
  })

  // REQ-206, REQ-211
  it('gửi đặt phòng ngay kèm phiên bản phòng rồi đọc lại bảng', async () => {
    const act = vi.spyOn(api, 'act').mockResolvedValue(syncRequest())
    const resource = board()
    render(<RoomBoardPage board={resource} />)
    fireEvent.click(screen.getByRole('button', { name: 'Đặt phòng' }))
    await waitFor(() => expect(resource.reload).toHaveBeenCalled())
    expect(act).toHaveBeenCalledWith(1, 'RESERVE', 'v1')
    // Thành công thì không hiện thông báo nào: bảng tự đổi trạng thái phòng.
    expect(screen.queryByText(/đã ghi nhận|chờ HotelOps/)).toBeNull()
    expect(screen.queryByRole('status')).toBeNull()
  })

  // REQ-206
  it('hỏi xác nhận trước khi hủy phòng', async () => {
    const act = vi.spyOn(api, 'act').mockResolvedValue(syncRequest())
    render(<RoomBoardPage board={board()} />)
    fireEvent.click(screen.getByRole('button', { name: 'Hủy phòng' }))
    expect(act).not.toHaveBeenCalled()
    // Hộp thoại chỉ có tiêu đề kèm số phòng, không có đoạn mô tả.
    expect(within(screen.getByRole('dialog')).getByText('Xác nhận hủy phòng 102')).toBeTruthy()
    expect(screen.queryByText(/Yêu cầu hủy/)).toBeNull()
    fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Hủy phòng' }))
    await waitFor(() => expect(act).toHaveBeenCalledWith(2, 'CANCEL', 'v2'))
  })

  // REQ-211
  it('báo lỗi, không báo đã ghi nhận, khi phòng còn yêu cầu đang chờ', async () => {
    vi.spyOn(api, 'act').mockRejectedValue(
      new ApiError('SYNC_PENDING', 'Phòng này đang chờ HotelOps đồng bộ.', null, 409),
    )
    render(<RoomBoardPage board={board()} />)
    fireEvent.click(screen.getByRole('button', { name: 'Đặt phòng' }))
    expect(await screen.findByText('Phòng này đang chờ HotelOps đồng bộ.')).toBeTruthy()
    expect(screen.queryByText(/đã ghi nhận/)).toBeNull()
  })

  // REQ-214
  it('phòng đang đồng bộ không hiện thông báo chờ và không còn nút thao tác', () => {
    const waiting = item(1, 'READY', [])
    waiting.sync = syncRequest()
    const resource = board()
    resource.data!.rooms = [waiting]
    render(<RoomBoardPage board={resource} />)

    const tile = screen.getByText('101').closest('li')!
    expect(tile.textContent).not.toContain('Chờ HotelOps')
    expect(tile.textContent).not.toContain('đang chờ')
    expect(tile.textContent).not.toContain('Không có thao tác')
    expect(within(tile).queryByRole('button')).toBeNull()
  })

  // REQ-214
  it('hiện lý do khi HotelOps từ chối và cho thao tác lại', () => {
    const rejected = item(1, 'READY', ['RESERVE'])
    rejected.sync = syncRequest({ status: 'REJECTED', errorCode: 'STALE_ROW_VERSION', resolvedAt: '2026-12-30T02:01:00Z' })
    const resource = board()
    resource.data!.rooms = [rejected]
    render(<RoomBoardPage board={resource} />)

    const tile = screen.getByText('101').closest('li')!
    expect(within(tile).getByText('HotelOps từ chối')).toBeTruthy()
    expect(within(tile).getByText(/Phòng vừa thay đổi trên HotelOps/)).toBeTruthy()
    expect(within(tile).getByRole('button', { name: 'Đặt phòng' })).toBeTruthy()
  })

  // REQ-204, AC-149
  it('đặt tên, đếm và lọc tình trạng phòng như HotelOps', () => {
    const maintenance = item(1, 'MAINTENANCE', [])
    maintenance.room.isBlocked = true
    const blockedStay = item(2, 'OCCUPIED', [])
    blockedStay.room.isBlocked = true
    blockedStay.room.secondaryReadiness = 'BLOCKED'
    const resource = board()
    resource.data!.rooms = [maintenance, blockedStay, item(3, 'NEEDS_CLEANING', [])]
    render(<RoomBoardPage board={resource} />)

    const chips = within(screen.getByRole('region', { name: 'Thống kê trạng thái phòng' })).getAllByRole('button')
    expect(chips.map((chip) => chip.textContent)).toEqual([
      'Tất cả3', 'Sẵn sàng0', 'Đã đặt0', 'Có khách1', 'Cần dọn dẹp1', 'Bảo trì2',
    ])
    const tile = screen.getByText('101').closest('li')!
    expect(within(tile).getByText('Bảo trì')).toBeTruthy()
    expect(within(tile).queryByText(/Khóa|Đang bảo trì/)).toBeNull()

    fireEvent.click(chips[5])
    expect(screen.getByText('2 / 3 phòng')).toBeTruthy()
  })

  // REQ-204, AC-151
  it('ghi chi tiết nhãn thứ hai của phòng có khách', () => {
    const cleaningStay = item(1, 'OCCUPIED', [])
    cleaningStay.room.secondaryReadiness = 'CLEANING_IN_PROGRESS'
    const resource = board()
    resource.data!.rooms = [cleaningStay]
    render(<RoomBoardPage board={resource} />)

    const tile = screen.getByText('101').closest('li')!
    expect(within(tile).getByText('Đang dọn phòng')).toBeTruthy()
    expect(within(tile).queryByText('Cần dọn dẹp')).toBeNull()
  })

  // REQ-209, AC-147
  it('khóa thao tác khi đang hiển thị dữ liệu cũ do mất kết nối', () => {
    render(<RoomBoardPage board={board(new ApiError('NETWORK_ERROR', '', null, 502))} />)
    expect((screen.getByRole('button', { name: 'Đặt phòng' }) as HTMLButtonElement).disabled).toBe(true)
  })

  // REQ-209
  it('khóa thao tác và báo khi HotelOps lâu chưa đẩy danh sách phòng', () => {
    const resource = board()
    resource.data!.stale = true
    render(<RoomBoardPage board={resource} />)
    expect(screen.getByText(/HotelOps đã lâu chưa cập nhật phòng/)).toBeTruthy()
    expect((screen.getByRole('button', { name: 'Đặt phòng' }) as HTMLButtonElement).disabled).toBe(true)
  })

  it('chỉ còn tiêu đề: không nút Làm mới, không dòng mô tả, không số lượt của phòng', () => {
    render(<RoomBoardPage board={board()} />)
    expect(screen.queryByRole('button', { name: 'Làm mới' })).toBeNull()
    expect(screen.queryByText(/Nhận, trả phòng và báo sự cố/)).toBeNull()
    expect(screen.queryByText(/Lượt/)).toBeNull()
  })
})
