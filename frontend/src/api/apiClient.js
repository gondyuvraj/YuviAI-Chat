const API_BASE = import.meta.env.VITE_API_BASE_URL || '/api/v1';

// Access token lives ONLY in JavaScript memory (never localStorage/sessionStorage)
let accessToken = null;
let refreshPromise = null;
let onAuthLostCallback = null;

export function setAccessToken(token) {
  accessToken = token || null;
}

export function getAccessToken() {
  return accessToken;
}

export function setOnAuthLost(cb) {
  onAuthLostCallback = cb;
}

export function getCsrfCookie() {
  const match = document.cookie
    .split('; ')
    .find((row) => row.startsWith('yuviai_csrf='));
  return match ? decodeURIComponent(match.split('=').slice(1).join('=')) : '';
}

export class ApiError extends Error {
  constructor(message, status, errorCode = 'request_failed', errors = null) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.errorCode = errorCode;
    this.errors = errors;
  }
}

async function parseErrorResponse(response) {
  let rawText = '';
  try {
    rawText = await response.text();
    const contentType = response.headers.get('content-type') || '';
    if (contentType.includes('json') && rawText) {
      const problem = JSON.parse(rawText);
      const firstValidationError = problem.errors
        ? Object.values(problem.errors).flat()[0]
        : null;
      return new ApiError(
        firstValidationError || problem.detail || problem.title || 'Request failed.',
        response.status,
        problem.errorCode || 'request_failed',
        problem.errors || null
      );
    }
  } catch {
    // Fallback below
  }

  // Vite's dev proxy returns an empty 500 when the backend server is not running
  const backendDown = response.status >= 502 || (response.status === 500 && !rawText.trim());
  return new ApiError(
    backendDown
      ? 'Cannot reach the YuviAI backend API. Start it with "dotnet run" inside backend/YuviAI.Api.'
      : response.statusText || 'Something went wrong. Please try again.',
    response.status
  );
}

export async function refreshSession() {
  if (refreshPromise) {
    return refreshPromise;
  }

  refreshPromise = (async () => {
    const csrfToken = getCsrfCookie();
    if (!csrfToken) {
      setAccessToken(null);
      return null;
    }

    const res = await fetch(`${API_BASE}/auth/refresh`, {
      method: 'POST',
      credentials: 'include',
      headers: {
        'X-CSRF-Token': csrfToken,
      },
    });

    if (!res.ok) {
      setAccessToken(null);
      return null;
    }

    const data = await res.json();
    setAccessToken(data.accessToken);
    return data;
  })()
    .catch(() => {
      setAccessToken(null);
      return null;
    })
    .finally(() => {
      refreshPromise = null;
    });

  return refreshPromise;
}

export async function apiFetch(path, options = {}, retryOn401 = true) {
  const { body, headers = {}, includeCsrf = false, ...rest } = options;

  const finalHeaders = {
    ...headers,
  };

  if (body !== undefined && !(body instanceof FormData)) {
    finalHeaders['Content-Type'] = 'application/json';
  }

  if (accessToken) {
    finalHeaders.Authorization = `Bearer ${accessToken}`;
  }

  if (includeCsrf) {
    const csrf = getCsrfCookie();
    if (csrf) {
      finalHeaders['X-CSRF-Token'] = csrf;
    }
  }

  let response;
  try {
    response = await fetch(`${API_BASE}${path}`, {
      ...rest,
      headers: finalHeaders,
      credentials: 'include',
      body: body === undefined || body instanceof FormData ? body : JSON.stringify(body),
    });
  } catch {
    throw new ApiError(
      'Cannot connect to the YuviAI backend API. Start the backend server with "dotnet run" and try again.',
      0,
      'network_error'
    );
  }

  if (response.status === 401 && retryOn401 && !path.startsWith('/auth/')) {
    const refreshed = await refreshSession();
    if (refreshed?.accessToken) {
      return apiFetch(path, options, false);
    }

    if (onAuthLostCallback) {
      onAuthLostCallback();
    }
  }

  if (!response.ok) {
    throw await parseErrorResponse(response);
  }

  if (response.status === 204) {
    return null;
  }

  const contentType = response.headers.get('content-type') || '';
  if (contentType.includes('json')) {
    return response.json();
  }

  return response.text();
}

export { API_BASE };
