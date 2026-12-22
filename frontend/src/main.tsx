import { QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider } from '@tanstack/react-router'
import { StrictMode, useEffect, useState } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import '@/shared/i18n'
import { ErrorBoundary } from '@/app/ErrorBoundary'
import { router } from '@/app/router'
import { useApplyPreferences } from '@/features/staff/usePreferences'
import { onSessionEvent } from '@/shared/api/session'
import { queryClient, restoreSession, useAuth } from '@/shared/auth/authStore'
import { watchScrollAreas } from '@/shared/lib/scrollAreas'
import { ThemeProvider } from '@/shared/theme/ThemeProvider'
import { ErrMaintenance } from '@/shared/ui/ErrorScreens'
import { ToastProvider } from '@/shared/ui/feedback'

function App() {
  const { status } = useAuth()
  useApplyPreferences()
  const [maintenance, setMaintenance] = useState(false)

  useEffect(() => {
    void restoreSession()
    return onSessionEvent('maintenance', () => setMaintenance(true))
  }, [])

  useEffect(() => {
    if (status !== 'loading') {
      void router.invalidate()
    }
  }, [status])

  if (maintenance) {
    return <ErrMaintenance />
  }
  if (status === 'loading') {
    return null
  }
  return (
    <>
      <RouterProvider router={router} />
    </>
  )
}

watchScrollAreas()

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ThemeProvider>
      <QueryClientProvider client={queryClient}>
        <ToastProvider>
          <ErrorBoundary>
            <App />
          </ErrorBoundary>
        </ToastProvider>
      </QueryClientProvider>
    </ThemeProvider>
  </StrictMode>,
)
