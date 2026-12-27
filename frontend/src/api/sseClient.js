import { API_BASE, ApiError, getAccessToken, refreshSession } from './apiClient';

// Reads Server-Sent Events from a fetch POST/PUT request and supports AbortController cancel.
export async function streamSseRequest(
  path,
  { method = 'POST', body, signal, onEvent },
  retryOn401 = true
) {
  const token = getAccessToken();
  const headers = {
    Accept: 'text/event-stream',
  };

  if (body !== undefined) {
    headers['Content-Type'] = 'application/json';
  }

  if (token) {
    headers.Authorization = `Bearer ${token}`;
  }

  let response;
  try {
    response = await fetch(`${API_BASE}${path}`, {
      method,
      headers,
      credentials: 'include',
      signal,
      body: body !== undefined ? JSON.stringify(body) : undefined,
    });
  } catch (err) {
    if (err?.name === 'AbortError') {
      throw err;
    }
    throw new ApiError(
      'Cannot reach the YuviAI backend API. Make sure the backend is running on http://localhost:5080.',
      0,
      'network_error'
    );
  }

  if (response.status === 401 && retryOn401) {
    const refreshed = await refreshSession();
    if (refreshed?.accessToken) {
      return streamSseRequest(path, { method, body, signal, onEvent }, false);
    }
  }

  if (!response.ok) {
    let rawText = '';
    let message = '';
    let errorCode = 'stream_failed';
    try {
      rawText = await response.text();
      if (rawText) {
        const problem = JSON.parse(rawText);
        message = problem.detail || problem.title || '';
        errorCode = problem.errorCode || errorCode;
      }
    } catch {
      // Keep fallback below
    }

    // Vite's dev proxy returns an empty 500 when the backend server is not running
    const backendDown = response.status >= 502 || (response.status === 500 && !rawText.trim());
    if (!message) {
      message = backendDown
        ? 'Cannot reach the YuviAI backend API. Start it with "dotnet run" inside backend/YuviAI.Api.'
        : response.statusText || 'Failed to stream response.';
    }
    throw new ApiError(message, response.status, errorCode);
  }

  const reader = response.body.getReader();
  const decoder = new TextDecoder('utf-8');
  let buffer = '';

  try {
    while (true) {
      const { value, done } = await reader.read();
      if (done) {
        break;
      }

      buffer += decoder.decode(value, { stream: true }).replace(/\r\n/g, '\n');

      let separatorIndex;
      while ((separatorIndex = buffer.indexOf('\n\n')) !== -1) {
        const rawBlock = buffer.slice(0, separatorIndex);
        buffer = buffer.slice(separatorIndex + 2);
        dispatchBlock(rawBlock, onEvent);
      }
    }

    if (buffer.trim()) {
      dispatchBlock(buffer, onEvent);
    }
  } finally {
    reader.releaseLock();
  }
}

function dispatchBlock(rawBlock, onEvent) {
  let eventName = 'message';
  const dataLines = [];

  for (const line of rawBlock.split('\n')) {
    if (line.startsWith('event:')) {
      eventName = line.slice(6).trim();
    } else if (line.startsWith('data:')) {
      dataLines.push(line.slice(5).trim());
    }
  }

  if (dataLines.length === 0) {
    return;
  }

  const rawData = dataLines.join('\n');
  let parsed = rawData;
  try {
    parsed = JSON.parse(rawData);
  } catch {
    // Pass raw string if non-JSON
  }

  onEvent(eventName, parsed);
}
