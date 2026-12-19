import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { QuoteForm } from './Pipeline'

afterEach(() => cleanup())

const customers = [{ id: 'c1', name: 'Ada Ltd', contact: '', tags: [] as string[] }]

describe('QuoteForm', () => {
  it('shows the field labels', () => {
    render(<QuoteForm customers={customers} onSubmit={async () => null} />)

    expect(screen.getByLabelText('Müşteri')).toBeInTheDocument()
    expect(screen.getByLabelText('Başlık')).toBeInTheDocument()
    expect(screen.getByLabelText('Tutar')).toBeInTheDocument()
    expect(screen.getByLabelText('Geçerlilik')).toBeInTheDocument()
    expect(screen.getByLabelText('Kapsam notu')).toBeInTheDocument()
  })

  it('shows an alert when the title is empty', async () => {
    render(<QuoteForm customers={customers} onSubmit={async () => null} />)

    fireEvent.click(screen.getByRole('button', { name: 'Teklifi kaydet' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Başlık gerekli.')
  })

  it('shows an alert for amount, kuruş, validity and missing customer', async () => {
    const { rerender } = render(<QuoteForm customers={customers} onSubmit={async () => null} />)

    fireEvent.change(screen.getByLabelText('Başlık'), { target: { value: 'Cephe' } })
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '0' } })
    fireEvent.change(screen.getByLabelText('Geçerlilik'), { target: { value: '2099-01-01' } })
    fireEvent.click(screen.getByRole('button', { name: 'Teklifi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '10,5' } })
    fireEvent.click(screen.getByRole('button', { name: 'Teklifi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1000' } })
    fireEvent.change(screen.getByLabelText('Geçerlilik'), { target: { value: '2020-01-01' } })
    fireEvent.click(screen.getByRole('button', { name: 'Teklifi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Geçerlilik bugünden önce olamaz.')

    rerender(<QuoteForm customers={[]} onSubmit={async () => null} />)
    fireEvent.change(screen.getByLabelText('Başlık'), { target: { value: 'Cephe' } })
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1000' } })
    fireEvent.change(screen.getByLabelText('Geçerlilik'), { target: { value: '2099-01-01' } })
    fireEvent.click(screen.getByRole('button', { name: 'Teklifi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Müşteri gerekli.')
  })

  it('shows loading while submitting', async () => {
    let finish!: (value: string | null) => void
    const pending = new Promise<string | null>((resolve) => {
      finish = resolve
    })
    render(<QuoteForm customers={customers} onSubmit={() => pending} />)

    fireEvent.change(screen.getByLabelText('Başlık'), { target: { value: 'Cephe' } })
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1000' } })
    fireEvent.change(screen.getByLabelText('Geçerlilik'), { target: { value: '2099-01-01' } })
    fireEvent.click(screen.getByRole('button', { name: 'Teklifi kaydet' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Gönderiliyor…')
    finish(null)
  })
})
