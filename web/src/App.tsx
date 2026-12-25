import { useEffect, useRef } from 'react'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { api } from './lib/api-client'
import { useResource } from './lib/use-resource'
import { AppLayout } from './components/AppLayout'
import { RoomBoardPage } from './pages/RoomBoardPage'

const REFRESH_MS = 1000

/** @ears .sdd/features/booking-simulator/SPEC.md#REQ-203 */
function App() {
  const board = useResource(() => api.rooms(), [])

  // Đọc lại HotelOps định kỳ; bỏ qua nhịp khi request trước chưa xong.
  const loading = useRef(false)
  const reload = board.reload
  useEffect(() => {
    loading.current = board.loading
  }, [board.loading])
  useEffect(() => {
    const refresh = () => {
      if (!document.hidden && !loading.current) reload()
    }
    const timer = window.setInterval(refresh, REFRESH_MS)
    document.addEventListener('visibilitychange', refresh)
    return () => {
      window.clearInterval(timer)
      document.removeEventListener('visibilitychange', refresh)
    }
  }, [reload])

  return (
    <BrowserRouter>
      <Routes>
        <Route element={<AppLayout error={board.error} connected={board.data !== null} />}>
          <Route index element={<RoomBoardPage board={board} />} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
      </Routes>
    </BrowserRouter>
  )
}

export default App
