import { useState, type FormEvent } from 'react'
import type { Customer, CustomerDraft } from '../api/customers'
import type { Me } from '../api/session'

type EmptyCustomersProps = {
  me: Me
  state?: 'loading' | 'ready' | 'error'
  errorMessage?: string | null
  customers?: Customer[]
  onLogout: () => void
  onRename?: (name: string) => Promise<string | null>
  onSave?: (draft: CustomerDraft, id?: string) => Promise<string | null>
  onOpenQuotes?: () => void
  onOpenJobs?: () => void
  onOpenExpenses?: () => void
  onOpenTargets?: () => void
}

type Editing = {
  id?: string
  name: string
  contact: string
  tags: string
}

export function EmptyCustomers({
  me,
  state = 'ready',
  errorMessage,
  customers = [],
  onLogout,
  onRename,
  onSave,
  onOpenQuotes,
  onOpenJobs,
  onOpenExpenses,
  onOpenTargets,
}: EmptyCustomersProps) {
  const [orgName, setOrgName] = useState(me.organizationName ?? '')
  const [renameError, setRenameError] = useState<string | null>(null)
  const [editing, setEditing] = useState<Editing | null>(null)
  const canWrite = me.role === 'Owner' || me.role === 'Sales'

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
        <button type="button" className="link" onClick={() => onOpenQuotes?.()}>
          Teklifler
        </button>
        <button type="button" className="link" onClick={() => onOpenJobs?.()}>
          İşler
        </button>
        <button type="button" className="link" onClick={() => onOpenExpenses?.()}>
          Giderler
        </button>
        <button type="button" className="link" onClick={() => onOpenTargets?.()}>
          Hedefler
        </button>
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
            {customers.length === 0 && <h2>Henüz müşteri yok.</h2>}
            {customers.length > 0 && (
              <ul className="customer-list">
                {customers.map((customer) => (
                  <li key={customer.id}>
                    <h3>
                      {canWrite ? (
                        <button
                          type="button"
                          className="link"
                          onClick={() =>
                            setEditing({
                              id: customer.id,
                              name: customer.name,
                              contact: customer.contact,
                              tags: customer.tags.join(', '),
                            })
                          }
                        >
                          {customer.name}
                        </button>
                      ) : (
                        customer.name
                      )}
                    </h3>
                    {customer.tags.length > 0 && <p>{customer.tags.join(', ')}</p>}
                  </li>
                ))}
              </ul>
            )}
            {canWrite && (
              <button type="button" onClick={() => setEditing({ name: '', contact: '', tags: '' })}>
                Yeni müşteri
              </button>
            )}
            {editing && (
              <CustomerForm
                key={editing.id ?? 'new'}
                initial={editing}
                onSubmit={async (draft) => {
                  const message = await (onSave ?? (async () => null))(draft, editing.id)
                  if (!message) {
                    setEditing(null)
                  }
                  return message
                }}
              />
            )}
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

type CustomerFormProps = {
  initial?: { name: string; contact: string; tags: string }
  onSubmit: (draft: CustomerDraft) => Promise<string | null>
}

export function CustomerForm({ initial, onSubmit }: CustomerFormProps) {
  const [name, setName] = useState(initial?.name ?? '')
  const [contact, setContact] = useState(initial?.contact ?? '')
  const [tags, setTags] = useState(initial?.tags ?? '')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function save(event: FormEvent) {
    event.preventDefault()
    if (name.trim().length === 0) {
      setError('Unvan gerekli.')
      return
    }
    setSubmitting(true)
    setError(null)
    const message = await onSubmit({ name, contact, tags })
    setSubmitting(false)
    if (message) {
      setError(message)
    }
  }

  return (
    <form className="card-form" onSubmit={save}>
      <label>
        Unvan
        <input value={name} onChange={(event) => setName(event.target.value)} />
      </label>
      <label>
        İletişim
        <input value={contact} onChange={(event) => setContact(event.target.value)} />
      </label>
      <label>
        Etiketler
        <input value={tags} onChange={(event) => setTags(event.target.value)} />
      </label>
      {submitting ? (
        <p className="status" role="status">
          Gönderiliyor…
        </p>
      ) : (
        <button type="submit">Kartı kaydet</button>
      )}
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
    </form>
  )
}
