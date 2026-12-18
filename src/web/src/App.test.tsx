import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import App, { EMPTY_STATE_TEXT } from './App'
import type { Me, SessionResult } from './api/session'

afterEach(() => cleanup())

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
    expect(screen.queryByText(/hedef/i)).not.toBeInTheDocument()
    expect(screen.queryByText('Yeni müşteri')).not.toBeInTheDocument()
  })

  it('returns to the welcome shell after logout', async () => {
    render(
      <App
        loadHealth={async () => ({ ok: true })}
        loadSession={async () => ({ state: 'ready', me: owner })}
        submitLogout={async () => undefined}
      />,
    )

    fireEvent.click(await screen.findByRole('button', { name: 'Çıkış' }))

    expect(await screen.findByRole('heading', { name: 'Şirket Karnesi' })).toBeInTheDocument()
    expect(await screen.findByText(EMPTY_STATE_TEXT)).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Henüz müşteri yok.' })).not.toBeInTheDocument()
  })
})
