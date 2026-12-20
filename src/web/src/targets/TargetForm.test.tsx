import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { TargetForm } from './Targets'

afterEach(() => cleanup())

describe('TargetForm', () => {
  it('shows the field labels', () => {
    render(<TargetForm onSubmit={async () => null} />)

    expect(screen.getByLabelText('Dönem')).toBeInTheDocument()
    expect(screen.getByLabelText('Tutar')).toBeInTheDocument()
  })

  it('shows an alert for a rejected amount or period and accepts a thousand separator', async () => {
    const submitted: string[] = []
    render(
      <TargetForm
        onSubmit={async (draft) => {
          submitted.push(`${draft.period}:${draft.amount}`)
          return null
        }}
      />,
    )

    fireEvent.change(screen.getByLabelText('Dönem'), { target: { value: '2026-12' } })
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '0' } })
    fireEvent.click(screen.getByRole('button', { name: 'Hedefi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '10,5' } })
    fireEvent.click(screen.getByRole('button', { name: 'Hedefi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')

    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '10.5' } })
    fireEvent.click(screen.getByRole('button', { name: 'Hedefi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Tutar 1 ile 999999999 arasında olmalı.')

    fireEvent.change(screen.getByLabelText('Dönem'), { target: { value: '2026-13' } })
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Hedefi kaydet' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Dönem YYYY-MM olmalı.')

    fireEvent.change(screen.getByLabelText('Dönem'), { target: { value: '2026-12' } })
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1.000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Hedefi kaydet' }))
    expect(submitted).toEqual(['2026-12:1.000'])
  })

  it('shows loading while the target is saved', async () => {
    let resolveSave!: (value: string | null) => void
    const pending = new Promise<string | null>((resolve) => {
      resolveSave = resolve
    })
    render(<TargetForm onSubmit={() => pending} />)

    fireEvent.change(screen.getByLabelText('Dönem'), { target: { value: '2026-12' } })
    fireEvent.change(screen.getByLabelText('Tutar'), { target: { value: '1.000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Hedefi kaydet' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Gönderiliyor…')
    resolveSave(null)
  })
})
