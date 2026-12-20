import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { useState } from 'react'
import { afterEach, describe, expect, it } from 'vitest'
import type { Expense, ExpenseDraft } from '../api/expenses'
import type { MemberRole } from '../api/session'
import { Expenses } from './Expenses'

afterEach(() => cleanup())

const expense: Expense = {
  id: 'e1',
  date: '2026-12-19',
  category: 'Kira',
  amount: '1000',
}

function me(role: MemberRole) {
  return { name: 'Ayşe', role, organizationName: 'Demo Organizasyon' }
}

function renderList(
  role: MemberRole,
  expenses: Expense[] = [],
  extra: {
    state?: 'loading' | 'ready' | 'error'
    errorMessage?: string | null
    onCreate?: (draft: ExpenseDraft) => Promise<string | null>
    onUpdate?: (id: string, draft: ExpenseDraft) => Promise<string | null>
  } = {},
) {
  return render(
    <Expenses
      me={me(role)}
      expenses={expenses}
      state={extra.state}
      errorMessage={extra.errorMessage}
      onOpenCustomers={() => undefined}
      onOpenQuotes={() => undefined}
      onOpenJobs={() => undefined}
      onLogout={() => undefined}
      onCreate={extra.onCreate}
      onUpdate={extra.onUpdate}
    />,
  )
}

describe('Expenses', () => {
  it('shows the empty sentence and the new expense action for the owner', () => {
    renderList('Owner')

    expect(screen.getByRole('heading', { name: 'Henüz gider yok.' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Yeni gider' })).toBeInTheDocument()
  })

  it('shows date, category and thousand-separated amount and hides the empty sentence after create', async () => {
    function Harness() {
      const [expenses, setExpenses] = useState<Expense[]>([])
      return (
        <Expenses
          me={me('Owner')}
          expenses={expenses}
          onOpenCustomers={() => undefined}
          onOpenQuotes={() => undefined}
          onOpenJobs={() => undefined}
          onLogout={() => undefined}
          onCreate={async (draft) => {
            setExpenses([
              {
                id: 'e1',
                date: draft.date,
                category: draft.category,
                amount: draft.amount.replace(/\./g, ''),
              },
            ])
            return null
          }}
        />
      )
    }

    render(<Harness />)
    expect(screen.getByRole('heading', { name: 'Henüz gider yok.' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Yeni gider' }))
    expect(screen.queryByLabelText('Not')).not.toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Tarih'), { target: { value: '2026-12-19' } })
    fireEvent.change(screen.getByLabelText('Kategori'), { target: { value: 'Kira' } })
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1.000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Gideri kaydet' }))

    expect(await screen.findByRole('heading', { name: '2026-12-19' })).toBeInTheDocument()
    expect(screen.getByText(/Kira/)).toBeInTheDocument()
    expect(screen.getByText(/1\.000/)).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Henüz gider yok.' })).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Not')).not.toBeInTheDocument()
  })

  it('keeps the old values and shows an alert when an edit is rejected', async () => {
    renderList('Owner', [expense], {
      onUpdate: async () => 'Tutar 1 ile 999999999 arasında olmalı.',
    })

    fireEvent.click(screen.getByRole('button', { name: '2026-12-19' }))
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '0' } })
    fireEvent.click(screen.getByRole('button', { name: 'Gideri kaydet' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')
    expect(screen.getByRole('heading', { name: '2026-12-19' })).toBeInTheDocument()
    expect(screen.getByText(/Kira · 1\.000/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Sil' })).not.toBeInTheDocument()
  })

  it('shows write actions to finance and lets sales and viewer read the row', () => {
    const { rerender } = renderList('Finance', [expense])
    expect(screen.getByRole('button', { name: 'Yeni gider' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: '2026-12-19' })).toBeInTheDocument()

    for (const role of ['Sales', 'Viewer'] as const) {
      rerender(
        <Expenses
          me={me(role)}
          expenses={[expense]}
          onOpenCustomers={() => undefined}
          onOpenQuotes={() => undefined}
          onOpenJobs={() => undefined}
          onLogout={() => undefined}
        />,
      )
      expect(screen.queryByRole('button', { name: 'Yeni gider' })).not.toBeInTheDocument()
      expect(screen.queryByRole('button', { name: '2026-12-19' })).not.toBeInTheDocument()
      expect(screen.getByRole('heading', { name: '2026-12-19' })).toBeInTheDocument()
      expect(screen.getByText(/Kira/)).toBeInTheDocument()
      expect(screen.getByText(/1\.000/)).toBeInTheDocument()
    }
  })

  it('shows loading and a stackless error', () => {
    const { rerender } = renderList('Owner', [], { state: 'loading' })
    expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…')

    rerender(
      <Expenses
        me={me('Owner')}
        state="error"
        errorMessage="Gider listesi alınamadı."
        expenses={[]}
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onOpenJobs={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('alert')).toHaveTextContent('Gider listesi alınamadı.')
    expect(screen.queryByText(/at /i)).not.toBeInTheDocument()
  })
})
