import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import App, { EMPTY_STATE_TEXT } from './App'
import type { Me, SessionResult } from './api/session'

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})

const anonymous = async (): Promise<SessionResult> => ({ state: 'anonymous' })

const owner: Me = {
  name: 'Ayşe',
  role: 'Owner',
  organizationName: 'Demo Organizasyon',
}

describe('App shell', () => {
  it('shows brand name Şirket Karnesi', async () => {
    render(<App loadHealth={async () => ({ ok: true })} loadSession={anonymous} />)
    expect(screen.getByRole('heading', { name: 'Şirket Karnesi' })).toBeInTheDocument()
    await waitFor(() => expect(screen.getByText(EMPTY_STATE_TEXT)).toBeInTheDocument())
  })

  it('shows exact empty-state copy and no scorecard heroes or quotes', async () => {
    render(<App loadHealth={async () => ({ ok: true })} loadSession={anonymous} />)
    await waitFor(() => expect(screen.getByText(EMPTY_STATE_TEXT)).toBeInTheDocument())
    expect(screen.queryByText(/teklif hattı/i)).not.toBeInTheDocument()
    expect(screen.queryByText(/kahraman/i)).not.toBeInTheDocument()
    expect(screen.queryByText(/hedef→gerçekleşme/i)).not.toBeInTheDocument()
  })

  it('shows error state when health fails', async () => {
    render(
      <App
        loadHealth={async () => ({
          ok: false,
          message: 'Sağlık kontrolü başarısız. API’ye ulaşılamıyor.',
        })}
        loadSession={anonymous}
      />,
    )
    expect(
      await screen.findByRole('alert'),
    ).toHaveTextContent('Sağlık kontrolü başarısız. API’ye ulaşılamıyor.')
  })

  it('exposes loading state before empty', async () => {
    let resolveHealth!: (value: { ok: true }) => void
    const pending = new Promise<{ ok: true }>((resolve) => {
      resolveHealth = resolve
    })

    render(<App loadHealth={() => pending} loadSession={anonymous} />)
    expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…')

    resolveHealth({ ok: true })
    await waitFor(() => expect(screen.getByText(EMPTY_STATE_TEXT)).toBeInTheDocument())
  })

  it('opens the empty customer list after login and shows no scorecard numbers', async () => {
    let signedIn = false
    render(
      <App
        loadHealth={async () => ({ ok: true })}
        loadSession={async () => (signedIn ? { state: 'ready', me: owner } : { state: 'anonymous' })}
        loadCustomers={async () => []}
        loadQuotes={async () => []}
        loadJobs={async () => []}
        loadExpenses={async () => []}
        loadTargets={async () => []}
        submitLogin={async () => {
          signedIn = true
          return null
        }}
      />,
    )

    fireEvent.click(await screen.findByRole('button', { name: 'Giriş' }))
    fireEvent.change(screen.getByLabelText('E-posta'), { target: { value: 'ayse@demo.test' } })
    fireEvent.change(screen.getByLabelText('Parola'), { target: { value: 'parola123' } })
    fireEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))

    expect(await screen.findByRole('heading', { name: 'Henüz müşteri yok.' })).toBeInTheDocument()
    expect(screen.queryByText(EMPTY_STATE_TEXT)).not.toBeInTheDocument()
    expect(screen.queryByText(/teklif hattı/i)).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Hedefler' })).toBeInTheDocument()
    expect(screen.queryByText(/kahraman/i)).not.toBeInTheDocument()
    expect(screen.queryByText(/hedef→gerçekleşme/i)).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Yeni müşteri' })).toBeInTheDocument()
  })

  it('returns to the welcome shell after logout', async () => {
    render(
      <App
        loadHealth={async () => ({ ok: true })}
        loadSession={async () => ({ state: 'ready', me: owner })}
        loadCustomers={async () => []}
        loadQuotes={async () => []}
        loadJobs={async () => []}
        loadExpenses={async () => []}
        loadTargets={async () => []}
        submitLogout={async () => undefined}
      />,
    )

    fireEvent.click(await screen.findByRole('button', { name: 'Çıkış' }))

    expect(await screen.findByRole('heading', { name: 'Şirket Karnesi' })).toBeInTheDocument()
    expect(await screen.findByText(EMPTY_STATE_TEXT)).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Henüz müşteri yok.' })).not.toBeInTheDocument()
  })

  it('shows the created customer and removes the empty sentence', async () => {
    const cards: { id: string; name: string; contact: string; tags: string[] }[] = []
    render(
      <App
        loadHealth={async () => ({ ok: true })}
        loadSession={async () => ({ state: 'ready', me: owner })}
        loadCustomers={async () => cards.map((card) => ({ ...card, tags: [...card.tags] }))}
        loadQuotes={async () => []}
        loadJobs={async () => []}
        loadExpenses={async () => []}
        loadTargets={async () => []}
        writeCustomer={async (draft) => {
          const saved = {
            id: '1',
            name: draft.name.trim(),
            contact: draft.contact.trim(),
            tags: draft.tags
              .split(',')
              .map((tag) => tag.trim())
              .filter((tag) => tag.length > 0),
          }
          cards.push(saved)
          return saved
        }}
      />,
    )

    fireEvent.click(await screen.findByRole('button', { name: 'Yeni müşteri' }))
    fireEvent.change(screen.getByLabelText('Unvan'), { target: { value: 'Ada Ltd' } })
    fireEvent.change(screen.getByLabelText('Etiketler'), { target: { value: 'vip' } })
    fireEvent.click(screen.getByRole('button', { name: 'Kartı kaydet' }))

    expect(await screen.findByRole('heading', { name: 'Ada Ltd' })).toBeInTheDocument()
    expect(screen.getByText('vip')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Henüz müşteri yok.' })).not.toBeInTheDocument()
    expect(screen.queryByText(/teklif hattı/i)).not.toBeInTheDocument()
  })

  it('shows the edited name in the list', async () => {
    const cards = [{ id: '1', name: 'Eski', contact: '', tags: [] as string[] }]
    render(
      <App
        loadHealth={async () => ({ ok: true })}
        loadSession={async () => ({ state: 'ready', me: owner })}
        loadCustomers={async () => cards.map((card) => ({ ...card, tags: [...card.tags] }))}
        loadQuotes={async () => []}
        loadJobs={async () => []}
        loadExpenses={async () => []}
        loadTargets={async () => []}
        writeCustomer={async (draft, id) => {
          const saved = {
            id: id ?? '1',
            name: draft.name,
            contact: draft.contact,
            tags: [] as string[],
          }
          const index = cards.findIndex((card) => card.id === saved.id)
          if (index >= 0) {
            cards[index] = saved
          }
          return saved
        }}
      />,
    )

    fireEvent.click(await screen.findByRole('button', { name: 'Eski' }))
    fireEvent.change(screen.getByLabelText('Unvan'), { target: { value: 'Yeni Unvan' } })
    fireEvent.click(screen.getByRole('button', { name: 'Kartı kaydet' }))

    expect(await screen.findByRole('heading', { name: 'Yeni Unvan' })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Eski' })).not.toBeInTheDocument()
  })

  it('keeps the customer screen and opens the pipeline from Teklifler', async () => {
    render(
      <App
        loadHealth={async () => ({ ok: true })}
        loadSession={async () => ({ state: 'ready', me: owner })}
        loadCustomers={async () => []}
        loadQuotes={async () => []}
        loadJobs={async () => []}
        loadExpenses={async () => []}
        loadTargets={async () => []}
      />,
    )

    expect(await screen.findByRole('heading', { name: 'Henüz müşteri yok.' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Yeni müşteri' })).toBeInTheDocument()
    expect(screen.queryByText(/teklif hattı/i)).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Teklifler' }))

    expect(await screen.findByRole('heading', { name: 'Önce müşteri ekleyin.' })).toBeInTheDocument()
    expect(screen.queryByText(/teklif hattı/i)).not.toBeInTheDocument()
  })

  it('keeps customer and pipeline empty sentences and opens jobs from İşler', async () => {
    render(
      <App
        loadHealth={async () => ({ ok: true })}
        loadSession={async () => ({ state: 'ready', me: owner })}
        loadCustomers={async () => [{ id: 'c1', name: 'Ada Ltd', contact: '', tags: [] }]}
        loadQuotes={async () => []}
        loadJobs={async () => []}
        loadExpenses={async () => []}
        loadTargets={async () => []}
      />,
    )

    expect(await screen.findByRole('heading', { name: 'Ada Ltd' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Teklifler' }))
    expect(await screen.findByRole('heading', { name: 'Açık teklif yok.' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'İşler' }))
    expect(await screen.findByRole('heading', { name: 'Henüz iş yok.' })).toBeInTheDocument()
  })

  it('keeps the empty sentences and opens the expense list from Giderler', async () => {
    const { unmount } = render(
      <App
        loadHealth={async () => ({ ok: true })}
        loadSession={async () => ({ state: 'ready', me: owner })}
        loadCustomers={async () => []}
        loadQuotes={async () => []}
        loadJobs={async () => []}
        loadExpenses={async () => []}
        loadTargets={async () => []}
      />,
    )

    expect(await screen.findByRole('heading', { name: 'Henüz müşteri yok.' })).toBeInTheDocument()
    unmount()

    render(
      <App
        loadHealth={async () => ({ ok: true })}
        loadSession={async () => ({ state: 'ready', me: owner })}
        loadCustomers={async () => [{ id: 'c1', name: 'Ada Ltd', contact: '', tags: [] }]}
        loadQuotes={async () => []}
        loadJobs={async () => []}
        loadExpenses={async () => []}
        loadTargets={async () => []}
      />,
    )

    expect(await screen.findByRole('heading', { name: 'Ada Ltd' })).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Teklifler' }))
    expect(await screen.findByRole('heading', { name: 'Açık teklif yok.' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'İşler' }))
    expect(await screen.findByRole('heading', { name: 'Henüz iş yok.' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Giderler' }))
    expect(await screen.findByRole('heading', { name: 'Henüz gider yok.' })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Hedefler' }))
    expect(await screen.findByRole('heading', { name: 'Henüz hedef yok.' })).toBeInTheDocument()
    expect(screen.queryByText(/kahraman/i)).not.toBeInTheDocument()
    expect(screen.queryByText(/hedef→gerçekleşme/i)).not.toBeInTheDocument()
  })

  it('keeps the newly selected job lines when collect finishes after the switch', async () => {
    const jobs = [
      {
        id: 'j1',
        customerId: 'c1',
        quoteId: null,
        quoteNumber: null,
        number: 'İŞ-001',
        customerName: 'Ada Ltd',
        amount: '1000',
        status: 'AKTİF',
      },
      {
        id: 'j2',
        customerId: 'c1',
        quoteId: null,
        quoteNumber: null,
        number: 'İŞ-002',
        customerName: 'Ada Ltd',
        amount: '2000',
        status: 'AKTİF',
      },
    ]
    let releaseCollect!: () => void
    const collectPending = new Promise<void>((resolve) => {
      releaseCollect = resolve
    })
    let releaseSecondPlan!: () => void
    const secondPlanPending = new Promise<void>((resolve) => {
      releaseSecondPlan = resolve
    })
    let collectFinished = false

    vi.stubGlobal('fetch', async (input: RequestInfo) => {
      const url = String(input)
      if (url === '/api/jobs/j1/lines') {
        return new Response(
          JSON.stringify([{ period: '2026-12', amount: '1000', status: 'BEKLIYOR', overdue: false }]),
          { status: 200, headers: { 'Content-Type': 'application/json' } },
        )
      }
      if (url === '/api/jobs/j2/lines') {
        await secondPlanPending
        return new Response(
          JSON.stringify([{ period: '2026-11', amount: '2000', status: 'BEKLIYOR', overdue: true }]),
          { status: 200, headers: { 'Content-Type': 'application/json' } },
        )
      }
      if (url === '/api/jobs/j1/lines/2026-12/collect') {
        await collectPending
        collectFinished = true
        return new Response(
          JSON.stringify({
            period: '2026-12',
            amount: '1000',
            status: 'TAHSIL_EDILDI',
            collectedOn: '2026-12-19',
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } },
        )
      }
      return new Response('missing', { status: 404 })
    })

    render(
      <App
        loadHealth={async () => ({ ok: true })}
        loadSession={async () => ({ state: 'ready', me: owner })}
        loadCustomers={async () => [{ id: 'c1', name: 'Ada Ltd', contact: '', tags: [] }]}
        loadQuotes={async () => []}
        loadJobs={async () => jobs}
        loadExpenses={async () => []}
        loadTargets={async () => []}
      />,
    )

    fireEvent.click(await screen.findByRole('button', { name: 'İşler' }))
    fireEvent.click(await screen.findByRole('button', { name: 'İŞ-001' }))
    expect(await screen.findByText(/2026-12/)).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Tahsil et' }))
    fireEvent.click(screen.getByRole('button', { name: 'Tahsilatı kaydet' }))
    expect(await screen.findByRole('status')).toHaveTextContent('Gönderiliyor…')

    fireEvent.click(screen.getByRole('button', { name: 'İŞ-002' }))
    expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…')

    releaseCollect()
    await waitFor(() => expect(collectFinished).toBe(true))
    await expect(screen.findByText(/2026-12/, undefined, { timeout: 400 })).rejects.toThrow()
    expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…')

    releaseSecondPlan()
    expect(await screen.findByText(/2026-11/)).toBeInTheDocument()
    expect(screen.queryByText(/2026-12/)).not.toBeInTheDocument()
  })
})
