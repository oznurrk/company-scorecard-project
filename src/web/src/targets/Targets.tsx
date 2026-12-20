import { useState, type FormEvent } from 'react'
import { formatAmount } from '../api/quotes'
import type { Target, TargetChange, TargetDraft } from '../api/targets'
import type { Me } from '../api/session'

type TargetsProps = {
  me: Me
  state?: 'loading' | 'ready' | 'error'
  errorMessage?: string | null
  targets?: Target[]
  history?: TargetChange[]
  historyState?: 'idle' | 'loading' | 'ready' | 'error'
  historyError?: string | null
  historyTargetId?: string | null
  onOpenCustomers: () => void
  onOpenQuotes: () => void
  onOpenJobs: () => void
  onOpenExpenses: () => void
  onLogout: () => void
  onCreate?: (draft: TargetDraft) => Promise<string | null>
  onUpdate?: (id: string, amount: string) => Promise<string | null>
  onOpenHistory?: (id: string) => Promise<void>
}

export function Targets({
  me,
  state = 'ready',
  errorMessage,
  targets = [],
  history = [],
  historyState = 'idle',
  historyError,
  historyTargetId = null,
  onOpenCustomers,
  onOpenQuotes,
  onOpenJobs,
  onOpenExpenses,
  onLogout,
  onCreate,
  onUpdate,
  onOpenHistory,
}: TargetsProps) {
  const [creating, setCreating] = useState(false)
  const [editing, setEditing] = useState<Target | null>(null)
  const canWrite = me.role === 'Owner'

  async function openMonth(target: Target) {
    setCreating(false)
    if (canWrite) {
      setEditing(target)
    }
    await onOpenHistory?.(target.id)
  }

  return (
    <section className="customers">
      <aside className="sidebar">
        <p className="brand-mark">Şirket Karnesi</p>
        <button type="button" className="link" onClick={onOpenCustomers}>
          Müşteriler
        </button>
        <button type="button" className="link" onClick={onOpenQuotes}>
          Teklifler
        </button>
        <button type="button" className="link" onClick={onOpenJobs}>
          İşler
        </button>
        <button type="button" className="link" onClick={onOpenExpenses}>
          Giderler
        </button>
        <p className="nav-current">Hedefler</p>
      </aside>
      <div className="customers-main">
        <header className="topbar">
          <p className="person">{me.name}</p>
          <button type="button" onClick={onLogout}>
            Çıkış
          </button>
        </header>

        {state === 'loading' && (
          <p className="status" role="status">
            Yükleniyor…
          </p>
        )}

        {state === 'error' && (
          <p className="error" role="alert">
            {errorMessage}
          </p>
        )}

        {state === 'ready' && (
          <>
            {targets.length === 0 && <h2>Henüz hedef yok.</h2>}
            {targets.length > 0 && (
              <ul className="customer-list">
                {targets.map((target) => (
                  <li key={target.id}>
                    <h3>
                      <button type="button" className="link" onClick={() => void openMonth(target)}>
                        {target.period}
                      </button>
                    </h3>
                    <p>{formatAmount(target.amount)}</p>
                    {historyTargetId === target.id && (
                      <div>
                        {historyState === 'loading' && (
                          <p className="status" role="status">
                            Yükleniyor…
                          </p>
                        )}
                        {historyState === 'error' && (
                          <p className="error" role="alert">
                            {historyError}
                          </p>
                        )}
                        {historyState === 'ready' && history.length > 0 && (
                          <ul className="revision-list">
                            {history.map((change, index) => (
                              <li key={`${change.changedOn}-${change.changedAt}-${index}`}>
                                {change.actorName} · {change.changedOn} {change.changedAt} ·{' '}
                                {formatAmount(change.oldAmount)}
                              </li>
                            ))}
                          </ul>
                        )}
                      </div>
                    )}
                  </li>
                ))}
              </ul>
            )}
            {canWrite && (
              <button
                type="button"
                onClick={() => {
                  setEditing(null)
                  setCreating(true)
                }}
              >
                Yeni hedef
              </button>
            )}
            {creating && canWrite && (
              <TargetForm
                onSubmit={async (draft) => {
                  const message = await (onCreate ?? (async () => null))(draft)
                  if (!message) {
                    setCreating(false)
                  }
                  return message
                }}
              />
            )}
            {editing && canWrite && (
              <TargetForm
                initial={editing}
                onSubmit={async (draft) => {
                  const message = await (onUpdate ?? (async () => null))(editing.id, draft.amount)
                  if (!message) {
                    setEditing(null)
                  }
                  return message
                }}
              />
            )}
          </>
        )}
      </div>
    </section>
  )
}

type TargetFormProps = {
  initial?: Target
  onSubmit: (draft: TargetDraft) => Promise<string | null>
}

export function TargetForm({ initial, onSubmit }: TargetFormProps) {
  const [period, setPeriod] = useState(initial?.period ?? '')
  const [amount, setAmount] = useState(initial?.amount ?? '')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const editing = Boolean(initial)

  async function save(event: FormEvent) {
    event.preventDefault()
    if (!editing && !isPeriod(period)) {
      setError('Dönem YYYY-MM olmalı.')
      return
    }
    if (!isWholeAmount(amount)) {
      setError('Tutar 1 ile 999999999 arasında olmalı.')
      return
    }
    setSubmitting(true)
    const message = await onSubmit({ period: initial?.period ?? period, amount })
    setSubmitting(false)
    setError(message)
  }

  return (
    <form className="card-form" onSubmit={(event) => void save(event)}>
      {editing ? (
        <p>
          Dönem {initial?.period}
        </p>
      ) : (
        <label>
          Dönem
          <input value={period} onChange={(event) => setPeriod(event.target.value)} />
        </label>
      )}
      <label>
        Tutar
        <input value={amount} onChange={(event) => setAmount(event.target.value)} />
      </label>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {submitting ? (
        <p className="status" role="status">
          Gönderiliyor…
        </p>
      ) : (
        <button type="submit">Hedefi kaydet</button>
      )}
    </form>
  )
}

function isPeriod(period: string): boolean {
  const raw = period.trim()
  if (!/^\d{4}-\d{2}$/.test(raw)) {
    return false
  }
  const month = Number(raw.slice(5))
  return month >= 1 && month <= 12
}

function isWholeAmount(amount: string): boolean {
  const raw = amount.trim().replace(/ /g, '')
  if (raw.includes(',')) {
    return false
  }
  const digits = raw.includes('.') ? raw.split('.') : [raw]
  if (raw.includes('.')) {
    if (digits.length < 2 || digits[0].length === 0 || digits[0].length > 3) {
      return false
    }
    if (digits.slice(1).some((part) => part.length !== 3 || !/^\d+$/.test(part))) {
      return false
    }
  }
  const joined = digits.join('')
  if (!/^\d+$/.test(joined)) {
    return false
  }
  const value = Number(joined)
  return value >= 1 && value <= 999999999
}
