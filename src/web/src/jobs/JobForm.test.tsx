import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { JobForm } from './Jobs'

afterEach(() => cleanup())

const customers = [{ id: 'c1', name: 'Ada Ltd', contact: '', tags: [] as string[] }]

describe('JobForm', () => {
  it('shows the field labels', () => {
    render(<JobForm customers={customers} onSubmit={async () => null} />)

    expect(screen.getByLabelText('Müşteri')).toBeInTheDocument()
    expect(screen.getByLabelText('Tutar')).toBeInTheDocument()
    expect(screen.getByLabelText('Başlangıç dönemi')).toBeInTheDocument()
    expect(screen.getByLabelText('Dağıtım')).toBeInTheDocument()
    expect(screen.getByRole('option', { name: 'Ada Ltd' })).toBeInTheDocument()
  })

  it('shows an alert for amount and missing customer', async () => {
    const { rerender } = render(<JobForm customers={customers} onSubmit={async () => null} />)

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '0' } })
    fireEvent.click(screen.getByRole('button', { name: 'İşi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '10,5' } })
    fireEvent.click(screen.getByRole('button', { name: 'İşi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '10.5' } })
    fireEvent.click(screen.getByRole('button', { name: 'İşi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')

    rerender(<JobForm customers={[]} onSubmit={async () => null} />)
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1000' } })
    fireEvent.click(screen.getByRole('button', { name: 'İşi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Müşteri gerekli.')
  })

  it('shows loading while the job is saved', async () => {
    let resolveSave!: (value: string | null) => void
    const pending = new Promise<string | null>((resolve) => {
      resolveSave = resolve
    })
    render(<JobForm customers={customers} onSubmit={() => pending} />)

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1.000' } })
    fireEvent.click(screen.getByRole('button', { name: 'İşi kaydet' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Gönderiliyor…')
    resolveSave(null)
  })
})
