const API_BASE_URL = 'http://localhost:5094/api';

let authToken = localStorage.getItem('schedlex_token') ?? '';

export function setAuthToken(token: string) {
  authToken = token;
  if (token) {
    localStorage.setItem('schedlex_token', token);
  } else {
    localStorage.removeItem('schedlex_token');
  }
}

async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    headers: {
      'Content-Type': 'application/json',
      ...(authToken ? { Authorization: `Bearer ${authToken}` } : {}),
      ...(options?.headers ?? {})
    },
    ...options
  });

  if (!response.ok) {
    const errorText = await response.text();
    let errorMessage = errorText;

    try {
      const errorJson = JSON.parse(errorText) as { message?: string; title?: string };
      errorMessage = errorJson.message || errorJson.title || errorText;
    } catch {
      errorMessage = errorText;
    }

    throw new Error(errorMessage || 'Request failed.');
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}

export const api = {
  get: <T>(path: string) => request<T>(path),
  post: <T>(path: string, body: unknown) =>
    request<T>(path, { method: 'POST', body: JSON.stringify(body) }),
  put: <T>(path: string, body: unknown) =>
    request<T>(path, { method: 'PUT', body: JSON.stringify(body) }),
  delete: (path: string) => request<void>(path, { method: 'DELETE' })
};
