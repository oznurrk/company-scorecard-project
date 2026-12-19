export type Quote = {
  id: string
  customerId: string
  number: string
  customerName: string
  title: string
  amount: string
  status: string
  ownerName: string
  ageDays: number
  validUntil: string
  scopeNote: string
}

export type QuoteRevision = {
  version: number
  amount: string
  scopeNote: string
  current: boolean
}

export type QuoteDraft = {
  customerId: string
  title: string
  amount: string
  validUntil: string
  scopeNote: string
}

const listError = 'Teklif listesi alınamadı.'
const writeError = 'İşlem tamamlanamadı.'

export async function fetchQuotes(fetchImpl: typeof fetch = fetch): Promise<Quote[] | string> {
  try {
    const response = await fetchImpl('/api/quotes', {
      credentials: 'include',
      headers: { Accept: 'application/json' },
    })
    if (!response.ok) {
      return listError
    }
    return (await response.json()) as Quote[]
  } catch {
    return listError
  }
}

export async function fetchRevisions(
  id: string,
  fetchImpl: typeof fetch = fetch,
): Promise<QuoteRevision[] | string> {
  try {
    const response = await fetchImpl(`/api/quotes/${id}/revisions`, {
      credentials: 'include',
      headers: { Accept: 'application/json' },
    })
    if (!response.ok) {
      return listError
    }
    return (await response.json()) as QuoteRevision[]
  } catch {
    return listError
  }
}

async function writeQuote(
  path: string,
  method: 'POST' | 'PATCH',
  body: unknown,
  fetchImpl: typeof fetch,
): Promise<Quote | string> {
  try {
    const response = await fetchImpl(path, {
      method,
      credentials: 'include',
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
    if (!response.ok) {
      const problem = (await response.json().catch(() => null)) as { title?: string } | null
      return problem?.title ?? writeError
    }
    return (await response.json()) as Quote
  } catch {
    return writeError
  }
}

export function createQuote(draft: QuoteDraft, fetchImpl: typeof fetch = fetch) {
  return writeQuote('/api/quotes', 'POST', draft, fetchImpl)
}

export function updateQuote(id: string, draft: QuoteDraft, fetchImpl: typeof fetch = fetch) {
  return writeQuote(`/api/quotes/${id}`, 'PATCH', draft, fetchImpl)
}

export function sendQuote(id: string, fetchImpl: typeof fetch = fetch) {
  return writeQuote(`/api/quotes/${id}/send`, 'POST', undefined, fetchImpl)
}

export function reviseQuote(
  id: string,
  amount: string,
  scopeNote: string,
  fetchImpl: typeof fetch = fetch,
) {
  return writeQuote(`/api/quotes/${id}/revisions`, 'POST', { amount, scopeNote }, fetchImpl)
}

export function loseQuote(id: string, reason: string, fetchImpl: typeof fetch = fetch) {
  return writeQuote(`/api/quotes/${id}/lose`, 'POST', { reason }, fetchImpl)
}

export function withdrawQuote(id: string, fetchImpl: typeof fetch = fetch) {
  return writeQuote(`/api/quotes/${id}/withdraw`, 'POST', undefined, fetchImpl)
}

export function winQuote(
  id: string,
  allocation: {
    template: string
    startPeriod: string
    installmentCount?: number
    endPeriod?: string
    lines?: { period: string; amount: string }[]
  },
  fetchImpl: typeof fetch = fetch,
) {
  return writeQuote(`/api/quotes/${id}/win`, 'POST', allocation, fetchImpl)
}

export function formatAmount(amount: string): string {
  const digits = amount.replace(/\D/g, '')
  if (digits.length === 0) {
    return amount
  }
  return Number(digits).toLocaleString('tr-TR')
}
