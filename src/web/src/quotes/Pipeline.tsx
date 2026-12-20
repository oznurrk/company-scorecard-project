import { useState, type FormEvent } from 'react'
import type { Customer } from '../api/customers'
import {
  formatAmount,
  type Quote,
  type QuoteDraft,
  type QuoteRevision,
} from '../api/quotes'
import { allocationFrom, type AllocationDraft } from '../api/jobs'
import { AllocationFields } from '../jobs/Jobs'
import type { Me } from '../api/session'

type PipelineProps = {
  me: Me
  state?: 'loading' | 'ready' | 'error'
  errorMessage?: string | null
  customers?: Customer[]
  quotes?: Quote[]
  revisions?: QuoteRevision[]
  revisionState?: 'idle' | 'loading' | 'ready' | 'error'
  revisionError?: string | null
  revisionQuoteId?: string | null
  onOpenCustomers: () => void
  onOpenJobs?: () => void
  onOpenExpenses?: () => void
  onOpenTargets?: () => void
  onLogout: () => void
  onCreate?: (draft: QuoteDraft) => Promise<string | null>
  onUpdate?: (id: string, draft: QuoteDraft) => Promise<string | null>
  onSend?: (id: string) => Promise<string | null>
  onRevise?: (id: string, amount: string, scopeNote: string) => Promise<string | null>
  onLose?: (id: string, reason: string) => Promise<string | null>
  onWithdraw?: (id: string) => Promise<string | null>
  onWin?: (id: string, allocation: AllocationDraft) => Promise<string | null>
  onOpenRevisions?: (id: string) => Promise<void>
}

export function Pipeline({
  me,
  state = 'ready',
  errorMessage,
  customers = [],
  quotes = [],
  revisions = [],
  revisionState = 'idle',
  revisionError,
  revisionQuoteId = null,
  onOpenCustomers,
  onOpenJobs,
  onOpenExpenses,
  onOpenTargets,
  onLogout,
  onCreate,
  onUpdate,
  onSend,
  onRevise,
  onLose,
  onWithdraw,
  onWin,
  onOpenRevisions,
}: PipelineProps) {
  const [creating, setCreating] = useState(false)
  const [editing, setEditing] = useState<Quote | null>(null)
  const [winningId, setWinningId] = useState<string | null>(null)
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const canWrite = me.role === 'Owner' || me.role === 'Sales'
  const selected = quotes.find((quote) => quote.id === selectedId) ?? null

  async function run(action: () => Promise<string | null>) {
    const message = await action()
    setActionError(message)
    return message
  }

  return (
    <section className="customers">
      <aside className="sidebar">
        <p className="brand-mark">Şirket Karnesi</p>
        <button type="button" className="link" onClick={onOpenCustomers}>
          Müşteriler
        </button>
        <p className="nav-current">Teklifler</p>
        <button type="button" className="link" onClick={() => onOpenJobs?.()}>
          İşler
        </button>
        <button type="button" className="link" onClick={() => onOpenExpenses?.()}>
          Giderler
        </button>
        <button type="button" className="link" onClick={() => onOpenTargets?.()}>
          Hedefler
        </button>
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
            {customers.length === 0 && <h2>Önce müşteri ekleyin.</h2>}
            {customers.length > 0 && quotes.length === 0 && <h2>Açık teklif yok.</h2>}
            {quotes.length > 0 && (
              <ul className="customer-list">
                {quotes.map((quote) => (
                  <li key={quote.id}>
                    <h3>
                      <button
                        type="button"
                        className="link"
                        onClick={() => {
                          setSelectedId(quote.id)
                          void onOpenRevisions?.(quote.id)
                        }}
                      >
                        {quote.title}
                      </button>
                    </h3>
                    <p>
                      {quote.number} · {quote.customerName} · {formatAmount(quote.amount)} · {quote.status} ·{' '}
                      {quote.ownerName} · {quote.ageDays} gün
                    </p>
                    {canWrite && quote.status === 'TASLAK' && (
                      <>
                        <button
                          type="button"
                          onClick={() => {
                            setCreating(false)
                            setEditing(quote)
                          }}
                        >
                          Düzenle
                        </button>
                        <button type="button" onClick={() => void run(() => (onSend ?? (async () => null))(quote.id))}>
                          Gönder
                        </button>
                      </>
                    )}
                    {canWrite && quote.status === 'REVİZYONDA' && (
                      <button type="button" onClick={() => void run(() => (onSend ?? (async () => null))(quote.id))}>
                        Yeniden gönder
                      </button>
                    )}
                    {canWrite && quote.status === 'GÖNDERİLDİ' && (
                      <>
                        <button type="button" onClick={() => setWinningId(quote.id)}>
                          Kazan
                        </button>
                        <RevisionForm
                          onSubmit={async (amount, scopeNote) =>
                            run(() => (onRevise ?? (async () => null))(quote.id, amount, scopeNote))
                          }
                        />
                      </>
                    )}
                    {canWrite && winningId === quote.id && quote.status === 'GÖNDERİLDİ' && (
                      <WinForm
                        onSubmit={async (allocation) => {
                          const message = await run(() => (onWin ?? (async () => null))(quote.id, allocation))
                          if (!message) {
                            setWinningId(null)
                          }
                          return message
                        }}
                      />
                    )}
                    {canWrite && (quote.status === 'GÖNDERİLDİ' || quote.status === 'REVİZYONDA') && (
                      <LoseForm
                        onSubmit={async (reason) => run(() => (onLose ?? (async () => null))(quote.id, reason))}
                      />
                    )}
                    {canWrite && (
                      <button
                        type="button"
                        onClick={() => void run(() => (onWithdraw ?? (async () => null))(quote.id))}
                      >
                        Vazgeç
                      </button>
                    )}
                  </li>
                ))}
              </ul>
            )}
            {selected && revisionQuoteId === selected.id && revisionState === 'loading' && (
              <p className="status" role="status">
                Yükleniyor…
              </p>
            )}
            {selected && revisionQuoteId === selected.id && revisionState === 'error' && (
              <p className="error" role="alert">
                {revisionError}
              </p>
            )}
            {selected &&
              revisionQuoteId === selected.id &&
              revisionState !== 'loading' &&
              revisionState !== 'error' &&
              revisions.length > 0 && (
              <ol className="revision-list">
                {revisions.map((revision) => (
                  <li key={revision.version}>
                    R{revision.version} · {formatAmount(revision.amount)}
                    {revision.scopeNote ? ` · ${revision.scopeNote}` : ''}
                    {revision.current ? ' · geçerli' : ''}
                  </li>
                ))}
              </ol>
            )}
            {canWrite && customers.length > 0 && (
              <button
                type="button"
                onClick={() => {
                  setEditing(null)
                  setCreating(true)
                }}
              >
                Yeni teklif
              </button>
            )}
            {creating && (
              <QuoteForm
                customers={customers}
                onSubmit={async (draft) => {
                  const message = await (onCreate ?? (async () => null))(draft)
                  if (!message) {
                    setCreating(false)
                  }
                  return message
                }}
              />
            )}
            {editing && (
              <QuoteForm
                key={editing.id}
                customers={customers}
                initial={editing}
                onSubmit={async (draft) => {
                  const message = await (onUpdate ?? (async () => null))(editing.id, draft)
                  if (!message) {
                    setEditing(null)
                  }
                  return message
                }}
              />
            )}
            {actionError && (
              <p className="error" role="alert">
                {actionError}
              </p>
            )}
          </>
        )}
      </div>
    </section>
  )
}

type QuoteFormProps = {
  customers: Customer[]
  initial?: Quote
  onSubmit: (draft: QuoteDraft) => Promise<string | null>
}

export function QuoteForm({ customers, initial, onSubmit }: QuoteFormProps) {
  const [customerId, setCustomerId] = useState(initial?.customerId ?? customers[0]?.id ?? '')
  const [title, setTitle] = useState(initial?.title ?? '')
  const [amount, setAmount] = useState(initial?.amount ?? '')
  const [validUntil, setValidUntil] = useState(initial?.validUntil ?? '')
  const [scopeNote, setScopeNote] = useState(initial?.scopeNote ?? '')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function save(event: FormEvent) {
    event.preventDefault()
    if (title.trim().length === 0) {
      setError('Başlık gerekli.')
      return
    }
    if (!customers.some((customer) => customer.id === customerId)) {
      setError('Müşteri gerekli.')
      return
    }
    if (!isWholeAmount(amount)) {
      setError('Tutar 1 ile 999999999 arasında olmalı.')
      return
    }
    if (!validUntil) {
      setError('Geçerlilik gerekli.')
      return
    }
    if (validUntil < todayStamp()) {
      setError('Geçerlilik bugünden önce olamaz.')
      return
    }
    setSubmitting(true)
    setError(null)
    const message = await onSubmit({ customerId, title, amount, validUntil, scopeNote })
    setSubmitting(false)
    if (message) {
      setError(message)
    }
  }

  return (
    <form className="card-form" onSubmit={save}>
      <label>
        Müşteri
        <select value={customerId} onChange={(event) => setCustomerId(event.target.value)}>
          {customers.map((customer) => (
            <option key={customer.id} value={customer.id}>
              {customer.name}
            </option>
          ))}
        </select>
      </label>
      <label>
        Başlık
        <input value={title} onChange={(event) => setTitle(event.target.value)} />
      </label>
      <label>
        Tutar
        <input value={amount} onChange={(event) => setAmount(event.target.value)} />
      </label>
      <label>
        Geçerlilik
        <input type="date" value={validUntil} onChange={(event) => setValidUntil(event.target.value)} />
      </label>
      <label>
        Kapsam notu
        <input value={scopeNote} onChange={(event) => setScopeNote(event.target.value)} />
      </label>
      {submitting ? (
        <p className="status" role="status">
          Gönderiliyor…
        </p>
      ) : (
        <button type="submit">Teklifi kaydet</button>
      )}
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
    </form>
  )
}

function todayStamp(): string {
  return new Intl.DateTimeFormat('en-CA', {
    timeZone: 'Europe/Istanbul',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).format(new Date())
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

function RevisionForm({
  onSubmit,
}: {
  onSubmit: (amount: string, scopeNote: string) => Promise<string | null>
}) {
  const [amount, setAmount] = useState('')
  const [scopeNote, setScopeNote] = useState('')

  return (
    <form
      className="card-form"
      onSubmit={(event) => {
        event.preventDefault()
        void onSubmit(amount, scopeNote)
      }}
    >
      <label>
        Yeni tutar
        <input value={amount} onChange={(event) => setAmount(event.target.value)} />
      </label>
      <label>
        Yeni kapsam notu
        <input value={scopeNote} onChange={(event) => setScopeNote(event.target.value)} />
      </label>
      <button type="submit">Sürüm ekle</button>
    </form>
  )
}

function WinForm({ onSubmit }: { onSubmit: (allocation: AllocationDraft) => Promise<string | null> }) {
  const [startPeriod, setStartPeriod] = useState('')
  const [template, setTemplate] = useState('oneshot')
  const [installmentCount, setInstallmentCount] = useState('3')
  const [endPeriod, setEndPeriod] = useState('')
  const [manualLines, setManualLines] = useState('')
  const [submitting, setSubmitting] = useState(false)

  return (
    <form
      className="card-form"
      onSubmit={(event) => {
        event.preventDefault()
        setSubmitting(true)
        void onSubmit(allocationFrom(template, startPeriod, installmentCount, endPeriod, manualLines)).finally(() =>
          setSubmitting(false),
        )
      }}
    >
      <AllocationFields
        startPeriod={startPeriod}
        template={template}
        installmentCount={installmentCount}
        endPeriod={endPeriod}
        manualLines={manualLines}
        onStartPeriod={setStartPeriod}
        onTemplate={setTemplate}
        onInstallmentCount={setInstallmentCount}
        onEndPeriod={setEndPeriod}
        onManualLines={setManualLines}
      />
      {submitting ? (
        <p className="status" role="status">
          Gönderiliyor…
        </p>
      ) : (
        <button type="submit">Kazanmayı kaydet</button>
      )}
    </form>
  )
}

function LoseForm({ onSubmit }: { onSubmit: (reason: string) => Promise<string | null> }) {
  const [reason, setReason] = useState('fiyat')

  return (
    <form
      className="card-form"
      onSubmit={(event) => {
        event.preventDefault()
        void onSubmit(reason)
      }}
    >
      <label>
        Kayıp nedeni
        <select value={reason} onChange={(event) => setReason(event.target.value)}>
          <option value="fiyat">fiyat</option>
          <option value="rakip">rakip</option>
          <option value="zamanlama">zamanlama</option>
          <option value="diğer">diğer</option>
        </select>
      </label>
      <button type="submit">Kaybet</button>
    </form>
  )
}
