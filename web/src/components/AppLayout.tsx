import { useState, type ReactNode } from 'react'
import { NavLink, Outlet } from 'react-router'
import { BedDouble, CalendarRange, Hotel, PanelLeftClose, PanelLeftOpen, Settings2 } from 'lucide-react'
import { useApp } from '../lib/app-context'
import { connectionMeta } from '../lib/hotelops'
import { TONE_STRIP } from '../lib/labels'

const NAV = [
  { to: '/', label: 'Room Board', icon: BedDouble, end: true },
  { to: '/bookings', label: 'Bookings', icon: CalendarRange, end: false },
]

function ModeIndicator({ compact = false }: { compact?: boolean }) {
  const { setting, settingError, hotelOps, hotelOpsError, openSettings } = useApp()
  const connection = setting?.mode === 'INTEGRATED' ? connectionMeta(hotelOps, hotelOpsError) : null
  const label = setting
    ? (connection?.label ?? 'Chạy độc lập')
    : settingError
      ? 'Mất kết nối API'
      : 'Đang tải…'
  const dot = setting
    ? connection
      ? TONE_STRIP[connection.tone]
      : 'bg-warn'
    : settingError
      ? 'bg-danger'
      : 'bg-line-strong'

  return (
    <button
      type="button"
      onClick={openSettings}
      className={`flex h-9 shrink-0 items-center gap-2 rounded-md border border-line bg-surface text-sm hover:bg-sunken pointer-coarse:h-11 ${
        compact ? 'w-full justify-center px-0' : 'px-3'
      }`}
      title={compact ? `${label} — mở cài đặt chế độ tích hợp` : 'Mở cài đặt chế độ tích hợp'}
      aria-label={compact ? `${label}, mở cài đặt` : undefined}
    >
      <span className={`size-2 rounded-full ${dot}`} aria-hidden />
      {!compact && <span className="font-medium whitespace-nowrap">{label}</span>}
      {!compact && <Settings2 className="size-4 text-subtle" aria-hidden />}
    </button>
  )
}

const COLLAPSE_KEY = 'booking-simulator.sidebar-collapsed'

function readCollapsed(): boolean {
  try {
    return localStorage.getItem(COLLAPSE_KEY) === '1'
  } catch {
    return false
  }
}

export function AppLayout() {
  const [collapsed, setCollapsed] = useState(readCollapsed)
  const toggle = () =>
    setCollapsed((value) => {
      try {
        localStorage.setItem(COLLAPSE_KEY, value ? '0' : '1')
      } catch {
        /* bỏ qua: chỉ mất ghi nhớ trạng thái */
      }
      return !value
    })

  return (
    <div className={`min-h-dvh lg:grid ${collapsed ? 'lg:grid-cols-[64px_1fr]' : 'lg:grid-cols-[232px_1fr]'}`}>
      <aside className="sticky top-0 z-20 border-b border-line bg-surface lg:h-dvh lg:border-r lg:border-b-0">
        <div className={`flex items-center justify-between gap-3 px-4 py-3 lg:py-5 ${collapsed ? 'lg:justify-center lg:px-0' : 'lg:px-5'}`}>
          <div className="flex items-center gap-2.5">
            <span className="grid size-8 place-items-center rounded-md bg-accent text-white">
              <Hotel className="size-4" aria-hidden />
            </span>
            <div className={`leading-tight ${collapsed ? 'lg:hidden' : ''}`}>
              <p className="font-semibold">Booking Simulator</p>
              <p className="hidden text-xs text-muted sm:block lg:block">Kiểm thử tích hợp HotelOps</p>
            </div>
          </div>
          <div className="lg:hidden">
            <ModeIndicator />
          </div>
        </div>
        <nav aria-label="Điều hướng chính" className="flex gap-1 overflow-x-auto px-3 pb-2 lg:flex-col lg:px-3 lg:pb-0 lg:overflow-visible">
          {NAV.map(({ to, label, icon: Icon, end }) => (
            <NavLink
              key={to}
              to={to}
              title={collapsed ? label : undefined}
              end={end}
              className={({ isActive }) =>
                `flex h-9 shrink-0 items-center gap-2.5 rounded-md px-3 ${collapsed ? 'lg:justify-center lg:px-0' : ''} text-sm font-medium transition-colors duration-150 pointer-coarse:h-11 ${
                  isActive ? 'bg-accent-soft text-accent-hover' : 'text-muted hover:bg-sunken hover:text-ink'
                }`
              }
            >
              <Icon className="size-4" aria-hidden />
              <span className={collapsed ? 'lg:sr-only' : ''}>{label}</span>
            </NavLink>
          ))}
        </nav>
        <div className="hidden px-3 pt-6 lg:block">
          <ModeIndicator compact={collapsed} />
        </div>
        <div className="hidden px-3 pt-3 lg:block">
          <button
            type="button"
            onClick={toggle}
            aria-expanded={!collapsed}
            aria-label={collapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
            title={collapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
            className={`flex h-9 w-full items-center gap-2.5 rounded-md text-sm text-muted hover:bg-sunken hover:text-ink ${
              collapsed ? 'justify-center' : 'px-3'
            }`}
          >
            {collapsed ? <PanelLeftOpen className="size-4" aria-hidden /> : <PanelLeftClose className="size-4" aria-hidden />}
            {!collapsed && <span className="font-medium">Thu gọn</span>}
          </button>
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
