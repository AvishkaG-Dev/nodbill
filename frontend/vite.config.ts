import tailwindcss from '@tailwindcss/vite'
import { tanstackRouter } from '@tanstack/router-plugin/vite'
import react from '@vitejs/plugin-react'
import { fileURLToPath } from 'node:url'
import { loadEnv } from 'vite'
import { defineConfig } from 'vitest/config'

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  const api = env.API_URL || (mode === 'e2e' ? 'http://localhost:5081' : 'http://localhost:5080')
  return {
    // The router plugin must come before the React plugin.
    plugins: [tanstackRouter({ target: 'react', autoCodeSplitting: true }), react(), tailwindcss()],
    resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
    server: { proxy: { '/api': api } },
    test: { environment: 'jsdom', setupFiles: './tests/setup.ts', include: ['src/**/*.test.{ts,tsx}'], css: false },
  }
})
