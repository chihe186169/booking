import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: './e2e',
  // Các spec dùng chung một API và một database cô lập (cùng bộ phòng): chạy tuần tự để không tranh phòng.
  workers: 1,
  use: {
    baseURL: 'http://127.0.0.1:4173',
    headless: true,
  },
  webServer: {
    command: 'npm run preview -- --host 127.0.0.1 --port 4173 --strictPort',
    url: 'http://127.0.0.1:4173',
    reuseExistingServer: false,
    timeout: 60_000,
  },
})
