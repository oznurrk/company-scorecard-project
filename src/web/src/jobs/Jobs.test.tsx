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
})
