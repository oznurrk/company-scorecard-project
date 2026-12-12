import { useState, type FormEvent } from 'react'

type AuthFormProps = {
  submitLogin?: (email: string, password: string) => Promise<string | null>
  submitRegister?: (name: string, email: string, password: string) => Promise<string | null>
  onSuccess: () => void
}

export function AuthForm({
  submitLogin,
  submitRegister,
  onSuccess,
}: AuthFormProps) {
  const [mode, setMode] = useState<'login' | 'register'>('login')
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function onSubmit(event: FormEvent) {
    event.preventDefault()
    setSubmitting(true)
    setError(null)
    const message =
      mode === 'login'
        ? await (submitLogin ?? (async () => 'Giriş başarısız.'))(email, password)
        : await (submitRegister ?? (async () => 'Kayıt başarısız.'))(name, email, password)
    setSubmitting(false)
    if (message) {
      setError(message)
      return
    }
    onSuccess()
  }

  return (
    <form className="auth-form" onSubmit={onSubmit}>
      <p className="lede">{mode === 'login' ? 'Yönetim karnesine giriş' : 'Hesap oluştur'}</p>

      {mode === 'register' && (
        <label className="field">
          Ad
          <input value={name} onChange={(event) => setName(event.target.value)} autoComplete="name" />
        </label>
      )}

      <label className="field">
        E-posta
        <input
          type="text"
          value={email}
          onChange={(event) => setEmail(event.target.value)}
          autoComplete="username"
          placeholder="ornek@sirketiniz.com"
        />
      </label>

      <label className="field">
        Parola
        <span className="password-row">
          <input
            type={showPassword ? 'text' : 'password'}
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            autoComplete={mode === 'login' ? 'current-password' : 'new-password'}
            placeholder="Parolanızı girin"
          />
          <button type="button" onClick={() => setShowPassword((value) => !value)}>
            {showPassword ? 'Parolayı gizle' : 'Parolayı göster'}
          </button>
        </span>
      </label>

      {submitting && (
        <p className="status" role="status">
          Gönderiliyor…
        </p>
      )}

      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}

      <button type="submit" disabled={submitting}>
        {mode === 'login' ? 'Giriş yap' : 'Kayıt ol'}
      </button>

      {mode === 'login' ? (
        <p className="switch">
          Hesabın yok mu?{' '}
          <button type="button" className="link" onClick={() => setMode('register')}>
            Kayıt ol
          </button>
        </p>
      ) : (
        <p className="switch">
          Hesabın var mı?{' '}
          <button type="button" className="link" onClick={() => setMode('login')}>
            Giriş yap
          </button>
        </p>
      )}
    </form>
  )
}
