export type Job = {
  id: string
  customerId: string
  quoteId: string | null
  quoteNumber: string | null
  number: string
  customerName: string
  amount: string
  status: string
}

export type RevenueLine = {
  period: string
  amount: string
  status: string
  collectedOn?: string | null
  note?: string | null
  overdue?: boolean
}

export type CollectDraft = {
  collectedOn: string
  note: string
}

export type AllocationDraft = {
  template: string
  startPeriod: string
  installmentCount?: number
  endPeriod?: string
  lines?: { period: string; amount: string }[]
}

export type JobDraft = AllocationDraft & {
  customerId: string
  amount: string
}

export function allocationFrom(
  template: string,
  startPeriod: string,
  installmentCount: string,
  endPeriod: string,
  manualLines: string,
): AllocationDraft {
  const draft: AllocationDraft = { template, startPeriod }
  if (template === 'equal') {
    draft.installmentCount = Number(installmentCount)
  }
  if (template === 'monthly') {
    draft.endPeriod = endPeriod
  }
  if (template === 'manual') {
    draft.lines = manualLines
      .split(',')
      .map((part) => part.trim())
      .filter((part) => part.length > 0)
      .map((part) => {
        const [period, amount] = part.split(':')
        return { period: period?.trim() ?? '', amount: amount?.trim() ?? '' }
      })
  }
  return draft
}

const listError = 'İş listesi alınamadı.'
const planError = 'Gelir planı alınamadı.'
const writeError = 'İşlem tamamlanamadı.'

export async function fetchJobs(fetchImpl: typeof fetch = fetch): Promise<Job[] | string> {
  try {
    const response = await fetchImpl('/api/jobs', {
      credentials: 'include',
      headers: { Accept: 'application/json' },
    })
    if (!response.ok) {
      return listError
    }
    return (await response.json()) as Job[]
  } catch {
    return listError
  }
}

export async function fetchJobLines(
  id: string,
  fetchImpl: typeof fetch = fetch,
): Promise<RevenueLine[] | string> {
  try {
    const response = await fetchImpl(`/api/jobs/${id}/lines`, {
      credentials: 'include',
      headers: { Accept: 'application/json' },
    })
    if (!response.ok) {
      return planError
    }
    return (await response.json()) as RevenueLine[]
  } catch {
    return planError
  }
}

async function writeJob(
  path: string,
  body: unknown,
  fetchImpl: typeof fetch,
): Promise<Job | string> {
  try {
    const response = await fetchImpl(path, {
      method: 'POST',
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
    return (await response.json()) as Job
  } catch {
    return writeError
  }
}

export function createJob(draft: JobDraft, fetchImpl: typeof fetch = fetch) {
  return writeJob('/api/jobs', draft, fetchImpl)
}

export function completeJob(id: string, fetchImpl: typeof fetch = fetch) {
  return writeJob(`/api/jobs/${id}/complete`, undefined, fetchImpl)
}

export function cancelJob(id: string, fetchImpl: typeof fetch = fetch) {
  return writeJob(`/api/jobs/${id}/cancel`, undefined, fetchImpl)
}

async function writeLine(
  path: string,
  body: unknown,
  fetchImpl: typeof fetch,
): Promise<RevenueLine | string> {
  try {
    const response = await fetchImpl(path, {
      method: 'POST',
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
    return (await response.json()) as RevenueLine
  } catch {
    return writeError
  }
}

export function collectLine(
  jobId: string,
  period: string,
  draft: CollectDraft,
  fetchImpl: typeof fetch = fetch,
) {
  return writeLine(`/api/jobs/${jobId}/lines/${period}/collect`, draft, fetchImpl)
}

export function undoCollect(jobId: string, period: string, fetchImpl: typeof fetch = fetch) {
  return writeLine(`/api/jobs/${jobId}/lines/${period}/undo`, undefined, fetchImpl)
}
