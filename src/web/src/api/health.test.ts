import { describe, expect, it } from 'vitest'
import { fetchHealth } from './health'

const failureMessage = 'Sağlık kontrolü başarısız. API’ye ulaşılamıyor.'

describe('fetchHealth', () => {
  it('returns ok when /health responds 200', async () => {
    const fakeFetch = (async () => new Response(null, { status: 200 })) as typeof fetch

    await expect(fetchHealth(fakeFetch)).resolves.toEqual({ ok: true })
  })

  it('returns failure message when /health responds 503', async () => {
    const fakeFetch = (async () => new Response(null, { status: 503 })) as typeof fetch

    await expect(fetchHealth(fakeFetch)).resolves.toEqual({ ok: false, message: failureMessage })
  })

  it('returns failure message when the request throws', async () => {
    const fakeFetch = (async () => {
      throw new TypeError('network down')
    }) as typeof fetch

    await expect(fetchHealth(fakeFetch)).resolves.toEqual({ ok: false, message: failureMessage })
  })

  it('calls the /health path', async () => {
    let calledUrl = ''
    const fakeFetch = (async (input: RequestInfo | URL) => {
      calledUrl = String(input)
      return new Response(null, { status: 200 })
    }) as typeof fetch

    await fetchHealth(fakeFetch)

    expect(calledUrl).toBe('/health')
  })
})
