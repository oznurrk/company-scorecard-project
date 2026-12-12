import { useEffect, useState } from 'react'
import { fetchHealth } from './api/health'
import './styles.css'

export const EMPTY_STATE_TEXT =
  'Henüz veri yok. Karne, teklifler ve hedefler burada görünecek.'

type ScreenState = 'loading' | 'empty' | 'error'

type AppProps = {
  loadHealth?: typeof fetchHealth
}

export default function App({ loadHealth = fetchHealth }: AppProps) {
  const [state, setState] = useState<ScreenState>('loading')
  const [errorMessage, setErrorMessage] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false

    void (async () => {
      const result = await loadHealth()
      if (cancelled) return
      if (result.ok) {
        setState('empty')
        setErrorMessage(null)
      } else {
        setState('error')
        setErrorMessage(result.message)
      }
    })()

    return () => {
      cancelled = true
    }
  }, [loadHealth])

  return (
    <main className="shell">
      <h1 className="brand">Şirket Karnesi</h1>

      {state === 'loading' && (
        <p className="status" role="status" aria-live="polite">
          Yükleniyor…
        </p>
      )}

      {state === 'empty' && (
        <p className="empty">{EMPTY_STATE_TEXT}</p>
      )}

      {state === 'error' && (
        <p className="error" role="alert">
          {errorMessage}
        </p>
      )}
    </main>
  )
}
