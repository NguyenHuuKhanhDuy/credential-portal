import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError, parseEnvelope } from './errors'
import { customFetch, refreshOnce } from './http'
import { getAccessToken, onSessionEvent, setAccessToken } from './session'

function json(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
}

describe('parseEnvelope', () => {
  it('returns no error for a successful envelope', () => {
    const { error, body } = parseEnvelope(200, JSON.stringify({ success: true, data: { id: 1 } }))
    expect(error).toBeNull()
    expect(body?.data).toEqual({ id: 1 })
  })

  it('maps a failed envelope to ApiError with code, traceId and field errors', () => {
    const { error } = parseEnvelope(
      400,
      JSON.stringify({
        success: false,
        errorMessage: 'Invalid',
        errorMessageCode: 'VALIDATION_FAILED',
        traceId: 'T1',
        errors: [{ field: 'email', errorMessageCode: 'FIELD_EMAIL_INVALID' }],
      }),
    )
    expect(error).toBeInstanceOf(ApiError)
    expect(error?.code).toBe('VALIDATION_FAILED')
    expect(error?.traceId).toBe('T1')
    expect(error?.errors[0]?.field).toBe('email')
  })

  it('tolerates non-JSON bodies from a proxy', () => {
    expect(parseEnvelope(502, '<html>bad gateway</html>').error?.code).toBe('EXH_ERR_001')
    expect(parseEnvelope(503, '').error?.code).toBe('MAINTENANCE')
  })
})

describe('http client', () => {
  beforeEach(() => {
    setAccessToken('old')
  })
  afterEach(() => {
    vi.restoreAllMocks()
    setAccessToken(null)
  })

  it('sends only one refresh for five concurrent 401 responses', async () => {
    let refreshCalls = 0
    vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
      const url = String(input)
      if (url === '/auth/refresh') {
        refreshCalls += 1
        await new Promise((resolve) => setTimeout(resolve, 20))
        return json(200, { success: true, data: { accessToken: 'new' } })
      }
      const auth = new Headers(init?.headers).get('Authorization')
      return auth === 'Bearer new'
        ? json(200, { success: true, data: { ok: true } })
        : json(401, { success: false, errorMessageCode: 'UNAUTHORIZED' })
    })

    const results = await Promise.all(
      Array.from({ length: 5 }, () => customFetch<{ status: number }>('/api/users')),
    )

    expect(refreshCalls).toBe(1)
    expect(results.every((r) => r.status === 200)).toBe(true)
    expect(getAccessToken()).toBe('new')
  })

  it('emits session-expired and throws when refresh fails', async () => {
    vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) =>
      String(input) === '/auth/refresh'
        ? json(401, { success: false, errorMessageCode: 'AUTH_REFRESH_INVALID' })
        : json(401, { success: false }),
    )
    const expired = vi.fn()
    const off = onSessionEvent('session-expired', expired)

    await expect(customFetch('/api/users')).rejects.toMatchObject({ code: 'AUTH_REFRESH_INVALID' })

    expect(expired).toHaveBeenCalledTimes(1)
    expect(getAccessToken()).toBeNull()
    off()
  })

  it('does not announce an expired session for a request made without a session', async () => {
    setAccessToken(null)
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      json(401, { success: false, errorMessageCode: 'AUTH_REFRESH_INVALID' }),
    )
    const expired = vi.fn()
    const off = onSessionEvent('session-expired', expired)

    await expect(customFetch('/api/users')).rejects.toMatchObject({ status: 401 })

    expect(expired).not.toHaveBeenCalled()
    off()
  })

  it('does not try to refresh when the login endpoint itself returns 401', async () => {
    const spy = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValue(json(401, { success: false, errorMessageCode: 'AUTH_INVALID_CREDENTIALS' }))
    await expect(customFetch('/auth/login', { method: 'POST', body: '{}' })).rejects.toMatchObject({
      code: 'AUTH_INVALID_CREDENTIALS',
    })
    expect(spy).toHaveBeenCalledTimes(1)
  })

  it('lets a later refresh start after the first finished', async () => {
    const spy = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValue(json(200, { success: true, data: { accessToken: 't' } }))
    await refreshOnce()
    await refreshOnce()
    expect(spy).toHaveBeenCalledTimes(2)
  })
})
