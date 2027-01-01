const BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '');

/** status 0 means that the backend could not be reached. */
export class ApiError extends Error {
  readonly status: number;

  constructor(status: number, message: string) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

async function readError(response: Response): Promise<ApiError> {
  // The Vite proxy answers 502/500 without JSON when the backend is down.
  const body: unknown = await response.json().catch(() => null);
  if (body && typeof body === 'object') {
    if ('error' in body && typeof body.error === 'string') return new ApiError(response.status, body.error);
    if ('title' in body && typeof body.title === 'string') return new ApiError(response.status, body.title);
  }
  return new ApiError(response.status >= 500 ? 0 : response.status, 'backend unavailable');
}

export async function request<T>(path: string, init?: { method: 'POST'; body?: unknown }): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${BASE_URL}/api${path}`, {
      method: init?.method ?? 'GET',
      headers: init?.body === undefined ? undefined : { 'Content-Type': 'application/json' },
      body: init?.body === undefined ? undefined : JSON.stringify(init.body),
    });
  } catch {
    throw new ApiError(0, 'backend unavailable');
  }
  if (!response.ok) throw await readError(response);
  return (await response.json()) as T;
}
