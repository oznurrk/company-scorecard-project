import { useEffect, useState } from 'react'
import { createCustomer, fetchCustomers, updateCustomer, type Customer, type CustomerDraft } from './api/customers'
import { fetchHealth } from './api/health'
import {
  fetchSession,
  login,
  logout,
  register,
  renameOrganization,
  type Me,
  type SessionResult,
} from './api/session'
import { AuthForm } from './auth/AuthForm'
import { EmptyCustomers } from './customers/EmptyCustomers'
import './styles.css'

export const EMPTY_STATE_TEXT =
  'Henüz veri yok. Karne, teklifler ve hedefler burada görünecek.'

type ScreenState = 'loading' | 'empty' | 'error'
type Phase = 'session-loading' | 'shell' | 'auth' | 'customers' | 'session-error'

type AppProps = {
  loadHealth?: typeof fetchHealth
  loadSession?: () => Promise<SessionResult>
  submitLogin?: (email: string, password: string) => Promise<string | null>
  submitRegister?: (name: string, email: string, password: string) => Promise<string | null>
  submitLogout?: () => Promise<void>
  submitRename?: (name: string) => Promise<string | null>
  loadCustomers?: () => Promise<Customer[] | string>
  writeCustomer?: (draft: CustomerDraft, id?: string) => Promise<Customer | string>
}

export default function App({
  loadHealth = fetchHealth,
  loadSession,
  submitLogin,
  submitRegister,
  submitLogout,
  submitRename,
  loadCustomers,
  writeCustomer,
}: AppProps) {
  const [phase, setPhase] = useState<Phase>('session-loading')
  const [me, setMe] = useState<Me | null>(null)
  const [sessionError, setSessionError] = useState<string | null>(null)
  const [healthState, setHealthState] = useState<ScreenState>('loading')
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [customers, setCustomers] = useState<Customer[]>([])
  const [customerState, setCustomerState] = useState<'loading' | 'ready' | 'error'>('loading')
  const [customerError, setCustomerError] = useState<string | null>(null)

  function applySession(result: SessionResult) {
    if (result.state === 'ready') {
      setMe(result.me)
      setSessionError(null)
      setPhase('customers')
      return
    }
    setMe(null)
    if (result.state === 'error') {
      setSessionError(result.message)
      setPhase('session-error')
      return
    }
    setSessionError(null)
    setPhase('shell')
  }

  useEffect(() => {
    let cancelled = false
    void (async () => {
      const result = await (loadSession ?? fetchSession)()
      if (!cancelled) {
        applySession(result)
      }
    })()
    return () => {
      cancelled = true
    }
  }, [loadSession])

  useEffect(() => {
    if (phase !== 'shell') {
      return
    }

    let cancelled = false
    void (async () => {
      setHealthState('loading')
      const result = await loadHealth()
      if (cancelled) {
        return
      }
      if (result.ok) {
        setHealthState('empty')
        setErrorMessage(null)
      } else {
        setHealthState('error')
        setErrorMessage(result.message)
      }
    })()

    return () => {
      cancelled = true
    }
  }, [phase, loadHealth])

  useEffect(() => {
    if (phase !== 'customers') {
      return
    }

    let cancelled = false
    void (async () => {
      setCustomerState('loading')
      const result = await (loadCustomers ?? fetchCustomers)()
      if (cancelled) {
        return
      }
      if (typeof result === 'string') {
        setCustomerState('error')
        setCustomerError(result)
        return
      }
      setCustomers(result)
      setCustomerError(null)
      setCustomerState('ready')
    })()

    return () => {
      cancelled = true
    }
  }, [phase, loadCustomers])

  return (
    <main className={phase === 'customers' ? 'shell shell-app' : 'shell'}>
      {phase !== 'customers' && <h1 className="brand">Şirket Karnesi</h1>}

      {phase === 'session-loading' && (
        <p className="status" role="status" aria-live="polite">
          Yükleniyor…
        </p>
      )}

      {phase === 'session-error' && (
        <p className="error" role="alert">
          {sessionError}
        </p>
      )}

      {phase === 'shell' && healthState === 'loading' && (
        <p className="status" role="status" aria-live="polite">
          Yükleniyor…
        </p>
      )}

      {phase === 'shell' && healthState === 'empty' && (
        <>
          <p className="empty">{EMPTY_STATE_TEXT}</p>
          <button type="button" onClick={() => setPhase('auth')}>
            Giriş
          </button>
        </>
      )}

      {phase === 'shell' && healthState === 'error' && (
        <>
          <p className="error" role="alert">
            {errorMessage}
          </p>
          <button type="button" onClick={() => setPhase('auth')}>
            Giriş
          </button>
        </>
      )}

      {phase === 'auth' && (
        <AuthForm
          submitLogin={submitLogin ?? ((email, password) => login(email, password))}
          submitRegister={
            submitRegister ?? ((name, email, password) => register(name, email, password))
          }
          onSuccess={() => {
            void (loadSession ?? fetchSession)().then(applySession)
          }}
        />
      )}

      {phase === 'customers' && me && (
        <EmptyCustomers
          me={me}
          state={customerState}
          errorMessage={customerError}
          customers={customers}
          onSave={async (draft, id) => {
            const write =
              writeCustomer ??
              ((body: CustomerDraft, cardId?: string) =>
                cardId ? updateCustomer(cardId, body) : createCustomer(body))
            const result = await write(draft, id)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadCustomers ?? fetchCustomers)()
            if (typeof listed === 'string') {
              setCustomers((current) =>
                id ? current.map((item) => (item.id === id ? result : item)) : [...current, result],
              )
            } else {
              setCustomers(listed)
            }
            return null
          }}
          onLogout={() => {
            void (submitLogout ?? (() => logout().then(() => undefined)))().then(() => {
              setMe(null)
              setPhase('shell')
            })
          }}
          onRename={async (name) => {
            const message = await (submitRename ?? renameOrganization)(name)
            if (!message) {
              setMe({ ...me, organizationName: name })
            }
            return message
          }}
        />
      )}
    </main>
  )
}
