import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { api, toApiError } from './lib/api-client'
import { AppContext, type AppState, type Toast } from './lib/app-context'
import { useResource } from './lib/use-resource'
import { AppLayout } from './components/AppLayout'
import { SettingsPanel } from './components/SettingsPanel'
import { ToastViewport } from './components/ToastViewport'
import { RoomBoardPage } from './pages/RoomBoardPage'
import { BookingsPage } from './pages/BookingsPage'
import { BookingDetailPage } from './pages/BookingDetailPage'

const TOAST_MS = 6000
const HOTELOPS_STATUS_MS = 5000

function App() {
  const [dataVersion, setDataVersion] = useState(0)
  const [settingsOpen, setSettingsOpen] = useState(false)
  const [toasts, setToasts] = useState<Toast[]>([])
  const nextId = useRef(1)
  const setting = useResource(() => api.mode(), [dataVersion])
  const integrated = setting.data?.mode === 'INTEGRATED'
  const hotelOps = useResource(
    () => (integrated ? api.hotelOpsStatus() : Promise.resolve(null)),
    [dataVersion, integrated],
  )

  // Đọc lại trạng thái đồng bộ định kỳ; bỏ qua nhịp khi request trước chưa xong.
  const hotelOpsLoading = useRef(false)
  const reloadHotelOps = hotelOps.reload
  useEffect(() => {
    hotelOpsLoading.current = hotelOps.loading
  }, [hotelOps.loading])
  useEffect(() => {
    if (!integrated) return
    const timer = window.setInterval(() => {
      if (!hotelOpsLoading.current) reloadHotelOps()
    }, HOTELOPS_STATUS_MS)
    return () => window.clearInterval(timer)
  }, [integrated, reloadHotelOps])

  const dismiss = useCallback((id: number) => setToasts((list) => list.filter((t) => t.id !== id)), [])

  const notify = useCallback<AppState['notify']>(
    (toast) => {
      const id = nextId.current++
      setToasts((list) => [...list.slice(-3), { ...toast, id }])
      window.setTimeout(() => dismiss(id), TOAST_MS)
    },
    [dismiss],
  )

  const value = useMemo<AppState>(
    () => ({
      setting: setting.data,
      settingError: setting.error,
      hotelOps: integrated ? hotelOps.data : null,
      hotelOpsError: integrated ? hotelOps.error : null,
      dataVersion,
      refreshAll: () => setDataVersion((v) => v + 1),
      notify,
      notifyError: (error, fallbackTitle) => {
        const apiError = toApiError(error)
        notify({
          tone: 'error',
          title: fallbackTitle ? `${fallbackTitle}: ${apiError.title}` : apiError.title,
          detail: apiError.message,
        })
      },
      openSettings: () => setSettingsOpen(true),
    }),
    [setting.data, setting.error, integrated, hotelOps.data, hotelOps.error, dataVersion, notify],
  )

  return (
    <AppContext.Provider value={value}>
      <BrowserRouter>
        <Routes>
          <Route element={<AppLayout />}>
            <Route index element={<RoomBoardPage />} />
            <Route path="bookings" element={<BookingsPage />} />
            <Route path="bookings/:bookingCode" element={<BookingDetailPage />} />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Route>
        </Routes>
      </BrowserRouter>
      <SettingsPanel open={settingsOpen} onClose={() => setSettingsOpen(false)} />
      <ToastViewport toasts={toasts} onDismiss={dismiss} />
    </AppContext.Provider>
  )
}

export default App
