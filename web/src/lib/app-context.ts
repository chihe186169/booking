import { createContext, useContext } from 'react'
import type { ApiError, HotelOpsStatus, IntegrationSetting } from './api-client'

export type ToastTone = 'success' | 'error' | 'info'

export interface Toast {
  id: number
  tone: ToastTone
  title: string
  detail?: string
}

export interface AppState {
  /** Cấu hình tích hợp hiện tại; null khi chưa tải được. */
  setting: IntegrationSetting | null
  settingError: ApiError | null
  /** Trạng thái đồng bộ HotelOps; null khi chạy độc lập hoặc chưa tải được. */
  hotelOps: HotelOpsStatus | null
  hotelOpsError: ApiError | null
  /** Tăng sau reset/đổi chế độ để mọi màn hình tải lại dữ liệu. */
  dataVersion: number
  refreshAll: () => void
  notify: (toast: Omit<Toast, 'id'>) => void
  notifyError: (error: unknown, fallbackTitle?: string) => void
  openSettings: () => void
}

export const AppContext = createContext<AppState | null>(null)

export function useApp(): AppState {
  const ctx = useContext(AppContext)
  if (!ctx) throw new Error('useApp phải dùng bên trong AppContext.Provider')
  return ctx
}
