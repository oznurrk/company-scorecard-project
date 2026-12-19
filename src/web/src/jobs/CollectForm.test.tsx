import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { CollectForm } from './Jobs'

afterEach(() => cleanup())

describe('CollectForm', () => {
  it('shows the field labels', () => {
    render(<CollectForm onSubmit={async () => null} />)

    expect(screen.getByLabelText('Tarih')).toBeInTheDocument()
    expect(screen.getByLabelText('Not')).toBeInTheDocument()
    expect(screen.queryByLabelText('Tutar')).not.toBeInTheDocument()
  })

  it('shows an alert when collection is rejected', async () => {
    render(<CollectForm onSubmit={async () => 'Tahsil tarihi bugünden sonra olamaz.'} />)

    fireEvent.change(screen.getByLabelText('Tarih'), { target: { value: '2026-12-21' } })
    fireEvent.click(screen.getByRole('button', { name: 'Tahsilatı kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tahsil tarihi bugünden sonra olamaz.')
  })

  it('shows loading while the collection is saved', async () => {
    let release: (value: string | null) => void = () => undefined
    render(
      <CollectForm
        onSubmit={() =>
          new Promise((resolve) => {
            release = resolve
          })
        }
      />,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Tahsilatı kaydet' }))
    expect(await screen.findByRole('status')).toHaveTextContent('Gönderiliyor…')
    release(null)
  })
})
