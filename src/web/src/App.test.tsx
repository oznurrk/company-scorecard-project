import { cleanup, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import App, { EMPTY_STATE_TEXT } from './App'

afterEach(() => cleanup())

describe('App shell', () => {
  it('shows brand name Şirket Karnesi', async () => {
    render(<App loadHealth={async () => ({ ok: true })} />)
    expect(screen.getByRole('heading', { name: 'Şirket Karnesi' })).toBeInTheDocument()
    await waitFor(() => expect(screen.getByText(EMPTY_STATE_TEXT)).toBeInTheDocument())
  })

  it('shows exact empty-state copy and no scorecard heroes or quotes', async () => {
    render(<App loadHealth={async () => ({ ok: true })} />)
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

    render(<App loadHealth={() => pending} />)
    expect(screen.getByRole('status')).toHaveTextContent('Yükleniyor…')

    resolveHealth({ ok: true })
    await waitFor(() => expect(screen.getByText(EMPTY_STATE_TEXT)).toBeInTheDocument())
  })
})
