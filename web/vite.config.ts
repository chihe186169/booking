import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// API Simulator chạy riêng; dev/preview chuyển tiếp /api tới địa chỉ cấu hình (mặc định launchSettings).
const apiTarget = process.env.BOOKING_SIMULATOR_API_URL ?? 'http://localhost:5220'
const proxy = { '/api': { target: apiTarget, changeOrigin: true } }

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  // 5173 là cổng web HotelOps; cố định cổng riêng để hai web khởi động theo thứ tự nào cũng được.
  server: { proxy, port: 5174, strictPort: true },
  preview: { proxy },
  test: {
    environment: 'jsdom',
    pool: 'vmThreads',
    include: ['src/**/*.test.{ts,tsx}'],
  },
})
