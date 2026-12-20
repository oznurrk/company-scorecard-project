import { useState, type FormEvent } from 'react'
import type { Customer } from '../api/customers'
import { formatAmount } from '../api/quotes'
import { allocationFrom, type CollectDraft, type Job, type JobDraft, type RevenueLine } from '../api/jobs'
import type { Me } from '../api/session'

type JobsProps = {
  me: Me
  state?: 'loading' | 'ready' | 'error'
  errorMessage?: string | null
  customers?: Customer[]
  jobs?: Job[]
  lines?: RevenueLine[]
  lineState?: 'idle' | 'loading' | 'ready' | 'error'
  lineError?: string | null
  lineJobId?: string | null
  onOpenCustomers: () => void
  onOpenQuotes: () => void
  onOpenExpenses?: () => void
  onOpenTargets?: () => void
  onLogout: () => void
  onCreate?: (draft: JobDraft) => Promise<string | null>
  onComplete?: (id: string) => Promise<string | null>
  onCancel?: (id: string) => Promise<string | null>
  onOpenLines?: (id: string) => Promise<void>
  onCollect?: (jobId: string, period: string, draft: CollectDraft) => Promise<string | null>
  onUndo?: (jobId: string, period: string) => Promise<string | null>
}

export function Jobs({
  me,
  state = 'ready',
  errorMessage,
  customers = [],
  jobs = [],
  lines = [],
  lineState = 'idle',
  lineError,
  lineJobId = null,
  onOpenCustomers,
  onOpenQuotes,
  onOpenExpenses,
  onOpenTargets,
  onLogout,
  onCreate,
  onComplete,
  onCancel,
  onOpenLines,
  onCollect,
  onUndo,
}: JobsProps) {
  const [creating, setCreating] = useState(false)
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [collecting, setCollecting] = useState<{ jobId: string; period: string } | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const canWrite = me.role === 'Owner' || me.role === 'Sales'
  const canCollect = me.role === 'Owner' || me.role === 'Finance'
  const selected = jobs.find((job) => job.id === selectedId) ?? null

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
        <button type="button" className="link" onClick={onOpenQuotes}>
          Teklifler
        </button>
        <p className="nav-current">İşler</p>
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
            {jobs.length === 0 && <h2>Henüz iş yok.</h2>}
            {jobs.length > 0 && (
              <ul className="customer-list">
                {jobs.map((job) => (
                  <li key={job.id}>
                    <h3>
                      <button
                        type="button"
                        className="link"
                        onClick={() => {
                          setSelectedId(job.id)
                          setCollecting(null)
                          void onOpenLines?.(job.id)
                        }}
                      >
                        {job.number}
                      </button>
                    </h3>
                    <p>
                      {job.customerName} · {formatAmount(job.amount)} · {job.status}
                      {job.quoteNumber ? ` · ${job.quoteNumber}` : ''}
                    </p>
                    {canWrite && job.status === 'AKTİF' && (
                      <>
                        <button type="button" onClick={() => void run(() => (onComplete ?? (async () => null))(job.id))}>
                          Tamamla
                        </button>
                        <button type="button" onClick={() => void run(() => (onCancel ?? (async () => null))(job.id))}>
                          İptal
                        </button>
                      </>
                    )}
                  </li>
                ))}
              </ul>
            )}
            {selected && lineJobId === selected.id && lineState === 'loading' && (
              <p className="status" role="status">
                Yükleniyor…
              </p>
            )}
            {selected && lineJobId === selected.id && lineState === 'error' && (
              <p className="error" role="alert">
                {lineError}
              </p>
            )}
            {selected &&
              lineJobId === selected.id &&
              lineState !== 'loading' &&
              lineState !== 'error' &&
              lines.length > 0 && (
                <ol className="revision-list">
                  {lines.map((line) => (
                    <li key={line.period}>
                      {line.period} · {formatAmount(line.amount)} · {line.status}
                      {line.collectedOn ? ` · ${line.collectedOn}` : ''}
                      {line.note ? ` · ${line.note}` : ''}
                      {line.overdue ? ' · GECİKTİ' : ''}
                      {canCollect && selected.status !== 'İPTAL' && line.status === 'BEKLIYOR' && (
                        <button
                          type="button"
                          onClick={() => setCollecting({ jobId: selected.id, period: line.period })}
                        >
                          Tahsil et
                        </button>
                      )}
                      {canCollect && selected.status !== 'İPTAL' && line.status === 'TAHSIL_EDILDI' && (
                        <button
                          type="button"
                          onClick={() =>
                            void run(() => (onUndo ?? (async () => null))(selected.id, line.period))
                          }
                        >
                          Geri al
                        </button>
                      )}
                    </li>
                  ))}
                </ol>
              )}
            {canWrite && (
              <button type="button" onClick={() => setCreating(true)}>
                Yeni iş
              </button>
            )}
            {collecting && selected?.id === collecting.jobId && (
              <CollectForm
                onSubmit={async (draft) => {
                  const message = await (onCollect ?? (async () => null))(collecting.jobId, collecting.period, draft)
                  if (!message) {
                    setCollecting(null)
                  }
                  return message
                }}
              />
            )}
            {creating && (
              <JobForm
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

type JobFormProps = {
  customers: Customer[]
  onSubmit: (draft: JobDraft) => Promise<string | null>
}

type CollectFormProps = {
  onSubmit: (draft: CollectDraft) => Promise<string | null>
}

export function CollectForm({ onSubmit }: CollectFormProps) {
  const [collectedOn, setCollectedOn] = useState('')
  const [note, setNote] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function save(event: FormEvent) {
    event.preventDefault()
    if (note.trim().length > 200) {
      setError('Not en çok 200 karakter olabilir.')
      return
    }
    setSubmitting(true)
    const message = await onSubmit({ collectedOn, note })
    setSubmitting(false)
    setError(message)
  }

  return (
    <form className="card-form" onSubmit={(event) => void save(event)}>
      <label>
        Tarih
        <input value={collectedOn} onChange={(event) => setCollectedOn(event.target.value)} />
      </label>
      <label>
        Not
        <input value={note} onChange={(event) => setNote(event.target.value)} />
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
        <button type="submit">Tahsilatı kaydet</button>
      )}
    </form>
  )
}

export function JobForm({ customers, onSubmit }: JobFormProps) {
  const [customerId, setCustomerId] = useState(customers[0]?.id ?? '')
  const [amount, setAmount] = useState('')
  const [startPeriod, setStartPeriod] = useState('')
  const [template, setTemplate] = useState('oneshot')
  const [installmentCount, setInstallmentCount] = useState('3')
  const [endPeriod, setEndPeriod] = useState('')
  const [manualLines, setManualLines] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function save(event: FormEvent) {
    event.preventDefault()
    if (!customers.some((customer) => customer.id === customerId)) {
      setError('Müşteri gerekli.')
      return
    }
    if (!isWholeAmount(amount)) {
      setError('Tutar 1 ile 999999999 arasında olmalı.')
      return
    }
    setSubmitting(true)
    const message = await onSubmit({
      customerId,
      amount,
      ...allocationFrom(template, startPeriod, installmentCount, endPeriod, manualLines),
    })
    setSubmitting(false)
    setError(message)
  }

  return (
    <form onSubmit={(event) => void save(event)}>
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
        Tutar
        <input value={amount} onChange={(event) => setAmount(event.target.value)} />
      </label>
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
        <button type="submit">İşi kaydet</button>
      )}
    </form>
  )
}

export function AllocationFields({
  startPeriod,
  template,
  installmentCount,
  endPeriod,
  manualLines,
  onStartPeriod,
  onTemplate,
  onInstallmentCount,
  onEndPeriod,
  onManualLines,
}: {
  startPeriod: string
  template: string
  installmentCount: string
  endPeriod: string
  manualLines: string
  onStartPeriod: (value: string) => void
  onTemplate: (value: string) => void
  onInstallmentCount: (value: string) => void
  onEndPeriod: (value: string) => void
  onManualLines: (value: string) => void
}) {
  return (
    <>
      <label>
        Başlangıç dönemi
        <input value={startPeriod} onChange={(event) => onStartPeriod(event.target.value)} />
      </label>
      <label>
        Dağıtım
        <select value={template} onChange={(event) => onTemplate(event.target.value)}>
          <option value="oneshot">Tek seferlik</option>
          <option value="equal">N eşit taksit</option>
          <option value="monthly">Bitişli aylık</option>
          <option value="manual">Elle</option>
        </select>
      </label>
      {template === 'equal' && (
        <label>
          Taksit sayısı
          <input value={installmentCount} onChange={(event) => onInstallmentCount(event.target.value)} />
        </label>
      )}
      {template === 'monthly' && (
        <label>
          Bitiş dönemi
          <input value={endPeriod} onChange={(event) => onEndPeriod(event.target.value)} />
        </label>
      )}
      {template === 'manual' && (
        <label>
          Satırlar
          <input value={manualLines} onChange={(event) => onManualLines(event.target.value)} />
        </label>
      )}
    </>
  )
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
