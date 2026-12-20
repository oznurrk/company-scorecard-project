import { useEffect, useRef, useState } from 'react'
import { createCustomer, fetchCustomers, updateCustomer, type Customer, type CustomerDraft } from './api/customers'
import { fetchHealth } from './api/health'
import {
  createQuote,
  fetchQuotes,
  fetchRevisions,
  loseQuote,
  reviseQuote,
  sendQuote,
  updateQuote,
  withdrawQuote,
  winQuote,
  type Quote,
  type QuoteDraft,
  type QuoteRevision,
} from './api/quotes'
import {
  createExpense,
  fetchExpenses,
  updateExpense,
  type Expense,
  type ExpenseDraft,
} from './api/expenses'
import {
  createTarget,
  fetchTargetHistory,
  fetchTargets,
  updateTarget,
  type Target,
  type TargetChange,
  type TargetDraft,
} from './api/targets'
import {
  cancelJob,
  collectLine,
  completeJob,
  createJob,
  fetchJobLines,
  fetchJobs,
  undoCollect,
  type CollectDraft,
  type Job,
  type JobDraft,
  type RevenueLine,
} from './api/jobs'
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
import { Expenses } from './expenses/Expenses'
import { Jobs } from './jobs/Jobs'
import { Pipeline } from './quotes/Pipeline'
import { Targets } from './targets/Targets'
import './styles.css'

export const EMPTY_STATE_TEXT =
  'Henüz veri yok. Karne, teklifler ve hedefler burada görünecek.'

type ScreenState = 'loading' | 'empty' | 'error'
type Phase =
  | 'session-loading'
  | 'shell'
  | 'auth'
  | 'customers'
  | 'quotes'
  | 'jobs'
  | 'expenses'
  | 'targets'
  | 'session-error'

type AppProps = {
  loadHealth?: typeof fetchHealth
  loadSession?: () => Promise<SessionResult>
  submitLogin?: (email: string, password: string) => Promise<string | null>
  submitRegister?: (name: string, email: string, password: string) => Promise<string | null>
  submitLogout?: () => Promise<void>
  submitRename?: (name: string) => Promise<string | null>
  loadCustomers?: () => Promise<Customer[] | string>
  writeCustomer?: (draft: CustomerDraft, id?: string) => Promise<Customer | string>
  loadQuotes?: () => Promise<Quote[] | string>
  writeQuote?: (draft: QuoteDraft) => Promise<Quote | string>
  loadJobs?: () => Promise<Job[] | string>
  loadExpenses?: () => Promise<Expense[] | string>
  loadTargets?: () => Promise<Target[] | string>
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
  loadQuotes,
  writeQuote,
  loadJobs,
  loadExpenses,
  loadTargets,
}: AppProps) {
  const [phase, setPhase] = useState<Phase>('session-loading')
  const [me, setMe] = useState<Me | null>(null)
  const [sessionError, setSessionError] = useState<string | null>(null)
  const [healthState, setHealthState] = useState<ScreenState>('loading')
  const [errorMessage, setErrorMessage] = useState<string | null>(null)
  const [customers, setCustomers] = useState<Customer[]>([])
  const [customerState, setCustomerState] = useState<'loading' | 'ready' | 'error'>('loading')
  const [customerError, setCustomerError] = useState<string | null>(null)
  const [quotes, setQuotes] = useState<Quote[]>([])
  const [quoteState, setQuoteState] = useState<'loading' | 'ready' | 'error'>('loading')
  const [quoteError, setQuoteError] = useState<string | null>(null)
  const [revisions, setRevisions] = useState<QuoteRevision[]>([])
  const [revisionState, setRevisionState] = useState<'idle' | 'loading' | 'ready' | 'error'>('idle')
  const [revisionError, setRevisionError] = useState<string | null>(null)
  const [revisionQuoteId, setRevisionQuoteId] = useState<string | null>(null)
  const revisionRequest = useRef(0)
  const [jobs, setJobs] = useState<Job[]>([])
  const [jobState, setJobState] = useState<'loading' | 'ready' | 'error'>('loading')
  const [jobError, setJobError] = useState<string | null>(null)
  const [lines, setLines] = useState<RevenueLine[]>([])
  const [lineState, setLineState] = useState<'idle' | 'loading' | 'ready' | 'error'>('idle')
  const [lineError, setLineError] = useState<string | null>(null)
  const [lineJobId, setLineJobId] = useState<string | null>(null)
  const lineRequest = useRef(0)
  const lineJobIdRef = useRef<string | null>(null)
  const [expenses, setExpenses] = useState<Expense[]>([])
  const [expenseState, setExpenseState] = useState<'loading' | 'ready' | 'error'>('loading')
  const [expenseError, setExpenseError] = useState<string | null>(null)
  const [targets, setTargets] = useState<Target[]>([])
  const [targetState, setTargetState] = useState<'loading' | 'ready' | 'error'>('loading')
  const [targetError, setTargetError] = useState<string | null>(null)
  const [history, setHistory] = useState<TargetChange[]>([])
  const [historyState, setHistoryState] = useState<'idle' | 'loading' | 'ready' | 'error'>('idle')
  const [historyError, setHistoryError] = useState<string | null>(null)
  const [historyTargetId, setHistoryTargetId] = useState<string | null>(null)
  const historyRequest = useRef(0)
  const historyTargetIdRef = useRef<string | null>(null)

  async function refreshOpenJobLines(jobId: string) {
    if (lineJobIdRef.current !== jobId) {
      return null
    }
    const token = ++lineRequest.current
    const listed = await fetchJobLines(jobId)
    if (token !== lineRequest.current || lineJobIdRef.current !== jobId) {
      return null
    }
    if (typeof listed === 'string') {
      setLineState('error')
      setLineError(listed)
      return listed
    }
    setLines(listed)
    setLineState('ready')
    return null
  }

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

  useEffect(() => {
    if (phase !== 'quotes') {
      return
    }

    let cancelled = false
    void (async () => {
      setQuoteState('loading')
      const listedCustomers = await (loadCustomers ?? fetchCustomers)()
      const result = await (loadQuotes ?? fetchQuotes)()
      if (cancelled) {
        return
      }
      if (typeof listedCustomers !== 'string') {
        setCustomers(listedCustomers)
      }
      if (typeof result === 'string') {
        setQuoteState('error')
        setQuoteError(result)
        return
      }
      setQuotes(result)
      setQuoteError(null)
      setQuoteState('ready')
    })()

    return () => {
      cancelled = true
    }
  }, [phase, loadQuotes, loadCustomers])

  useEffect(() => {
    if (phase !== 'jobs') {
      return
    }

    let cancelled = false
    void (async () => {
      setJobState('loading')
      const listedCustomers = await (loadCustomers ?? fetchCustomers)()
      const result = await (loadJobs ?? fetchJobs)()
      if (cancelled) {
        return
      }
      if (typeof listedCustomers !== 'string') {
        setCustomers(listedCustomers)
      }
      if (typeof result === 'string') {
        setJobState('error')
        setJobError(result)
        return
      }
      setJobs(result)
      setJobError(null)
      setJobState('ready')
    })()

    return () => {
      cancelled = true
    }
  }, [phase, loadJobs, loadCustomers])

  useEffect(() => {
    if (phase !== 'expenses') {
      return
    }

    let cancelled = false
    void (async () => {
      setExpenseState('loading')
      const result = await (loadExpenses ?? fetchExpenses)()
      if (cancelled) {
        return
      }
      if (typeof result === 'string') {
        setExpenseState('error')
        setExpenseError(result)
        return
      }
      setExpenses(result)
      setExpenseError(null)
      setExpenseState('ready')
    })()

    return () => {
      cancelled = true
    }
  }, [phase, loadExpenses])

  useEffect(() => {
    if (phase !== 'targets') {
      return
    }

    let cancelled = false
    void (async () => {
      setTargetState('loading')
      const result = await (loadTargets ?? fetchTargets)()
      if (cancelled) {
        return
      }
      if (typeof result === 'string') {
        setTargetState('error')
        setTargetError(result)
        return
      }
      setTargets(result)
      setTargetError(null)
      setTargetState('ready')
    })()

    return () => {
      cancelled = true
    }
  }, [phase, loadTargets])

  const appPhase =
    phase === 'customers' || phase === 'quotes' || phase === 'jobs' || phase === 'expenses' || phase === 'targets'

  return (
    <main className={appPhase ? 'shell shell-app' : 'shell'}>
      {!appPhase && <h1 className="brand">Şirket Karnesi</h1>}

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
          onOpenQuotes={() => setPhase('quotes')}
          onOpenJobs={() => setPhase('jobs')}
          onOpenExpenses={() => setPhase('expenses')}
          onOpenTargets={() => setPhase('targets')}
        />
      )}

      {phase === 'quotes' && me && (
        <Pipeline
          me={me}
          state={quoteState}
          errorMessage={quoteError}
          customers={customers}
          quotes={quotes}
          revisions={revisions}
          revisionState={revisionState}
          revisionError={revisionError}
          revisionQuoteId={revisionQuoteId}
          onOpenCustomers={() => setPhase('customers')}
          onOpenJobs={() => setPhase('jobs')}
          onOpenExpenses={() => setPhase('expenses')}
          onOpenTargets={() => setPhase('targets')}
          onLogout={() => {
            void (submitLogout ?? (() => logout().then(() => undefined)))().then(() => {
              setMe(null)
              setPhase('shell')
            })
          }}
          onCreate={async (draft) => {
            const result = await (writeQuote ?? createQuote)(draft)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadQuotes ?? fetchQuotes)()
            if (typeof listed === 'string') {
              setQuotes((current) => [...current, result])
            } else {
              setQuotes(listed)
            }
            return null
          }}
          onUpdate={async (id, draft) => {
            const result = await updateQuote(id, draft)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadQuotes ?? fetchQuotes)()
            if (typeof listed !== 'string') {
              setQuotes(listed)
            }
            return null
          }}
          onSend={async (id) => {
            const result = await sendQuote(id)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadQuotes ?? fetchQuotes)()
            if (typeof listed !== 'string') {
              setQuotes(listed)
            }
            return null
          }}
          onRevise={async (id, amount, scopeNote) => {
            const result = await reviseQuote(id, amount, scopeNote)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadQuotes ?? fetchQuotes)()
            if (typeof listed !== 'string') {
              setQuotes(listed)
            }
            return null
          }}
          onLose={async (id, reason) => {
            const result = await loseQuote(id, reason)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadQuotes ?? fetchQuotes)()
            if (typeof listed !== 'string') {
              setQuotes(listed)
            }
            return null
          }}
          onWithdraw={async (id) => {
            const result = await withdrawQuote(id)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadQuotes ?? fetchQuotes)()
            if (typeof listed !== 'string') {
              setQuotes(listed)
            }
            return null
          }}
          onWin={async (id, allocation) => {
            const result = await winQuote(id, allocation)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadQuotes ?? fetchQuotes)()
            if (typeof listed !== 'string') {
              setQuotes(listed)
            }
            return null
          }}
          onOpenRevisions={async (id) => {
            const token = ++revisionRequest.current
            setRevisionQuoteId(id)
            setRevisionState('loading')
            setRevisionError(null)
            setRevisions([])
            const listed = await fetchRevisions(id)
            if (token !== revisionRequest.current) {
              return
            }
            if (typeof listed === 'string') {
              setRevisionState('error')
              setRevisionError(listed)
              return
            }
            setRevisions(listed)
            setRevisionState('ready')
          }}
        />
      )}

      {phase === 'jobs' && me && (
        <Jobs
          me={me}
          state={jobState}
          errorMessage={jobError}
          customers={customers}
          jobs={jobs}
          lines={lines}
          lineState={lineState}
          lineError={lineError}
          lineJobId={lineJobId}
          onOpenCustomers={() => setPhase('customers')}
          onOpenQuotes={() => setPhase('quotes')}
          onOpenExpenses={() => setPhase('expenses')}
          onOpenTargets={() => setPhase('targets')}
          onLogout={() => {
            void (submitLogout ?? (() => logout().then(() => undefined)))().then(() => {
              setMe(null)
              setPhase('shell')
            })
          }}
          onCreate={async (draft: JobDraft) => {
            const result = await createJob(draft)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadJobs ?? fetchJobs)()
            if (typeof listed === 'string') {
              setJobs((current) => [...current, result])
            } else {
              setJobs(listed)
            }
            return null
          }}
          onComplete={async (id) => {
            const result = await completeJob(id)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadJobs ?? fetchJobs)()
            if (typeof listed !== 'string') {
              setJobs(listed)
            }
            return null
          }}
          onCancel={async (id) => {
            const result = await cancelJob(id)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadJobs ?? fetchJobs)()
            if (typeof listed !== 'string') {
              setJobs(listed)
            }
            return null
          }}
          onOpenLines={async (id) => {
            const token = ++lineRequest.current
            lineJobIdRef.current = id
            setLineJobId(id)
            setLineState('loading')
            setLineError(null)
            setLines([])
            const listed = await fetchJobLines(id)
            if (token !== lineRequest.current) {
              return
            }
            if (typeof listed === 'string') {
              setLineState('error')
              setLineError(listed)
              return
            }
            setLines(listed)
            setLineState('ready')
          }}
          onCollect={async (jobId: string, period: string, draft: CollectDraft) => {
            const result = await collectLine(jobId, period, draft)
            if (typeof result === 'string') {
              return result
            }
            return refreshOpenJobLines(jobId)
          }}
          onUndo={async (jobId: string, period: string) => {
            const result = await undoCollect(jobId, period)
            if (typeof result === 'string') {
              return result
            }
            return refreshOpenJobLines(jobId)
          }}
        />
      )}

      {phase === 'expenses' && me && (
        <Expenses
          me={me}
          state={expenseState}
          errorMessage={expenseError}
          expenses={expenses}
          onOpenCustomers={() => setPhase('customers')}
          onOpenQuotes={() => setPhase('quotes')}
          onOpenJobs={() => setPhase('jobs')}
          onOpenTargets={() => setPhase('targets')}
          onLogout={() => {
            void (submitLogout ?? (() => logout().then(() => undefined)))().then(() => {
              setMe(null)
              setPhase('shell')
            })
          }}
          onCreate={async (draft: ExpenseDraft) => {
            const result = await createExpense(draft)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadExpenses ?? fetchExpenses)()
            if (typeof listed === 'string') {
              setExpenses((current) => [result, ...current])
            } else {
              setExpenses(listed)
            }
            return null
          }}
          onUpdate={async (id, draft) => {
            const result = await updateExpense(id, draft)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadExpenses ?? fetchExpenses)()
            if (typeof listed === 'string') {
              setExpenses((current) => current.map((item) => (item.id === id ? result : item)))
            } else {
              setExpenses(listed)
            }
            return null
          }}
        />
      )}

      {phase === 'targets' && me && (
        <Targets
          me={me}
          state={targetState}
          errorMessage={targetError}
          targets={targets}
          history={history}
          historyState={historyState}
          historyError={historyError}
          historyTargetId={historyTargetId}
          onOpenCustomers={() => setPhase('customers')}
          onOpenQuotes={() => setPhase('quotes')}
          onOpenJobs={() => setPhase('jobs')}
          onOpenExpenses={() => setPhase('expenses')}
          onLogout={() => {
            void (submitLogout ?? (() => logout().then(() => undefined)))().then(() => {
              setMe(null)
              setPhase('shell')
            })
          }}
          onCreate={async (draft: TargetDraft) => {
            const result = await createTarget(draft)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadTargets ?? fetchTargets)()
            if (typeof listed === 'string') {
              setTargets((current) => [result, ...current])
            } else {
              setTargets(listed)
            }
            return null
          }}
          onUpdate={async (id, amount) => {
            const result = await updateTarget(id, amount)
            if (typeof result === 'string') {
              return result
            }
            const listed = await (loadTargets ?? fetchTargets)()
            if (typeof listed === 'string') {
              setTargets((current) => current.map((item) => (item.id === id ? result : item)))
            } else {
              setTargets(listed)
            }
            if (historyTargetIdRef.current === id) {
              const token = ++historyRequest.current
              const listedHistory = await fetchTargetHistory(id)
              if (token !== historyRequest.current || historyTargetIdRef.current !== id) {
                return null
              }
              if (typeof listedHistory === 'string') {
                setHistoryState('error')
                setHistoryError(listedHistory)
                return null
              }
              setHistory(listedHistory)
              setHistoryState('ready')
            }
            return null
          }}
          onOpenHistory={async (id) => {
            const token = ++historyRequest.current
            historyTargetIdRef.current = id
            setHistoryTargetId(id)
            setHistoryState('loading')
            setHistoryError(null)
            setHistory([])
            const listed = await fetchTargetHistory(id)
            if (token !== historyRequest.current) {
              return
            }
            if (typeof listed === 'string') {
              setHistoryState('error')
              setHistoryError(listed)
              return
            }
            setHistory(listed)
            setHistoryState('ready')
          }}
        />
      )}
    </main>
  )
}
