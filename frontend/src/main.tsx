import '@/styles/globals.css'
import { QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider } from '@tanstack/react-router'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { Toaster } from 'sonner'
import { LoadError } from '@/components/common/states'
import { connectAuth } from '@/lib/api/client'
import { createAuth } from '@/lib/auth/create-auth'
import { createQueryClient } from '@/lib/query/query-client'
import { ThemeProvider } from '@/providers/theme-provider'
import { createAppRouter } from './router'

const element = document.getElementById('root')
if (!element) throw new Error('The page has no root element.')
const root = createRoot(element)

try {
  const auth = await createAuth()
  connectAuth(auth)
  const queryClient = createQueryClient()
  const router = createAppRouter({ queryClient, auth })
  root.render(
    <StrictMode>
      {auth.wrap(
        <QueryClientProvider client={queryClient}>
          <ThemeProvider>
            <RouterProvider router={router} />
            <Toaster position="bottom-center" toastOptions={{ style: { background: 'var(--surface)', color: 'var(--ink)', borderColor: 'var(--line)', fontFamily: 'inherit', fontSize: 16 } }} />
          </ThemeProvider>
        </QueryClientProvider>,
      )}
    </StrictMode>,
  )
} catch (error) {
  root.render(<div className="mx-auto max-w-[560px] px-4 py-16"><LoadError error={error} onRetry={() => window.location.reload()} /></div>)
}
