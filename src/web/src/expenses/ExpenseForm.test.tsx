import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { ExpenseForm } from './Expenses'

afterEach(() => cleanup())

describe('ExpenseForm', () => {
  it('shows the field labels and no note field', () => {
    render(<ExpenseForm onSubmit={async () => null} />)

    expect(screen.getByLabelText('Tarih')).toBeInTheDocument()
    expect(screen.getByLabelText('Kategori')).toBeInTheDocument()
    expect(screen.getByLabelText('Tutar')).toBeInTheDocument()
    expect(screen.queryByLabelText('Not')).not.toBeInTheDocument()
  })

  it('shows an alert for a rejected amount and accepts a thousand separator', async () => {
    const submitted: string[] = []
    render(
      <ExpenseForm
        onSubmit={async (draft) => {
          submitted.push(draft.amount)
          return null
        }}
      />,
    )

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '0' } })
    fireEvent.click(screen.getByRole('button', { name: 'Gideri kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '10,5' } })
    fireEvent.click(screen.getByRole('button', { name: 'Gideri kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '10.5' } })
    fireEvent.click(screen.getByRole('button', { name: 'Gideri kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1.000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Gideri kaydet' }))
    expect(submitted).toEqual(['1.000'])
  })

  it('shows loading while the expense is saved', async () => {
    let resolveSave!: (value: string | null) => void
    const pending = new Promise<string | null>((resolve) => {
      resolveSave = resolve
    })
    render(<ExpenseForm onSubmit={() => pending} />)

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1.000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Gideri kaydet' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Gönderiliyor…')
    resolveSave(null)
  })
})
