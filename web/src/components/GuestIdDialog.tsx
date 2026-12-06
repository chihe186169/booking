import { useRef, useState, type FormEvent } from 'react'
import { BedDouble } from 'lucide-react'
import type { ApiError, CheckInSupplementInput } from '../lib/api-client'
import { trimToNull, validateCheckInSupplement, type FieldErrors } from '../lib/booking-validation'
import type { MissingCheckInInfo } from '../lib/check-in-flow'
import { inputClass, labelClass } from '../lib/styles'
import { Button } from './Button'
import { InlineError } from './Feedback'
import { Modal } from './Modal'

/** Request bổ sung chỉ chứa ô còn thiếu, đã cắt khoảng trắng; không gửi lại dữ liệu đã có. */
export function buildSupplement(
  input: { guestIdNumber: string; guestPhone: string },
  missing: MissingCheckInInfo,
): CheckInSupplementInput {
  const supplement: CheckInSupplementInput = {}
  if (missing.guestId) supplement.guestIdNumber = trimToNull(input.guestIdNumber) ?? undefined
  if (missing.guestPhone) supplement.guestPhone = trimToNull(input.guestPhone) ?? undefined
  return supplement
}

/**
 * Hộp thoại bổ sung giấy tờ/điện thoại trước khi nhận phòng; chỉ hiện ô còn thiếu và gửi cùng request nhận phòng.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-131 #REQ-142
 */
export function GuestIdDialog({
  open,
  bookingCode,
  missing,
  saving,
  error,
  onSubmit,
  onClose,
}: {
  open: boolean
  bookingCode: string
  missing: MissingCheckInInfo
  saving: boolean
  error: ApiError | null
  onSubmit: (supplement: CheckInSupplementInput) => void
  onClose: () => void
}) {
  return (
    <Modal
      open={open}
      onClose={onClose}
      size="sm"
      title="Bổ sung thông tin nhận phòng"
      description={`Booking ${bookingCode} cần đủ giấy tờ và số điện thoại trước khi nhận phòng.`}
    >
      {open && (
        <GuestIdForm
          key={`${bookingCode}:${missing.guestId}:${missing.guestPhone}`}
          missing={missing}
          saving={saving}
          error={error}
          onSubmit={onSubmit}
          onClose={onClose}
        />
      )}
    </Modal>
  )
}

function GuestIdForm({
  missing,
  saving,
  error,
  onSubmit,
  onClose,
}: {
  missing: MissingCheckInInfo
  saving: boolean
  error: ApiError | null
  onSubmit: (supplement: CheckInSupplementInput) => void
  onClose: () => void
}) {
  const [guestIdNumber, setGuestIdNumber] = useState('')
  const [guestPhone, setGuestPhone] = useState('')
  const [touched, setTouched] = useState(false)
  const sentRef = useRef(false)

  const errors: FieldErrors = validateCheckInSupplement({ guestIdNumber, guestPhone }, missing)
  const shown = touched ? errors : {}

  const submit = (e: FormEvent) => {
    e.preventDefault()
    if (saving || sentRef.current) return
    setTouched(true)
    if (Object.keys(errors).length > 0) return
    onSubmit(buildSupplement({ guestIdNumber, guestPhone }, missing))
  }

  return (
    <form noValidate onSubmit={submit} className="space-y-4">
      {missing.guestId && (
        <div>
          <label className={labelClass} htmlFor="gi-id">
            CCCD / hộ chiếu
          </label>
          <input
            id="gi-id"
            className={`${inputClass} num`}
            value={guestIdNumber}
            autoComplete="off"
            onChange={(e) => setGuestIdNumber(e.target.value)}
          />
          {shown.guestIdNumber && (
            <p className="mt-1 text-xs text-danger" role="alert">
              {shown.guestIdNumber}
            </p>
          )}
        </div>
      )}
      {missing.guestPhone && (
        <div>
          <label className={labelClass} htmlFor="gi-phone">
            Số điện thoại
          </label>
          <input
            id="gi-phone"
            type="tel"
            inputMode="tel"
            className={`${inputClass} num`}
            value={guestPhone}
            autoComplete="off"
            onChange={(e) => setGuestPhone(e.target.value)}
          />
          {shown.guestPhone && (
            <p className="mt-1 text-xs text-danger" role="alert">
              {shown.guestPhone}
            </p>
          )}
        </div>
      )}
      <InlineError error={error} />
      <div className="flex justify-end gap-2 border-t border-line pt-4">
        <Button type="button" onClick={onClose} disabled={saving}>
          Hủy
        </Button>
        <Button
          type="submit"
          variant="primary"
          loading={saving}
          icon={<BedDouble className="size-4" aria-hidden />}
        >
          Nhận phòng
        </Button>
      </div>
    </form>
  )
}
