export type MemberRole = 'Owner' | 'Sales' | 'Finance' | 'Viewer'

export type Me = {
  name: string
  role: MemberRole
  organizationName: string | null
}

export type SessionResult =
  | { state: 'anonymous' }
  | { state: 'ready'; me: Me }
  | { state: 'error'; message: string }

const sessionError = 'Oturum alınamadı.'

export async function fetchSession(fetchImpl: typeof fetch = fetch): Promise<SessionResult> {
  try {
    const response = await fetchImpl('/api/me', {
      credentials: 'include',
      headers: { Accept: 'application/json' },
    })
    if (response.status === 401) {
      return { state: 'anonymous' }
    }
    if (!response.ok) {
      return { state: 'error', message: sessionError }
    }
    const body = (await response.json()) as Me
    return {
      state: 'ready',
      me: {
        name: body.name,
        role: body.role,
        organizationName: body.organizationName,
      },
    }
  } catch {
    return { state: 'error', message: sessionError }
  }
}

async function postJson(
  path: string,
  payload: object,
  fetchImpl: typeof fetch,
): Promise<string | null> {
  try {
    const response = await fetchImpl(path, {
      method: 'POST',
      credentials: 'include',
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(payload),
    })
    if (response.ok) {
      return null
    }
    const problem = (await response.json().catch(() => null)) as { title?: string } | null
    return problem?.title ?? 'İşlem tamamlanamadı.'
  } catch {
    return 'İşlem tamamlanamadı.'
  }
}

export function login(email: string, password: string, fetchImpl: typeof fetch = fetch) {
  return postJson('/api/auth/login', { email, password }, fetchImpl)
}

export function register(
  name: string,
  email: string,
  password: string,
  fetchImpl: typeof fetch = fetch,
) {
  return postJson('/api/auth/register', { name, email, password }, fetchImpl)
}

export function logout(fetchImpl: typeof fetch = fetch) {
  return fetchImpl('/api/auth/logout', { method: 'POST', credentials: 'include' })
}

export async function renameOrganization(
  name: string,
  fetchImpl: typeof fetch = fetch,
): Promise<string | null> {
  try {
    const response = await fetchImpl('/api/organization', {
      method: 'PATCH',
      credentials: 'include',
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
      },
      body: JSON.stringify({ name }),
    })
    if (response.ok) {
      return null
    }
    const problem = (await response.json().catch(() => null)) as { title?: string } | null
    return problem?.title ?? 'Kurum adı kaydedilemedi.'
  } catch {
    return 'Kurum adı kaydedilemedi.'
  }
}
