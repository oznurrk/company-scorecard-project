import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import type { Job } from '../api/jobs'
import type { MemberRole } from '../api/session'
import { Jobs } from './Jobs'

afterEach(() => cleanup())

const customer = { id: 'c1', name: 'Ada Ltd', contact: '', tags: [] as string[] }

const job: Job = {
  id: 'j1',
  customerId: 'c1',
  quoteId: 'q1',
  quoteNumber: 'TKF-2026-001',
  number: 'İŞ-001',
  customerName: 'Ada Ltd',
  amount: '1000',
  status: 'AKTİF',
}

function me(role: MemberRole) {
  return { name: 'Ayşe', role, organizationName: 'Demo Organizasyon' }
}

describe('Jobs', () => {
  it('shows the empty sentence and the new job action for the owner', () => {
    render(
      <Jobs
        me={me('Owner')}
        customers={[customer]}
        jobs={[]}
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
      />,
    )

    expect(screen.getByRole('heading', { name: 'Henüz iş yok.' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Yeni iş' })).toBeInTheDocument()
  })

  it('shows number, customer, formatted amount, status and source quote', () => {
    render(
      <Jobs
        me={me('Owner')}
        customers={[customer]}
        jobs={[job]}
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
      />,
    )

    expect(screen.getByRole('button', { name: 'İŞ-001' })).toBeInTheDocument()
    expect(screen.getByText(/Ada Ltd/)).toBeInTheDocument()
    expect(screen.getByText(/1\.000/)).toBeInTheDocument()
    expect(screen.getByText(/AKTİF/)).toBeInTheDocument()
    expect(screen.getByText(/TKF-2026-001/)).toBeInTheDocument()
  })

  it('shows the new job action to sales', () => {
    render(
      <Jobs
        me={me('Sales')}
        customers={[customer]}
        jobs={[]}
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('button', { name: 'Yeni iş' })).toBeInTheDocument()
  })

  it('hides the new job action from finance and viewer', () => {
    const { rerender } = render(
      <Jobs
        me={me('Finance')}
        customers={[customer]}
        jobs={[]}
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.queryByRole('button', { name: 'Yeni iş' })).not.toBeInTheDocument()

    rerender(
      <Jobs
        me={me('Viewer')}
        customers={[customer]}
        jobs={[]}
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.queryByRole('button', { name: 'Yeni iş' })).not.toBeInTheDocument()
  })

  it('shows loading and a stackless error on the list and the plan', () => {
    const { rerender } = render(
      <Jobs
        me={me('Owner')}
        state="loading"
        customers={[customer]}
        jobs={[]}
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…')

    rerender(
      <Jobs
        me={me('Owner')}
        state="error"
        errorMessage="İş listesi alınamadı."
        customers={[customer]}
        jobs={[]}
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('alert')).toHaveTextContent('İş listesi alınamadı.')
    expect(screen.queryByText(/at /i)).not.toBeInTheDocument()

    rerender(
      <Jobs
        me={me('Owner')}
        customers={[customer]}
        jobs={[job]}
        lineState="loading"
        lineJobId="j1"
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
        onOpenLines={async () => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
    expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…')

    rerender(
      <Jobs
        me={me('Owner')}
        customers={[customer]}
        jobs={[job]}
        lineState="error"
        lineError="Gelir planı alınamadı."
        lineJobId="j1"
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
    expect(screen.getByRole('alert')).toHaveTextContent('Gelir planı alınamadı.')
    expect(screen.queryByText(/at /i)).not.toBeInTheDocument()
  })

  it('shows collected date, note and thousand separators on the plan', () => {
    render(
      <Jobs
        me={me('Owner')}
        customers={[customer]}
        jobs={[job]}
        lines={[
          {
            period: '2026-12',
            amount: '1800',
            status: 'TAHSIL_EDILDI',
            collectedOn: '2026-12-19',
            note: 'nakit',
            overdue: false,
          },
        ]}
        lineState="ready"
        lineJobId="j1"
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
        onOpenLines={async () => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
    expect(screen.getByText(/2026-12 · 1\.800 · TAHSIL_EDILDI · 2026-12-19 · nakit/)).toBeInTheDocument()
  })

  it('shows GECİKTİ from the server flag and hides it on current or collected lines', () => {
    const { rerender } = render(
      <Jobs
        me={me('Owner')}
        customers={[customer]}
        jobs={[job]}
        lines={[{ period: '2026-11', amount: '1000', status: 'BEKLIYOR', overdue: true }]}
        lineState="ready"
        lineJobId="j1"
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
        onOpenLines={async () => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
    expect(screen.getByText(/GECİKTİ/)).toBeInTheDocument()
    expect(screen.getByText(/BEKLIYOR/)).toBeInTheDocument()

    rerender(
      <Jobs
        me={me('Owner')}
        customers={[customer]}
        jobs={[job]}
        lines={[{ period: '2026-12', amount: '1000', status: 'BEKLIYOR', overdue: false }]}
        lineState="ready"
        lineJobId="j1"
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
        onOpenLines={async () => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
    expect(screen.queryByText(/GECİKTİ/)).not.toBeInTheDocument()

    rerender(
      <Jobs
        me={me('Owner')}
        customers={[customer]}
        jobs={[job]}
        lines={[
          {
            period: '2026-11',
            amount: '1000',
            status: 'TAHSIL_EDILDI',
            collectedOn: '2026-12-19',
            overdue: false,
          },
        ]}
        lineState="ready"
        lineJobId="j1"
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
        onOpenLines={async () => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
    expect(screen.queryByText(/GECİKTİ/)).not.toBeInTheDocument()
  })

  it('shows collect actions to finance and hides them from sales and viewer', () => {
    const waiting = [{ period: '2026-11', amount: '1000', status: 'BEKLIYOR', overdue: true }]
    const collected = [
      {
        period: '2026-11',
        amount: '1000',
        status: 'TAHSIL_EDILDI',
        collectedOn: '2026-12-19',
        note: 'finans',
        overdue: false,
      },
    ]
    const { rerender } = render(
      <Jobs
        me={me('Finance')}
        customers={[customer]}
        jobs={[job]}
        lines={waiting}
        lineState="ready"
        lineJobId="j1"
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
        onOpenLines={async () => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
    expect(screen.getByRole('button', { name: 'Tahsil et' })).toBeInTheDocument()

    rerender(
      <Jobs
        me={me('Finance')}
        customers={[customer]}
        jobs={[job]}
        lines={collected}
        lineState="ready"
        lineJobId="j1"
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
        onOpenLines={async () => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
    expect(screen.getByRole('button', { name: 'Geri al' })).toBeInTheDocument()

    for (const role of ['Sales', 'Viewer'] as const) {
      rerender(
        <Jobs
          me={me(role)}
          customers={[customer]}
          jobs={[job]}
          lines={collected}
          lineState="ready"
          lineJobId="j1"
          onOpenCustomers={() => undefined}
          onOpenQuotes={() => undefined}
          onLogout={() => undefined}
          onOpenLines={async () => undefined}
        />,
      )
      fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
      expect(screen.queryByRole('button', { name: 'Tahsil et' })).not.toBeInTheDocument()
      expect(screen.queryByRole('button', { name: 'Geri al' })).not.toBeInTheDocument()
      expect(screen.getByText(/2026-12-19/)).toBeInTheDocument()
      expect(screen.getByText(/finans/)).toBeInTheDocument()
    }

    rerender(
      <Jobs
        me={me('Viewer')}
        customers={[customer]}
        jobs={[job]}
        lines={waiting}
        lineState="ready"
        lineJobId="j1"
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
        onOpenLines={async () => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
    expect(screen.getByText(/GECİKTİ/)).toBeInTheDocument()
  })

  it('closes the collect form when another job is selected', () => {
    const other: Job = { ...job, id: 'j2', number: 'İŞ-002' }
    render(
      <Jobs
        me={me('Owner')}
        customers={[customer]}
        jobs={[job, other]}
        lines={[{ period: '2026-12', amount: '1000', status: 'BEKLIYOR', overdue: false }]}
        lineState="ready"
        lineJobId="j1"
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
        onOpenLines={async () => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
    fireEvent.click(screen.getByRole('button', { name: 'Tahsil et' }))
    expect(screen.getByLabelText('Tarih')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-002' }))
    expect(screen.queryByLabelText('Tarih')).not.toBeInTheDocument()
  })

  it('keeps the collected line and shows an alert when undo is rejected', async () => {
    render(
      <Jobs
        me={me('Owner')}
        customers={[customer]}
        jobs={[job]}
        lines={[
          {
            period: '2026-12',
            amount: '1000',
            status: 'TAHSIL_EDILDI',
            collectedOn: '2026-12-19',
            overdue: false,
          },
        ]}
        lineState="ready"
        lineJobId="j1"
        onOpenCustomers={() => undefined}
        onOpenQuotes={() => undefined}
        onLogout={() => undefined}
        onOpenLines={async () => undefined}
        onUndo={async () => 'Satır geri alınamaz.'}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'İŞ-001' }))
    fireEvent.click(screen.getByRole('button', { name: 'Geri al' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Satır geri alınamaz.')
    expect(screen.getByText(/TAHSIL_EDILDI/)).toBeInTheDocument()
  })
})
