import { useState, type FormEvent } from 'react'
import { EXPENSE_CATEGORIES, type Expense, type ExpenseDraft } from '../api/expenses'
import { formatAmount } from '../api/quotes'
import type { Me } from '../api/session'

type ExpensesProps = {
  me: Me
  state?: 'loading' | 'ready' | 'error'
  errorMessage?: string | null
  expenses?: Expense[]
  onOpenCustomers: () => void
  onOpenQuotes: () => void
  onOpenJobs: () => void
  onOpenTargets?: () => void
  onLogout: () => void
  onCreate?: (draft: ExpenseDraft) => Promise<string | null>
  onUpdate?: (id: string, draft: ExpenseDraft) => Promise<string | null>
}

export function Expenses({
  me,
  state = 'ready',
  errorMessage,
  expenses = [],
  onOpenCustomers,
  onOpenQuotes,
  onOpenJobs,
  onOpenTargets,
  onLogout,
  onCreate,
  onUpdate,
}: ExpensesProps) {
  const [creating, setCreating] = useState(false)
  const [editing, setEditing] = useState<Expense | null>(null)
  const canWrite = me.role === 'Owner' || me.role === 'Finance'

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
        <p className="nav-current">Giderler</p>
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
            {expenses.length === 0 && <h2>Henüz gider yok.</h2>}
            {expenses.length > 0 && (
              <ul className="customer-list">
                {expenses.map((expense) => (
                  <li key={expense.id}>
                    <h3>
                      {canWrite ? (
                        <button
                          type="button"
                          className="link"
                          onClick={() => {
                            setCreating(false)
                            setEditing(expense)
                          }}
                        >
                          {expense.date}
                        </button>
                      ) : (
                        expense.date
                      )}
                    </h3>
                    <p>
                      {expense.category} · {formatAmount(expense.amount)}
                    </p>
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
                Yeni gider
              </button>
            )}
            {creating && canWrite && (
              <ExpenseForm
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
              <ExpenseForm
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
          </>
        )}
      </div>
    </section>
  )
}

type ExpenseFormProps = {
  initial?: Expense
  onSubmit: (draft: ExpenseDraft) => Promise<string | null>
}

export function ExpenseForm({ initial, onSubmit }: ExpenseFormProps) {
  const [date, setDate] = useState(initial?.date ?? '')
  const [category, setCategory] = useState(initial?.category ?? EXPENSE_CATEGORIES[0])
  const [amount, setAmount] = useState(initial?.amount ?? '')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function save(event: FormEvent) {
    event.preventDefault()
    if (!isWholeAmount(amount)) {
      setError('Tutar 1 ile 999999999 arasında olmalı.')
      return
    }
    setSubmitting(true)
    const message = await onSubmit({ date, category, amount })
    setSubmitting(false)
    setError(message)
  }

  return (
    <form className="card-form" onSubmit={(event) => void save(event)}>
      <label>
        Tarih
        <input value={date} onChange={(event) => setDate(event.target.value)} />
      </label>
      <label>
        Kategori
        <select value={category} onChange={(event) => setCategory(event.target.value)}>
          {EXPENSE_CATEGORIES.map((item) => (
            <option key={item} value={item}>
              {item}
            </option>
          ))}
        </select>
      </label>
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
        <button type="submit">Gideri kaydet</button>
      )}
    </form>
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
