/**
 * Thin fetch wrapper. Its one job is turning every failure — HTTP, network, or
 * validation — into an {@link ApiError} the UI can render.
 */

/**
 * Empty by default: the dev server proxies API routes to the backend, so requests
 * are same-origin. Set VITE_API_BASE_URL when the app is served separately.
 */
const BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/+$/, '');

/** Field name to message, exactly as the API's validation envelope reports it. */
export type FieldErrors = Record<string, string>;

export class ApiError extends Error {
  /** 0 when the request never reached the server. */
  readonly status: number;

  readonly fieldErrors: FieldErrors;

  constructor(message: string, status: number, fieldErrors: FieldErrors = {}) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.fieldErrors = fieldErrors;
  }

  get hasFieldErrors(): boolean {
    return Object.keys(this.fieldErrors).length > 0;
  }
}

interface ErrorBody {
  message?: unknown;
  errors?: unknown;
}

/** Reads `{ message, errors }` defensively — an error path must not throw. */
function toApiError(status: number, body: unknown): ApiError {
  const { message, errors } = (body ?? {}) as ErrorBody;

  const fieldErrors: FieldErrors = {};
  if (errors && typeof errors === 'object') {
    for (const [field, text] of Object.entries(errors as Record<string, unknown>)) {
      if (typeof text === 'string') {
        fieldErrors[field] = text;
      }
    }
  }

  const text = typeof message === 'string' && message.length > 0 ? message : `Request failed (${status}).`;

  return new ApiError(text, status, fieldErrors);
}

export async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response;

  try {
    response = await fetch(`${BASE_URL}${path}`, {
      ...init,
      headers: {
        Accept: 'application/json',
        ...(init?.body ? { 'Content-Type': 'application/json' } : {}),
        ...init?.headers,
      },
    });
  } catch {
    throw new ApiError('Could not reach the server. Is the API running?', 0);
  }

  if (!response.ok) {
    throw toApiError(response.status, await readJson(response));
  }

  // 204 No Content, as returned by DELETE.
  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

async function readJson(response: Response): Promise<unknown> {
  try {
    return await response.json();
  } catch {
    return null;
  }
}
