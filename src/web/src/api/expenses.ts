export type Expense = {
  id: string
  date: string
  category: string
  amount: string
}

export type ExpenseDraft = {
  date: string
  category: string
  amount: string
}

export const EXPENSE_CATEGORIES = ['Kira', 'Maaş', 'Yazılım', 'Pazarlama', 'Diğer'] as const

const listError = 'Gider listesi alınamadı.'
const writeError = 'İşlem tamamlanamadı.'

export async function fetchExpenses(fetchImpl: typeof fetch = fetch): Promise<Expense[] | string> {
  try {
    const response = await fetchImpl('/api/expenses', {
      credentials: 'include',
      headers: { Accept: 'application/json' },
    })
    if (!response.ok) {
      return listError
    }
    return (await response.json()) as Expense[]
  } catch {
    return listError
  }
}

async function writeExpense(
  path: string,
  draft: ExpenseDraft,
  fetchImpl: typeof fetch,
): Promise<Expense | string> {
  try {
    const response = await fetchImpl(path, {
      method: 'POST',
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
    return (await response.json()) as Expense
  } catch {
    return writeError
  }
}

export function createExpense(draft: ExpenseDraft, fetchImpl: typeof fetch = fetch) {
  return writeExpense('/api/expenses', draft, fetchImpl)
}

export function updateExpense(id: string, draft: ExpenseDraft, fetchImpl: typeof fetch = fetch) {
  return writeExpense(`/api/expenses/${id}`, draft, fetchImpl)
}
