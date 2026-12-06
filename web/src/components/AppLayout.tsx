import type { ReactNode } from 'react'
import { NavLink, Outlet } from 'react-router'
import { ArrowLeftRight, BedDouble, CalendarRange, Hotel, Settings2 } from 'lucide-react'
import { useApp } from '../lib/app-context'

const NAV = [
  { to: '/', label: 'Room Board', icon: BedDouble, end: true },
  { to: '/bookings', label: 'Bookings', icon: CalendarRange, end: false },
  { to: '/integration', label: 'Integration Data', icon: ArrowLeftRight, end: false },
]

function ModeIndicator() {
  const { setting, settingError, openSettings } = useApp()
  const label = setting
    ? setting.mode === 'INTEGRATED'
      ? 'Tích hợp HotelOps'
      : 'Chạy độc lập'
    : settingError
      ? 'Mất kết nối API'
      : 'Đang tải…'
  const dot = setting
    ? setting.mode === 'INTEGRATED'
      ? 'bg-success'
      : 'bg-warn'
    : settingError
      ? 'bg-danger'
      : 'bg-line-strong'

  return (
    <button
      type="button"
      onClick={openSettings}
      className="flex h-9 shrink-0 items-center gap-2 rounded-md border border-line bg-surface px-3 text-sm hover:bg-sunken pointer-coarse:h-11"
      title="Mở cài đặt chế độ tích hợp"
    >
      <span className={`size-2 rounded-full ${dot}`} aria-hidden />
      <span className="font-medium whitespace-nowrap">{label}</span>
      <Settings2 className="size-4 text-subtle" aria-hidden />
    </button>
  )
}

export function AppLayout() {
  return (
    <div className="min-h-dvh lg:grid lg:grid-cols-[232px_1fr]">
      <aside className="sticky top-0 z-20 border-b border-line bg-surface lg:h-dvh lg:border-r lg:border-b-0">
        <div className="flex items-center justify-between gap-3 px-4 py-3 lg:px-5 lg:py-5">
          <div className="flex items-center gap-2.5">
            <span className="grid size-8 place-items-center rounded-md bg-accent text-white">
              <Hotel className="size-4" aria-hidden />
            </span>
            <div className="leading-tight">
              <p className="font-semibold">Booking Simulator</p>
              <p className="hidden text-xs text-muted sm:block lg:block">Kiểm thử tích hợp HotelOps</p>
            </div>
          </div>
          <div className="lg:hidden">
            <ModeIndicator />
          </div>
        </div>
        <nav aria-label="Điều hướng chính" className="flex gap-1 overflow-x-auto px-3 pb-2 lg:flex-col lg:px-3 lg:pb-0">
          {NAV.map(({ to, label, icon: Icon, end }) => (
            <NavLink
              key={to}
              to={to}
              end={end}
              className={({ isActive }) =>
                `flex h-9 shrink-0 items-center gap-2.5 rounded-md px-3 text-sm font-medium transition-colors duration-150 pointer-coarse:h-11 ${
                  isActive ? 'bg-accent-soft text-accent-hover' : 'text-muted hover:bg-sunken hover:text-ink'
                }`
              }
            >
              <Icon className="size-4" aria-hidden />
              {label}
            </NavLink>
          ))}
        </nav>
        <div className="hidden px-3 pt-6 lg:block">
          <ModeIndicator />
        </div>
      </aside>
      <main className="min-w-0 px-4 py-5 sm:px-6 lg:px-8 lg:py-7">
        <div className="mx-auto max-w-[1280px]">
          <Outlet />
        </div>
      </main>
    </div>
  )
}

export function PageHeader({
  title,
  description,
  actions,
}: {
  title: string
  description?: string
  actions?: ReactNode
}) {
  return (
    <header className="mb-5 flex flex-wrap items-end justify-between gap-3">
      <div>
        <h1 className="text-[1.375rem] leading-tight font-semibold">{title}</h1>
        {description && <p className="mt-1 text-sm text-muted">{description}</p>}
      </div>
      {actions && <div className="flex flex-wrap gap-2">{actions}</div>}
    </header>
  )
}
