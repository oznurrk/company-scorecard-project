import { useState, type FormEvent } from 'react'
import type { Me } from '../api/session'

type EmptyCustomersProps = {
  me: Me
  state?: 'loading' | 'ready' | 'error'
  errorMessage?: string | null
  onLogout: () => void
  onRename?: (name: string) => Promise<string | null>
}

export function EmptyCustomers({
  me,
  state = 'ready',
  errorMessage,
  onLogout,
  onRename,
}: EmptyCustomersProps) {
  const [orgName, setOrgName] = useState(me.organizationName ?? '')
  const [renameError, setRenameError] = useState<string | null>(null)

  async function saveOrg(event: FormEvent) {
    event.preventDefault()
    if (!onRename) {
      return
    }
    const message = await onRename(orgName)
    setRenameError(message)
  }

  return (
    <section className="customers">
      <aside className="sidebar">
        <p className="brand-mark">Şirket Karnesi</p>
        <p className="nav-current">Müşteriler</p>
      </aside>
      <div className="customers-main">
        <header className="topbar">
          <p className="person">{me.name}</p>
          <button type="button" onClick={onLogout}>
            Çıkış
          </button>
        </header>

        {state === 'loading' && (
          <p className="status" role="status">
            Yükleniyor…
          </p>
        )}

        {state === 'error' && (
          <p className="error" role="alert">
            {errorMessage}
          </p>
        )}

        {state === 'ready' && (
          <>
            <h2>Henüz müşteri yok.</h2>
            {me.role === 'Owner' && (
              <form className="rename" onSubmit={saveOrg}>
                <label>
                  Kurum adı
                  <input value={orgName} onChange={(event) => setOrgName(event.target.value)} />
                </label>
                <button type="submit">Kaydet</button>
                {renameError && (
                  <p className="error" role="alert">
                    {renameError}
                  </p>
                )}
              </form>
            )}
          </>
        )}
      </div>
    </section>
  )
}
