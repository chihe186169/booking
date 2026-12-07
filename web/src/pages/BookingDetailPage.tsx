import { ArrowLeft } from 'lucide-react'
import { Link, useParams, useSearchParams } from 'react-router'
import { PageHeader } from '../components/AppLayout'
import { BookingDetailBody } from '../components/BookingDetailDrawer'

/**
 * Trang chi tiết booking `/bookings/:bookingCode`; `?action=move` mở sẵn form chuyển phòng.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-045 #REQ-046
 */
export function BookingDetailPage() {
  const { bookingCode = '' } = useParams()
  const [params] = useSearchParams()
  return (
    <>
      <PageHeader
        title={`Booking ${bookingCode}`}
        description="Thông tin, thao tác hợp lệ và lịch sử trao đổi dữ liệu."
        actions={
          <Link
            to="/bookings"
            className="inline-flex h-9 items-center gap-1.5 rounded-md border border-line bg-surface px-3 text-sm font-medium hover:bg-sunken"
          >
            <ArrowLeft className="size-4" aria-hidden /> Danh sách booking
          </Link>
        }
      />
      <main className="mx-auto max-w-6xl min-w-0">
        <section aria-label={`Booking ${bookingCode}`}>
          <BookingDetailBody key={bookingCode} bookingCode={bookingCode} startMove={params.get('action') === 'move'} />
        </section>
      </main>
    </>
  )
}
