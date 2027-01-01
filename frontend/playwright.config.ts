import { defineConfig, devices } from '@playwright/test'

export default defineConfig({
  testDir: 'e2e',
  // One shared sample database, so one test at a time.
  workers: 1,
  timeout: 30_000,
  use: { baseURL: 'http://localhost:5174', trace: 'retain-on-failure', channel: process.env.CI ? undefined : 'msedge' },
  projects: [{ name: 'desktop', use: { ...devices['Desktop Edge'], viewport: { width: 1440, height: 900 }, channel: process.env.CI ? undefined : 'msedge' } }],
  webServer: [
    { command: 'powershell -NoProfile -ExecutionPolicy Bypass -File ../scripts/test-host.ps1', url: 'http://localhost:5081/health/ready', timeout: 120_000 },
    { command: 'pnpm dev:test', url: 'http://localhost:5174' },
  ],
})
