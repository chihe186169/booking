import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// API Simulator chạy riêng; dev/preview chuyển tiếp /api tới địa chỉ cấu hình (mặc định launchSettings).
const apiTarget = process.env.BOOKING_SIMULATOR_API_URL ?? 'http://localhost:5220'
const proxy = { '/api': { target: apiTarget, changeOrigin: true } }

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: { proxy },
  preview: { proxy },
  test: {
    environment: 'jsdom',
    pool: 'vmThreads',
    include: ['src/**/*.test.{ts,tsx}'],
  },
})
