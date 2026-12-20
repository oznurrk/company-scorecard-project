import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { useState } from 'react'
import { afterEach, describe, expect, it } from 'vitest'
import type { Target, TargetChange, TargetDraft } from '../api/targets'
import type { MemberRole } from '../api/session'
import { Targets } from './Targets'

afterEach(() => cleanup())

const target: Target = {
  id: 't1',
  period: '2026-12',
  amount: '1000',
}

const change: TargetChange = {
  actorName: 'Ayşe',
  changedOn: '2026-12-20',
  changedAt: '01:00',
  oldAmount: '1000',
}

function me(role: MemberRole) {
  return { name: 'Ayşe', role, organizationName: 'Demo Organizasyon' }
}

function renderList(
  role: MemberRole,
  targets: Target[] = [],
  extra: {
    state?: 'loading' | 'ready' | 'error'
    errorMessage?: string | null
    history?: TargetChange[]
    historyState?: 'idle' | 'loading' | 'ready' | 'error'
    historyTargetId?: string | null
    onCreate?: (draft: TargetDraft) => Promise<string | null>
    onUpdate?: (id: string, amount: string) => Promise<string | null>
    onOpenHistory?: (id: string) => Promise<void>
  } = {},
) {
  return render(
    <Targets
      me={me(role)}
      targets={targets}
      state={extra.state}
      errorMessage={extra.errorMessage}
      history={extra.history}
      historyState={extra.historyState}
      historyTargetId={extra.historyTargetId}
      onOpenCustomers={() => undefined}
      onOpenQuotes={() => undefined}
      onOpenJobs={() => undefined}
      onOpenExpenses={() => undefined}
      onLogout={() => undefined}
      onCreate={extra.onCreate}
      onUpdate={extra.onUpdate}
      onOpenHistory={extra.onOpenHistory}
    />,
  )
}

describe('Targets', () => {
  it('shows the empty sentence and the new target action for the owner', () => {
    renderList('Owner')

    expect(screen.getByRole('heading', { name: 'Henüz hedef yok.' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Yeni hedef' })).toBeInTheDocument()
  })

  it('shows period and thousand-separated amount and hides the empty sentence after create', async () => {
    function Harness() {
      const [targets, setTargets] = useState<Target[]>([])
      return (
        <Targets
          me={me('Owner')}
          targets={targets}
          onOpenCustomers={() => undefined}
          onOpenQuotes={() => undefined}
          onOpenJobs={() => undefined}
          onOpenExpenses={() => undefined}
          onLogout={() => undefined}
          onCreate={async (draft) => {
            setTargets([
              {
                id: 't1',
                period: draft.period,
                amount: draft.amount.replace(/\./g, ''),
              },
            ])
            return null
          }}
        />
      )
    }

    render(<Harness />)
    expect(screen.getByRole('heading', { name: 'Henüz hedef yok.' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Yeni hedef' }))
    fireEvent.change(screen.getByLabelText('Dönem'), { target: { value: '2026-12' } })
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1.000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Hedefi kaydet' }))

    expect(await screen.findByRole('heading', { name: '2026-12' })).toBeInTheDocument()
    expect(screen.getByText('1.000')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Henüz hedef yok.' })).not.toBeInTheDocument()
  })

  it('keeps the old amount and period when an edit is rejected and shows history', async () => {
    renderList('Owner', [target], {
      history: [change],
      historyState: 'ready',
      historyTargetId: 't1',
      onUpdate: async () => 'Tutar 1 ile 999999999 arasında olmalı.',
      onOpenHistory: async () => undefined,
    })

    fireEvent.click(screen.getByRole('button', { name: '2026-12' }))
    expect(screen.getByText(/Dönem 2026-12/)).toBeInTheDocument()
    expect(screen.queryByLabelText('Dönem')).not.toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '0' } })
    fireEvent.click(screen.getByRole('button', { name: 'Hedefi kaydet' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')
    expect(screen.getByRole('heading', { name: '2026-12' })).toBeInTheDocument()
    expect(screen.getByText('1.000')).toBeInTheDocument()
    expect(screen.getByText(/Ayşe · 2026-12-20 01:00 · 1\.000/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Sil' })).not.toBeInTheDocument()
  })

  it('shows write actions only to the owner and lets other roles read the row and history', () => {
    const { rerender } = renderList('Owner', [target], {
      history: [change],
      historyState: 'ready',
      historyTargetId: 't1',
    })
    expect(screen.getByRole('button', { name: 'Yeni hedef' })).toBeInTheDocument()

    for (const role of ['Finance', 'Sales', 'Viewer'] as const) {
      rerender(
        <Targets
          me={me(role)}
          targets={[target]}
          history={[change]}
          historyState="ready"
          historyTargetId="t1"
          onOpenCustomers={() => undefined}
          onOpenQuotes={() => undefined}
          onOpenJobs={() => undefined}
          onOpenExpenses={() => undefined}
          onLogout={() => undefined}
        />,
      )
      expect(screen.queryByRole('button', { name: 'Yeni hedef' })).not.toBeInTheDocument()
      expect(screen.getByRole('heading', { name: '2026-12' })).toBeInTheDocument()
      expect(screen.getByText('1.000')).toBeInTheDocument()
      expect(screen.getByText(/Ayşe · 2026-12-20 01:00 · 1\.000/)).toBeInTheDocument()
    }
  })

  it('shows loading and a stackless error', () => {
    const { rerender } = renderList('Owner', [], { state: 'loading' })
    expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…')

    rerender(
      <Targets
        me={me('Owner')}
        state="error"
        errorMessage="Hedef listesi alınamadı."
        targets={[]}
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onOpenJobs={() => undefined}
        onOpenExpenses={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('alert')).toHaveTextContent('Hedef listesi alınamadı.')
    expect(screen.queryByText(/at /i)).not.toBeInTheDocument()
  })
})
