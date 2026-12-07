import { useRef, useState, type FormEvent, type ReactNode } from 'react'
import { CalendarPlus, UserRoundPlus } from 'lucide-react'
import {
  api,
  RESERVATION_CHANNELS,
  toApiError,
  type ApiError,
  type BookingChannel,
  type ReservationInput,
  type RoomCatalog,
  type WalkInInput,
} from '../lib/api-client'
import { useApp } from '../lib/app-context'
import { describeCommandResult } from '../lib/command-result'
import {
  DEFAULT_ARRIVAL_TIME,
  DEFAULT_DEPARTURE_TIME,
  isOtaChannel,
  trimToNull,
  validateBookingForm,
  type BookingFormField,
  type BookingFormValues,
  type FieldErrors,
} from '../lib/booking-validation'
import {
  addDaysIso,
  BOOKING_CHANNEL_LABEL,
  formatVnd,
  NO_INFORMATION,
  SIMULATED_LABEL,
  todayIso,
} from '../lib/labels'
import { inputClass, labelClass } from '../lib/styles'
import { useResource } from '../lib/use-resource'
import { Button } from './Button'
import { InlineError, LoadingState } from './Feedback'
import { Modal } from './Modal'

export type BookingFormKind = 'reservation' | 'walk-in'

/** Giá trị form ở dạng chuỗi như người dùng nhập; chuyển sang số khi kiểm tra và gửi. */
export interface FormState {
  guestName: string
  guestPhone: string
  guestEmail: string
  guestIdNumber: string
  bookingChannel: BookingChannel
  otaReference: string
  adultCount: string
  childCount: string
  branchCode: string
  roomTypeCode: string
  roomCode: string
  checkInDate: string
  checkOutDate: string
  expectedArrivalTime: string
  expectedDepartureTime: string
  depositAmount: string
  note: string
}

/**
 * Giá trị mặc định của popup; prefill chi nhánh, loại phòng và phòng từ Room Board nếu phòng có trong danh mục.
 * Walk-in: nhận hôm nay, trả ngày mai, giờ trả 12:00, kênh cố định `DIRECT_WALK_IN`.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-140
 */
export function createInitialState(
  kind: BookingFormKind,
  today: string,
  catalog: Pick<RoomCatalog, 'branches' | 'roomTypes' | 'rooms'>,
  initialRoom: string,
  initialBranch = '',
): FormState {
  const prefill = catalog.rooms.find(
    (room) => room.roomCode === initialRoom && (!initialBranch || room.branchCode === initialBranch),
  )
  return {
    guestName: '',
    guestPhone: '',
    guestEmail: '',
    guestIdNumber: '',
    bookingChannel: kind === 'walk-in' ? 'DIRECT_WALK_IN' : 'WALK_UP_HOTLINE',
    otaReference: '',
    adultCount: '1',
    childCount: '0',
    branchCode: prefill?.branchCode ?? catalog.branches[0] ?? '',
    roomTypeCode: prefill?.roomTypeCode ?? catalog.roomTypes[0]?.roomTypeCode ?? '',
    roomCode: prefill?.roomCode ?? '',
    checkInDate: today,
    checkOutDate: addDaysIso(today, 1),
    expectedArrivalTime: kind === 'walk-in' ? '' : DEFAULT_ARRIVAL_TIME,
    expectedDepartureTime: DEFAULT_DEPARTURE_TIME,
    depositAmount: '',
    note: '',
  }
}

/** Đổi kênh: mã OTA chỉ giữ lại khi kênh mới là Booking.com/Agoda. */
export function applyChannel(state: FormState, channel: BookingChannel): FormState {
  return { ...state, bookingChannel: channel, otaReference: isOtaChannel(channel) ? state.otaReference : '' }
}

const toInt = (raw: string) => (raw.trim() === '' ? Number.NaN : Number(raw))

export function toFormValues(state: FormState): BookingFormValues {
  const deposit = trimToNull(state.depositAmount)
  return {
    guestName: state.guestName,
    guestPhone: state.guestPhone,
    guestEmail: state.guestEmail,
    guestIdNumber: state.guestIdNumber,
    bookingChannel: state.bookingChannel,
    otaReference: state.otaReference,
    adultCount: toInt(state.adultCount),
    childCount: toInt(state.childCount),
    checkInDate: state.checkInDate,
    checkOutDate: state.checkOutDate,
    expectedArrivalTime: state.expectedArrivalTime,
    expectedDepartureTime: state.expectedDepartureTime,
    roomCode: state.roomCode,
    depositAmount: deposit === null ? null : Number(deposit),
    note: state.note,
  }
}

const optional = (raw: string) => trimToNull(raw) ?? undefined

/**
 * Request gửi backend. Không có đơn giá, số đêm hay tổng tiền: backend tự tính.
 * Walk-in không gửi ngày nhận, giờ đến; kênh luôn do backend đặt.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-125
 */
export function buildBookingRequest(state: FormState, kind: BookingFormKind): ReservationInput | WalkInInput {
  const values = toFormValues(state)
  const common = {
    roomCode: state.roomCode,
    branchCode: optional(state.branchCode),
    roomTypeCode: optional(state.roomTypeCode),
    guestName: state.guestName.trim(),
    guestPhone: optional(state.guestPhone),
    guestEmail: optional(state.guestEmail),
    guestIdNumber: optional(state.guestIdNumber),
    otaReference: isOtaChannel(state.bookingChannel) ? optional(state.otaReference) : undefined,
    adultCount: values.adultCount,
    childCount: values.childCount,
    checkOutDate: state.checkOutDate,
    expectedDepartureTime: optional(state.expectedDepartureTime),
    depositAmount: values.depositAmount ?? undefined,
    note: optional(state.note),
  }
  if (kind === 'walk-in') return common
  return {
    ...common,
    bookingChannel: state.bookingChannel,
    checkInDate: state.checkInDate,
    expectedArrivalTime: optional(state.expectedArrivalTime),
  }
}

export type SubmitDecision = 'IGNORE_DUPLICATE' | 'SHOW_ERRORS' | 'SEND'

/** Chặn gửi trùng khi đang lưu; chỉ gửi khi không còn lỗi client. */
export function decideSubmit(saving: boolean, errors: FieldErrors): SubmitDecision {
  if (saving) return 'IGNORE_DUPLICATE'
  return Object.keys(errors).length > 0 ? 'SHOW_ERRORS' : 'SEND'
}

const SERVER_FIELD_BY_CODE: Record<string, BookingFormField> = {
  GUEST_ID_REQUIRED: 'guestIdNumber',
  ROOM_RATE_NOT_CONFIGURED: 'roomCode',
  BOOKING_OVERLAP: 'roomCode',
  ROOM_NOT_READY: 'roomCode',
  ROOM_BLOCKED: 'roomCode',
  ROOM_NOT_FOUND: 'roomCode',
  GUEST_COUNT_EXCEEDS_CAPACITY: 'adultCount',
  INVALID_DATE_RANGE: 'checkOutDate',
}

const FIELD_IN_MESSAGE = /Trường (\w+) không hợp lệ/

const KNOWN_FIELDS: readonly BookingFormField[] = [
  'guestName',
  'guestPhone',
  'guestEmail',
  'guestIdNumber',
  'bookingChannel',
  'otaReference',
  'adultCount',
  'childCount',
  'checkInDate',
  'checkOutDate',
  'expectedArrivalTime',
  'expectedDepartureTime',
  'roomCode',
  'depositAmount',
  'note',
]

/** Gắn lỗi backend vào đúng trường; không xác định được thì trả `null` để hiện lỗi chung. */
export function serverErrorField(error: Pick<ApiError, 'code' | 'message'>): BookingFormField | null {
  const byCode = SERVER_FIELD_BY_CODE[error.code]
  if (byCode) return byCode
  const named = FIELD_IN_MESSAGE.exec(error.message)?.[1]
  return KNOWN_FIELDS.find((field) => field === named) ?? null
}

/**
 * Popup tạo Reservation hoặc Walk-in dùng chung: năm nhóm thông tin, phòng chọn từ API theo chi nhánh,
 * loại phòng và khoảng ngày. Kiểm tra client chỉ hỗ trợ người dùng; backend vẫn là nơi quyết định.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-099 #REQ-139 #REQ-140 #REQ-141 #REQ-142
 */
export function BookingFormModal({
  kind,
  initialRoom,
  initialBranch,
  onClose,
  onCreated,
}: {
  kind: BookingFormKind | null
  initialRoom: string
  initialBranch: string
  onClose: () => void
  onCreated: (bookingCode: string) => void
}) {
  return (
    <Modal
      open={kind !== null}
      onClose={onClose}
      title={kind === 'walk-in' ? 'Walk-in: nhận phòng ngay' : 'Đặt phòng trước'}
      description={
        kind === 'walk-in'
          ? 'Khách đến trực tiếp, booking chuyển ngay sang Đang lưu trú. Bắt buộc có CCCD/hộ chiếu.'
          : 'Tạo booking ở trạng thái Đã đặt. Server kiểm tra trùng lịch, sức chứa và đơn giá.'
      }
      size="xl"
    >
      {kind && (
        <BookingFormLoader
          key={`${kind}:${initialBranch}:${initialRoom}`}
          kind={kind}
          initialRoom={initialRoom}
          initialBranch={initialBranch}
          onClose={onClose}
          onCreated={onCreated}
        />
      )}
    </Modal>
  )
}

function BookingFormLoader(props: {
  kind: BookingFormKind
  initialRoom: string
  initialBranch: string
  onClose: () => void
  onCreated: (bookingCode: string) => void
}) {
  const catalog = useResource(() => api.getRoomCatalog(), [])
  if (!catalog.data) {
    return catalog.error ? <InlineError error={catalog.error} /> : <LoadingState label="Đang tải danh mục phòng…" />
  }
  return <BookingForm {...props} catalog={catalog.data} />
}

function BookingForm({
  kind,
  initialRoom,
  initialBranch,
  catalog,
  onClose,
  onCreated,
}: {
  kind: BookingFormKind
  initialRoom: string
  initialBranch: string
  catalog: RoomCatalog
  onClose: () => void
  onCreated: (bookingCode: string) => void
}) {
  const { notify, refreshAll, setting } = useApp()
  const today = todayIso()
  const [state, setState] = useState<FormState>(() =>
    createInitialState(kind, today, catalog, initialRoom, initialBranch),
  )
  const [touched, setTouched] = useState(false)
  const [saving, setSaving] = useState(false)
  const savingRef = useRef(false)
  const [serverError, setServerError] = useState<ApiError | null>(null)
  const [serverField, setServerField] = useState<BookingFormField | null>(null)

  const isWalkIn = kind === 'walk-in'
  const checkIn = isWalkIn ? today : state.checkInDate
  const values = toFormValues(state)
  const guestCount =
    Number.isInteger(values.adultCount) && Number.isInteger(values.childCount) && values.adultCount >= 1 && values.childCount >= 0
      ? values.adultCount + values.childCount
      : undefined
  const rangeValid = Boolean(checkIn) && Boolean(state.checkOutDate) && state.checkOutDate > checkIn

  const availability = useResource(
    () =>
      rangeValid && state.branchCode && state.roomTypeCode
        ? api.getAvailableRooms({
            branchCode: state.branchCode,
            roomTypeCode: state.roomTypeCode,
            checkInDate: isWalkIn ? undefined : checkIn,
            checkOutDate: state.checkOutDate,
            guestCount,
            mode: isWalkIn ? 'WALK_IN' : 'RESERVATION',
          })
        : Promise.resolve(null),
    [rangeValid, state.branchCode, state.roomTypeCode, checkIn, state.checkOutDate, guestCount, isWalkIn],
  )

  const roomOptions = availability.data?.rooms ?? []
  const selectedRoom = roomOptions.find((room) => room.roomCode === state.roomCode)
  const effectiveRoomCode = selectedRoom ? state.roomCode : ''
  const capacity =
    catalog.rooms.find((room) => room.branchCode === state.branchCode && room.roomCode === effectiveRoomCode)
      ?.capacity ?? null
  const branchLabel = (code: string) => catalog.rooms.find((room) => room.branchCode === code)?.branchName ?? code
  const typeLabel = (code: string) => catalog.rooms.find((room) => room.roomTypeCode === code)?.roomTypeName || code
  const expectedTotal = selectedRoom?.expectedTotal ?? null

  const errors = validateBookingForm({ ...values, roomCode: effectiveRoomCode }, isWalkIn ? 'WALK_IN' : 'RESERVATION', {
    today,
    capacity,
    expectedTotal,
  })
  const shownErrors: FieldErrors = {
    ...(touched ? errors : {}),
    ...(serverField && serverError ? { [serverField]: serverError.message } : {}),
  }

  const set = <K extends keyof FormState>(field: K, value: FormState[K]) => {
    setState((s) => ({ ...s, [field]: value }))
    if (serverField === field) setServerField(null)
  }
  const roomTypes = catalog.roomTypes

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const decision = decideSubmit(savingRef.current, errors)
    if (decision === 'IGNORE_DUPLICATE') return
    setTouched(true)
    if (decision === 'SHOW_ERRORS') return
    savingRef.current = true
    setSaving(true)
    setServerError(null)
    setServerField(null)
    try {
      const request = buildBookingRequest({ ...state, roomCode: effectiveRoomCode }, kind)
      const result = isWalkIn
        ? await api.walkIn(request as WalkInInput)
        : await api.createReservation(request as ReservationInput)
      notify(describeCommandResult(isWalkIn ? 'Walk-in' : 'Đặt phòng', result, setting?.mode))
      refreshAll()
      onCreated(result.bookingCode)
    } catch (err) {
      const apiError = toApiError(err)
      setServerError(apiError)
      setServerField(serverErrorField(apiError))
    } finally {
      savingRef.current = false
      setSaving(false)
    }
  }

  const noRooms = rangeValid && !availability.loading && availability.data !== null && roomOptions.length === 0

  return (
    <form noValidate onSubmit={submit} className="space-y-5" aria-busy={saving}>
      <div className="grid gap-5 md:grid-cols-2">
        <div className="space-y-5">
          <Group title="1. Thông tin khách">
            <Field label="Họ tên" htmlFor="bf-guest" error={shownErrors.guestName} required>
              <input
                id="bf-guest"
                className={inputClass}
                value={state.guestName}
                autoComplete="off"
                onChange={(e) => set('guestName', e.target.value)}
              />
            </Field>
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label="Số điện thoại" htmlFor="bf-phone" error={shownErrors.guestPhone} required>
                <input
                  id="bf-phone"
                  type="tel"
                  inputMode="tel"
                  className={`${inputClass} num`}
                  value={state.guestPhone}
                  autoComplete="off"
                  onChange={(e) => set('guestPhone', e.target.value)}
                />
              </Field>
              <Field label="Email (không bắt buộc)" htmlFor="bf-email" error={shownErrors.guestEmail}>
                <input
                  id="bf-email"
                  type="email"
                  className={inputClass}
                  value={state.guestEmail}
                  autoComplete="off"
                  onChange={(e) => set('guestEmail', e.target.value)}
                />
              </Field>
            </div>
            <Field
              label={isWalkIn ? 'CCCD / hộ chiếu' : 'CCCD / hộ chiếu (không bắt buộc)'}
              htmlFor="bf-id"
              error={shownErrors.guestIdNumber}
              required={isWalkIn}
            >
              <input
                id="bf-id"
                className={`${inputClass} num`}
                value={state.guestIdNumber}
                autoComplete="off"
                onChange={(e) => set('guestIdNumber', e.target.value)}
              />
            </Field>
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label="Người lớn" htmlFor="bf-adults" error={shownErrors.adultCount} required>
                <input
                  id="bf-adults"
                  type="number"
                  min={1}
                  className={`${inputClass} num`}
                  value={state.adultCount}
                  onChange={(e) => set('adultCount', e.target.value)}
                />
              </Field>
              <Field label="Trẻ em" htmlFor="bf-children" error={shownErrors.childCount}>
                <input
                  id="bf-children"
                  type="number"
                  min={0}
                  className={`${inputClass} num`}
                  value={state.childCount}
                  onChange={(e) => set('childCount', e.target.value)}
                />
              </Field>
            </div>
          </Group>

          <Group title="2. Nguồn đặt">
            {isWalkIn ? (
              <div>
                <span className={labelClass}>Nguồn</span>
                <p className="flex h-9 items-center text-sm" data-testid="walk-in-channel">
                  {BOOKING_CHANNEL_LABEL.DIRECT_WALK_IN}
                </p>
              </div>
            ) : (
              <>
                <Field label="Kênh đặt" htmlFor="bf-channel" error={shownErrors.bookingChannel}>
                  <select
                    id="bf-channel"
                    className={inputClass}
                    value={state.bookingChannel}
                    onChange={(e) => setState((s) => applyChannel(s, e.target.value as BookingChannel))}
                  >
                    {RESERVATION_CHANNELS.map((channel) => (
                      <option key={channel} value={channel}>
                        {BOOKING_CHANNEL_LABEL[channel]}
                      </option>
                    ))}
                  </select>
                </Field>
                {isOtaChannel(state.bookingChannel) && (
                  <Field label="Mã đặt phòng OTA (không bắt buộc)" htmlFor="bf-ota" error={shownErrors.otaReference}>
                    <input
                      id="bf-ota"
                      className={inputClass}
                      value={state.otaReference}
                      autoComplete="off"
                      onChange={(e) => set('otaReference', e.target.value)}
                    />
                  </Field>
                )}
              </>
            )}
          </Group>
        </div>

        <div className="space-y-5">
          <Group title="3. Phòng và lưu trú">
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label="Chi nhánh" htmlFor="bf-branch">
                <select
                  id="bf-branch"
                  className={inputClass}
                  value={state.branchCode}
                  onChange={(e) => set('branchCode', e.target.value)}
                >
                  {catalog.branches.map((branch) => (
                    <option key={branch} value={branch}>
                      {branchLabel(branch)}
                    </option>
                  ))}
                </select>
              </Field>
              <Field label="Loại phòng" htmlFor="bf-type">
                <select
                  id="bf-type"
                  className={inputClass}
                  value={state.roomTypeCode}
                  onChange={(e) => set('roomTypeCode', e.target.value)}
                >
                  {roomTypes.map((type) => (
                    <option key={type.roomTypeCode} value={type.roomTypeCode}>
                      {typeLabel(type.roomTypeCode)} · tối đa {type.maxCapacity} khách
                    </option>
                  ))}
                </select>
              </Field>
            </div>
            <div className="grid gap-3 sm:grid-cols-2">
              {isWalkIn ? (
                <div>
                  <span className={labelClass}>Ngày nhận phòng</span>
                  <p className="num flex h-9 items-center text-sm">Hôm nay ({today})</p>
                </div>
              ) : (
                <Field label="Ngày nhận phòng" htmlFor="bf-in" error={shownErrors.checkInDate} required>
                  <input
                    id="bf-in"
                    type="date"
                    min={today}
                    className={`${inputClass} num`}
                    value={state.checkInDate}
                    onChange={(e) => set('checkInDate', e.target.value)}
                  />
                </Field>
              )}
              <Field label="Ngày trả phòng" htmlFor="bf-out" error={shownErrors.checkOutDate} required>
                <input
                  id="bf-out"
                  type="date"
                  min={addDaysIso(checkIn || today, 1)}
                  className={`${inputClass} num`}
                  value={state.checkOutDate}
                  onChange={(e) => set('checkOutDate', e.target.value)}
                />
              </Field>
            </div>
            <div className="grid gap-3 sm:grid-cols-2">
              {!isWalkIn && (
                <Field label="Giờ đến dự kiến" htmlFor="bf-arrival" error={shownErrors.expectedArrivalTime}>
                  <input
                    id="bf-arrival"
                    type="time"
                    className={`${inputClass} num`}
                    value={state.expectedArrivalTime}
                    onChange={(e) => set('expectedArrivalTime', e.target.value)}
                  />
                </Field>
              )}
              <Field label="Giờ trả dự kiến" htmlFor="bf-departure" error={shownErrors.expectedDepartureTime}>
                <input
                  id="bf-departure"
                  type="time"
                  className={`${inputClass} num`}
                  value={state.expectedDepartureTime}
                  onChange={(e) => set('expectedDepartureTime', e.target.value)}
                />
              </Field>
            </div>
            <Field label="Phòng" htmlFor="bf-room" error={shownErrors.roomCode} required>
              <select
                id="bf-room"
                className={inputClass}
                value={effectiveRoomCode}
                disabled={availability.loading && !availability.data}
                onChange={(e) => set('roomCode', e.target.value)}
              >
                <option value="">— Chọn phòng —</option>
                {roomOptions.map((room) => (
                  <option key={room.roomId} value={room.roomCode}>
                    {room.roomCode} · tầng {room.floor} · {room.capacity} khách
                  </option>
                ))}
              </select>
              {availability.error && <InlineError error={availability.error} />}
              {noRooms && (
                <p className="mt-1 text-xs text-warn" role="status">
                  Không có phòng {typeLabel(state.roomTypeCode)} trống tại {branchLabel(state.branchCode)} cho khoảng ngày và số khách này.
                </p>
              )}
            </Field>
          </Group>

          <Group title={`4. Tài chính (${SIMULATED_LABEL})`}>
            <dl className="grid grid-cols-3 gap-3 text-sm" data-testid="booking-finance">
              <div>
                <dt className={labelClass}>Đơn giá/đêm</dt>
                <dd className="num">{selectedRoom ? formatVnd(selectedRoom.nightlyRate) : NO_INFORMATION}</dd>
              </div>
              <div>
                <dt className={labelClass}>Số đêm</dt>
                <dd className="num">{selectedRoom ? selectedRoom.nights : '—'}</dd>
              </div>
              <div>
                <dt className={labelClass}>Tổng dự kiến</dt>
                <dd className="num font-medium">{selectedRoom ? formatVnd(selectedRoom.expectedTotal) : '—'}</dd>
              </div>
            </dl>
            <Field label="Tiền cọc (VND, không bắt buộc)" htmlFor="bf-deposit" error={shownErrors.depositAmount}>
              <input
                id="bf-deposit"
                type="number"
                min={0}
                step={1000}
                className={`${inputClass} num`}
                value={state.depositAmount}
                onChange={(e) => set('depositAmount', e.target.value)}
              />
            </Field>
          </Group>
        </div>
      </div>

      <Group title="5. Ghi chú">
        <Field label="Ghi chú (không bắt buộc)" htmlFor="bf-note" error={shownErrors.note}>
          <textarea
            id="bf-note"
            rows={2}
            className={`${inputClass} h-auto py-2`}
            value={state.note}
            onChange={(e) => set('note', e.target.value)}
          />
        </Field>
      </Group>

      {!serverField && <InlineError error={serverError} />}

      <div className="flex justify-end gap-2 border-t border-line pt-4">
        <Button type="button" onClick={onClose} disabled={saving}>
          Đóng
        </Button>
        <Button
          type="submit"
          variant="primary"
          loading={saving}
          icon={
            isWalkIn ? <UserRoundPlus className="size-4" aria-hidden /> : <CalendarPlus className="size-4" aria-hidden />
          }
        >
          {isWalkIn ? 'Nhận phòng ngay' : 'Tạo đặt phòng'}
        </Button>
      </div>
    </form>
  )
}

function Group({ title, children }: { title: string; children: ReactNode }) {
  return (
    <fieldset className="min-w-0 space-y-3 rounded-lg border border-line p-4">
      <legend className="px-1 text-sm font-semibold">{title}</legend>
      {children}
    </fieldset>
  )
}

function Field({
  label,
  htmlFor,
  error,
  required,
  children,
}: {
  label: string
  htmlFor: string
  error?: string
  required?: boolean
  children: ReactNode
}) {
  return (
    <div className="min-w-0">
      <label className={labelClass} htmlFor={htmlFor}>
        {label}
        {required && (
          <span className="text-danger" aria-hidden>
            {' '}
            *
          </span>
        )}
      </label>
      {children}
      {error && (
        <p className="mt-1 text-xs text-danger" role="alert">
          {error}
        </p>
      )}
    </div>
  )
}
