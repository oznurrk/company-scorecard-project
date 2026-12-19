import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { CustomerForm } from './EmptyCustomers'

afterEach(() => cleanup())

describe('CustomerForm', () => {
  it('shows the field labels and an alert when the name is empty', () => {
    render(<CustomerForm onSubmit={async () => null} />)

    expect(screen.getByLabelText('Unvan')).toBeInTheDocument()
    expect(screen.getByLabelText('İletişim')).toBeInTheDocument()
    expect(screen.getByLabelText('Etiketler')).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Kartı kaydet' }))
    expect(screen.getByRole('alert')).toHaveTextContent('Unvan gerekli.')
  })

  it('shows a sending status while the form submits', async () => {
    let resolveSave!: (value: string | null) => void
    const pending = new Promise<string | null>((resolve) => {
      resolveSave = resolve
    })

    render(<CustomerForm onSubmit={() => pending} />)
    fireEvent.change(screen.getByLabelText('Unvan'), { target: { value: 'Ada Ltd' } })
    fireEvent.click(screen.getByRole('button', { name: 'Kartı kaydet' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Gönderiliyor…')
    resolveSave(null)
  })
})
