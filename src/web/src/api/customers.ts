export type Customer = {
  id: string
  name: string
  contact: string
  tags: string[]
}

export type CustomerDraft = {
  name: string
  contact: string
  tags: string
}

const listError = 'Müşteri listesi alınamadı.'
const writeError = 'İşlem tamamlanamadı.'

export async function fetchCustomers(fetchImpl: typeof fetch = fetch): Promise<Customer[] | string> {
  try {
    const response = await fetchImpl('/api/customers', {
      credentials: 'include',
      headers: { Accept: 'application/json' },
    })
    if (!response.ok) {
      return listError
    }
    return (await response.json()) as Customer[]
  } catch {
    return listError
  }
}

async function writeCustomer(
  path: string,
  method: 'POST' | 'PATCH',
  draft: CustomerDraft,
  fetchImpl: typeof fetch,
): Promise<Customer | string> {
  try {
    const response = await fetchImpl(path, {
      method,
      credentials: 'include',
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(draft),
    })
    if (!response.ok) {
      const problem = (await response.json().catch(() => null)) as { title?: string } | null
      return problem?.title ?? writeError
    }
    return (await response.json()) as Customer
  } catch {
    return writeError
  }
}

export function createCustomer(draft: CustomerDraft, fetchImpl: typeof fetch = fetch) {
  return writeCustomer('/api/customers', 'POST', draft, fetchImpl)
}

export function updateCustomer(id: string, draft: CustomerDraft, fetchImpl: typeof fetch = fetch) {
  return writeCustomer(`/api/customers/${id}`, 'PATCH', draft, fetchImpl)
}
