import { cleanup, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import type { MemberRole } from '../api/session'
import { EmptyCustomers } from './EmptyCustomers'

afterEach(() => cleanup())

function me(role: MemberRole) {
  return { name: 'Ayşe', role, organizationName: 'Demo Organizasyon' }
}

describe('EmptyCustomers', () => {
  it('shows the empty sentence and no scorecard numbers', () => {
    render(<EmptyCustomers me={me('Owner')} onLogout={() => undefined} />)

    expect(screen.getByRole('heading', { name: 'Henüz müşteri yok.' })).toBeInTheDocument()
    expect(screen.queryByText(/teklif hattı/i)).not.toBeInTheDocument()
    expect(screen.queryByText(/kahraman/i)).not.toBeInTheDocument()
    expect(screen.queryByText(/hedef→gerçekleşme/i)).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Hedefler' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Yeni müşteri' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Teklifler' })).toBeInTheDocument()
  })

  it('shows the organization name action only to the owner', () => {
    const { rerender } = render(<EmptyCustomers me={me('Owner')} onLogout={() => undefined} />)
    expect(screen.getByLabelText('Kurum adı')).toBeInTheDocument()

    for (const role of ['Viewer', 'Sales', 'Finance'] as const) {
      rerender(<EmptyCustomers me={me(role)} onLogout={() => undefined} />)
      expect(screen.queryByLabelText('Kurum adı')).not.toBeInTheDocument()
      expect(screen.queryByRole('button', { name: 'Kaydet' })).not.toBeInTheDocument()
      if (role === 'Sales') {
        expect(screen.getByRole('button', { name: 'Yeni müşteri' })).toBeInTheDocument()
      } else {
        expect(screen.queryByRole('button', { name: 'Yeni müşteri' })).not.toBeInTheDocument()
      }
    }
  })

  it('shows the tag on the card', () => {
    render(
      <EmptyCustomers
        me={me('Owner')}
        customers={[{ id: '1', name: 'Ada Ltd', contact: '', tags: ['vip'] }]}
        onLogout={() => undefined}
      />,
    )

    expect(screen.getByRole('heading', { name: 'Ada Ltd' })).toBeInTheDocument()
    expect(screen.getByText('vip')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Henüz müşteri yok.' })).not.toBeInTheDocument()
  })

  it('shows loading and a stack-free error', () => {
    const { rerender } = render(
      <EmptyCustomers me={me('Owner')} state="loading" onLogout={() => undefined} />,
    )
    expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…')

    rerender(
      <EmptyCustomers
        me={me('Owner')}
        state="error"
        errorMessage="Oturum alınamadı."
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('alert')).toHaveTextContent('Oturum alınamadı.')
    expect(screen.queryByText(/at \w+/)).not.toBeInTheDocument()
  })
})
