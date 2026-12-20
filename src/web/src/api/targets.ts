export type Target = {
  id: string
  period: string
  amount: string
}

export type TargetDraft = {
  period: string
  amount: string
}

export type TargetChange = {
  actorName: string
  changedOn: string
  changedAt: string
  oldAmount: string
}

const listError = 'Hedef listesi alınamadı.'
const historyError = 'Tarihçe alınamadı.'
const writeError = 'İşlem tamamlanamadı.'

export async function fetchTargets(fetchImpl: typeof fetch = fetch): Promise<Target[] | string> {
  try {
    const response = await fetchImpl('/api/targets', {
      credentials: 'include',
      headers: { Accept: 'application/json' },
    })
    if (!response.ok) {
      return listError
    }
    return (await response.json()) as Target[]
  } catch {
    return listError
  }
}

export async function fetchTargetHistory(
  id: string,
  fetchImpl: typeof fetch = fetch,
): Promise<TargetChange[] | string> {
  try {
    const response = await fetchImpl(`/api/targets/${id}/history`, {
      credentials: 'include',
      headers: { Accept: 'application/json' },
    })
    if (!response.ok) {
      return historyError
    }
    return (await response.json()) as TargetChange[]
  } catch {
    return historyError
  }
}

async function writeTarget(
  path: string,
  body: { period?: string; amount: string },
  fetchImpl: typeof fetch,
): Promise<Target | string> {
  try {
    const response = await fetchImpl(path, {
      method: 'POST',
      credentials: 'include',
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(body),
    })
    if (!response.ok) {
      const problem = (await response.json().catch(() => null)) as { title?: string } | null
      return problem?.title ?? writeError
    }
    return (await response.json()) as Target
  } catch {
    return writeError
  }
}

export function createTarget(draft: TargetDraft, fetchImpl: typeof fetch = fetch) {
  return writeTarget('/api/targets', draft, fetchImpl)
}

export function updateTarget(id: string, amount: string, fetchImpl: typeof fetch = fetch) {
  return writeTarget(`/api/targets/${id}`, { amount }, fetchImpl)
}
