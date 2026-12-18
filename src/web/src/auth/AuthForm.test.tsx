import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { AuthForm } from './AuthForm'

afterEach(() => cleanup())

describe('AuthForm', () => {
  it('shows field labels before anything is submitted', () => {
    render(<AuthForm onSuccess={() => undefined} submitLogin={async () => null} />)

    expect(screen.getByLabelText('E-posta')).toBeInTheDocument()
    expect(screen.getByLabelText('Parola')).toBeInTheDocument()
  })

  it('shows a loading status while the form is submitting', () => {
    render(
      <AuthForm
        onSuccess={() => undefined}
        submitLogin={() => new Promise(() => undefined)}
      />,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))

    expect(screen.getByRole('status')).toHaveTextContent('Gönderiliyor…')
  })

  it('shows an alert when sign-in fails', async () => {
    render(
      <AuthForm
        onSuccess={() => undefined}
        submitLogin={async () => 'E-posta veya parola hatalı.'}
      />,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('E-posta veya parola hatalı.')
  })
})
