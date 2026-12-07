import { useRef, useState, type ReactNode } from 'react'
import {
  api,
  toApiError,
  type ApiError,
  type BookingCommandResult,
  type BookingInformation,
  type CheckInSupplementInput,
} from '../lib/api-client'
import { useApp } from '../lib/app-context'
import { decideCheckIn, missingFromError, type MissingCheckInInfo } from '../lib/check-in-flow'
import { describeCommandResult } from '../lib/command-result'
import { GuestIdDialog } from './GuestIdDialog'

interface Asking {
  bookingCode: string
  missing: MissingCheckInInfo
}

/**
 * Luồng "Nhận phòng" dùng chung cho Room Board, Bookings và Drawer: đủ giấy tờ/điện thoại thì nhận phòng ngay,
 * thiếu thì mở GuestIdDialog rồi gửi cùng request nhận phòng kèm phần bổ sung.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-131 #REQ-142
 */
export function useCheckIn(onDone?: (result: BookingCommandResult) => void): {
  start: (bookingCode: string, info?: BookingInformation) => Promise<void>
  busy: boolean
  error: ApiError | null
  dialog: ReactNode
} {
  const { notify, refreshAll, setting } = useApp()
  const [asking, setAsking] = useState<Asking | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const busyRef = useRef(false)

  const send = async (bookingCode: string, supplement?: CheckInSupplementInput) => {
    if (busyRef.current) return
    busyRef.current = true
    setBusy(true)
    setError(null)
    try {
      const result = await api.checkIn(bookingCode, supplement)
      notify(describeCommandResult('Nhận phòng', result, setting?.mode))
      setAsking(null)
      refreshAll()
      onDone?.(result)
    } catch (err) {
      const apiError = toApiError(err)
      const missing = supplement ? null : missingFromError(apiError)
      if (missing) {
        setAsking({ bookingCode, missing })
      } else if (supplement) {
        setError(apiError)
      } else {
        notify({ tone: 'error', title: `Nhận phòng: ${apiError.title}`, detail: apiError.message })
        setError(apiError)
      }
    } finally {
      busyRef.current = false
      setBusy(false)
    }
  }

  const start = async (bookingCode: string, info?: BookingInformation) => {
    if (busyRef.current) return
    setError(null)
    let known = info
    if (!known) {
      busyRef.current = true
      setBusy(true)
      try {
        known = (await api.booking(bookingCode)).information
      } catch (err) {
        const apiError = toApiError(err)
        notify({ tone: 'error', title: `Nhận phòng: ${apiError.title}`, detail: apiError.message })
        setError(apiError)
        return
      } finally {
        busyRef.current = false
        setBusy(false)
      }
    }
    const decision = decideCheckIn(known)
    if (decision.kind === 'ASK') setAsking({ bookingCode, missing: decision.missing })
    else await send(bookingCode)
  }

  const dialog = (
    <GuestIdDialog
      open={asking !== null}
      bookingCode={asking?.bookingCode ?? ''}
      missing={asking?.missing ?? { guestId: false, guestPhone: false }}
      saving={busy}
      error={error}
      onSubmit={(supplement) => asking && void send(asking.bookingCode, supplement)}
      onClose={() => {
        if (!busyRef.current) {
          setAsking(null)
          setError(null)
        }
      }}
    />
  )

  return { start, busy, error, dialog }
}
