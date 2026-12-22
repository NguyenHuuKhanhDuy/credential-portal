export type FieldError = { field: string; errorMessageCode?: string | null; errorMessage?: string | null }

export class ApiError extends Error {
  readonly status: number
  readonly code: string
  readonly traceId?: string
  readonly errors: FieldError[]
  readonly data?: unknown

  constructor(init: {
    status: number
    code: string
    message: string
    traceId?: string
    errors?: FieldError[]
    data?: unknown
  }) {
    super(init.message)
    this.name = 'ApiError'
    this.status = init.status
    this.code = init.code
    this.traceId = init.traceId
    this.errors = init.errors ?? []
    this.data = init.data
  }
}

type Envelope = {
  success?: boolean
  errorMessage?: string | null
  errorMessageCode?: string | null
  errors?: FieldError[] | null
  traceId?: string | null
  data?: unknown
}

/** Turns a failed response into an ApiError, tolerating non-JSON bodies (proxy errors, HTML). */
export function parseEnvelope(
  status: number,
  text: string,
): { body: Envelope | null; error: ApiError | null } {
  let body: Envelope | null = null
  if (text) {
    try {
      body = JSON.parse(text) as Envelope
    } catch {
      body = null
    }
  }

  const failed = status >= 400 || body?.success === false
  if (!failed) {
    return { body, error: null }
  }

  const code =
    body?.errorMessageCode ?? (status === 503 ? 'MAINTENANCE' : status >= 500 ? 'EXH_ERR_001' : 'UNKNOWN')
  const error = new ApiError({
    status,
    code,
    message: body?.errorMessage ?? code,
    traceId: body?.traceId ?? undefined,
    errors: body?.errors ?? [],
    data: body?.data,
  })
  return { body, error }
}
