export type HealthResult =
  | { ok: true }
  | { ok: false; message: string }

const defaultBase = ''

export async function fetchHealth(
  fetchImpl: typeof fetch = fetch,
  baseUrl: string = defaultBase,
): Promise<HealthResult> {
  try {
    const response = await fetchImpl(`${baseUrl}/health`, {
      headers: { Accept: 'application/json' },
    })
    if (!response.ok) {
      return { ok: false, message: 'Sağlık kontrolü başarısız. API’ye ulaşılamıyor.' }
    }
    return { ok: true }
  } catch {
    return { ok: false, message: 'Sağlık kontrolü başarısız. API’ye ulaşılamıyor.' }
  }
}
