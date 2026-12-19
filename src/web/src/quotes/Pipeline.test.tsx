import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { useState } from 'react'
import { afterEach, describe, expect, it } from 'vitest'
import type { MemberRole } from '../api/session'
import type { Quote } from '../api/quotes'
import { Pipeline } from './Pipeline'

afterEach(() => cleanup())

const customer = { id: 'c1', name: 'Ada Ltd', contact: '', tags: [] as string[] }

const draft: Quote = {
  id: 'q1',
  customerId: 'c1',
  number: 'TKF-2026-001',
  customerName: 'Ada Ltd',
  title: 'Cephe',
  amount: '1000',
  status: 'TASLAK',
  ownerName: 'Ayşe',
  ageDays: 0,
  validUntil: '2099-01-01',
  scopeNote: '',
}

function me(role: MemberRole) {
  return { name: 'Ayşe', role, organizationName: 'Demo Organizasyon' }
}

describe('Pipeline', () => {
  it('shows draft number, title, formatted amount and TASLAK', () => {
    render(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[draft]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )

    expect(screen.getByText(/TKF-2026-001/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Cephe' })).toBeInTheDocument()
    expect(screen.getByText(/1\.000/)).toBeInTheDocument()
    expect(screen.getByText(/TASLAK/)).toBeInTheDocument()
  })

  it('lets the owner edit a draft', async () => {
    const updates: string[] = []
    render(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[draft]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
        onUpdate={async (_id, next) => {
          updates.push(next.title)
          return null
        }}
      />,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Düzenle' }))
    fireEvent.change(screen.getByLabelText('Başlık'), { target: { value: 'Yeni cephe' } })
    fireEvent.click(screen.getByRole('button', { name: 'Teklifi kaydet' }))

    await waitFor(() => expect(updates).toEqual(['Yeni cephe']))
  })

  it('reloads the form when another draft is edited', () => {
    render(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[
          draft,
          { ...draft, id: 'q2', number: 'TKF-2026-002', title: 'Cati', amount: '2000' },
        ]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )

    fireEvent.click(screen.getAllByRole('button', { name: 'Düzenle' })[0])
    expect(screen.getByLabelText('Başlık')).toHaveValue('Cephe')
    fireEvent.click(screen.getAllByRole('button', { name: 'Düzenle' })[1])
    expect(screen.getByLabelText('Başlık')).toHaveValue('Cati')
    expect(screen.getByLabelText('Tutar')).toHaveValue('2000')
  })

  it('closes the draft form when a new quote starts', () => {
    render(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[draft]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Düzenle' }))
    fireEvent.click(screen.getByRole('button', { name: 'Yeni teklif' }))
    expect(screen.getAllByLabelText('Başlık')).toHaveLength(1)
    expect(screen.getByLabelText('Başlık')).toHaveValue('')
  })

  it('asks for a customer, then shows the empty pipeline and the new quote action', () => {
    const { rerender } = render(
      <Pipeline
        me={me('Owner')}
        customers={[]}
        quotes={[]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('heading', { name: 'Önce müşteri ekleyin.' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Yeni teklif' })).not.toBeInTheDocument()

    rerender(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('heading', { name: 'Açık teklif yok.' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Yeni teklif' })).toBeInTheDocument()
  })

  it('shows the new quote action only to owner and sales', () => {
    const { rerender } = render(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('button', { name: 'Yeni teklif' })).toBeInTheDocument()

    rerender(
      <Pipeline
        me={me('Sales')}
        customers={[customer]}
        quotes={[]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('button', { name: 'Yeni teklif' })).toBeInTheDocument()

    for (const role of ['Finance', 'Viewer'] as const) {
      rerender(
        <Pipeline
          me={me(role)}
          customers={[customer]}
          quotes={[]}
          onOpenCustomers={() => undefined}
          onLogout={() => undefined}
        />,
      )
      expect(screen.queryByRole('button', { name: 'Yeni teklif' })).not.toBeInTheDocument()
    }
  })

  it('shows revisions for the selected quote', () => {
    render(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[{ ...draft, status: 'REVİZYONDA', amount: '1800' }]}
        revisions={[
          { version: 0, amount: '1000', scopeNote: '', current: false },
          { version: 1, amount: '1800', scopeNote: 'ek', current: true },
        ]}
        revisionState="ready"
        revisionQuoteId="q1"
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Cephe' }))
    expect(screen.getByText(/R0 · 1\.000/)).toBeInTheDocument()
    expect(screen.getByText(/R1 · 1\.800/)).toBeInTheDocument()
    expect(screen.getByText(/geçerli/)).toBeInTheDocument()
  })

  it('shows loading and a stack-free error', () => {
    const { rerender } = render(
      <Pipeline
        me={me('Owner')}
        state="loading"
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…')

    rerender(
      <Pipeline
        me={me('Owner')}
        state="error"
        errorMessage="Teklif listesi alınamadı."
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('alert')).toHaveTextContent('Teklif listesi alınamadı.')
    expect(screen.queryByText(/at \w+/)).not.toBeInTheDocument()
  })

  it('shows revision loading and a stack-free revision error', () => {
    const { rerender } = render(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[{ ...draft, status: 'GÖNDERİLDİ' }]}
        revisionState="loading"
        revisionQuoteId="q1"
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'Cephe' }))
    expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…')

    rerender(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[{ ...draft, status: 'GÖNDERİLDİ' }]}
        revisionState="error"
        revisionQuoteId="q1"
        revisionError="Teklif listesi alınamadı."
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )
    fireEvent.click(screen.getByRole('button', { name: 'Cephe' }))
    expect(screen.getByRole('alert')).toHaveTextContent('Teklif listesi alınamadı.')
    expect(screen.queryByText(/at \w+/)).not.toBeInTheDocument()
  })

  it('hides revisions that belong to another quote', () => {
    render(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[
          { ...draft, status: 'GÖNDERİLDİ' },
          { ...draft, id: 'q2', number: 'TKF-2026-002', title: 'Cati', status: 'GÖNDERİLDİ' },
        ]}
        revisions={[{ version: 0, amount: '1000', scopeNote: '', current: true }]}
        revisionState="ready"
        revisionQuoteId="q1"
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Cati' }))
    expect(screen.queryByText(/R0 · 1\.000/)).not.toBeInTheDocument()
  })

  it('wins a sent quote from the start period and allocation form', async () => {
    const sent = { ...draft, status: 'GÖNDERİLDİ' }
    const wins: { id: string; startPeriod: string; template: string }[] = []
    function Harness() {
      const [quotes, setQuotes] = useState([sent])
      return (
        <Pipeline
          me={me('Owner')}
          customers={[customer]}
          quotes={quotes}
          onOpenCustomers={() => undefined}
          onLogout={() => undefined}
          onWin={async (id, allocation) => {
            wins.push({ id, startPeriod: allocation.startPeriod, template: allocation.template })
            setQuotes([])
            return null
          }}
        />
      )
    }

    render(<Harness />)

    fireEvent.click(screen.getByRole('button', { name: 'Kazan' }))
    expect(screen.getByLabelText('Başlangıç dönemi')).toBeInTheDocument()
    expect(screen.getByLabelText('Dağıtım')).toBeInTheDocument()
    fireEvent.change(screen.getByLabelText('Başlangıç dönemi'), { target: { value: '2026-12' } })
    fireEvent.click(screen.getByRole('button', { name: 'Kazanmayı kaydet' }))

    await waitFor(() => expect(wins).toEqual([{ id: 'q1', startPeriod: '2026-12', template: 'oneshot' }]))
    expect(screen.queryByRole('button', { name: 'Cephe' })).not.toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Açık teklif yok.' })).toBeInTheDocument()
  })

  it('shows loading while a win is saved', async () => {
    let resolveWin!: (value: string | null) => void
    const pending = new Promise<string | null>((resolve) => {
      resolveWin = resolve
    })
    render(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[{ ...draft, status: 'GÖNDERİLDİ' }]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
        onWin={() => pending}
      />,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Kazan' }))
    fireEvent.click(screen.getByRole('button', { name: 'Kazanmayı kaydet' }))
    expect(await screen.findByRole('status')).toHaveTextContent('Gönderiliyor…')
    resolveWin(null)
  })

  it('shows an alert when winning is rejected', async () => {
    render(
      <Pipeline
        me={me('Owner')}
        customers={[customer]}
        quotes={[{ ...draft, status: 'GÖNDERİLDİ' }]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
        onWin={async () => 'Yalnız gönderilmiş teklif kazanılır.'}
      />,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Kazan' }))
    fireEvent.click(screen.getByRole('button', { name: 'Kazanmayı kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Yalnız gönderilmiş teklif kazanılır.')
  })

  it('shows the win action to sales', () => {
    render(
      <Pipeline
        me={me('Sales')}
        customers={[customer]}
        quotes={[{ ...draft, status: 'GÖNDERİLDİ' }]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.getByRole('button', { name: 'Kazan' })).toBeInTheDocument()
  })

  it('hides the win action from finance and viewer', () => {
    const sent = { ...draft, status: 'GÖNDERİLDİ' }
    const { rerender } = render(
      <Pipeline
        me={me('Finance')}
        customers={[customer]}
        quotes={[sent]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.queryByRole('button', { name: 'Kazan' })).not.toBeInTheDocument()

    rerender(
      <Pipeline
        me={me('Viewer')}
        customers={[customer]}
        quotes={[sent]}
        onOpenCustomers={() => undefined}
        onLogout={() => undefined}
      />,
    )
    expect(screen.queryByRole('button', { name: 'Kazan' })).not.toBeInTheDocument()
  })
})
