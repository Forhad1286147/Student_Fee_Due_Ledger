import type { ApiErrorPayload } from './types';

const DEFAULT_BASE_URL = 'http://localhost:8080';

export function getApiBaseUrl(): string {
  const raw = import.meta.env.VITE_API_BASE_URL;
  const base = typeof raw === 'string' && raw.trim().length > 0 ? raw.trim() : DEFAULT_BASE_URL;
  return base.replace(/\/+$/, '');
}

export class ApiError extends Error {
  readonly status: number;
  readonly code: string;
  readonly fieldErrors?: Record<string, string[]>;
  readonly isNetworkError: boolean;

  constructor(
    message: string,
    status: number,
    code: string,
    fieldErrors?: Record<string, string[]>,
    isNetworkError = false,
  ) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.fieldErrors = fieldErrors;
    this.isNetworkError = isNetworkError;
  }
}

export interface RequestOptions extends Omit<RequestInit, 'body'> {
  body?: unknown;
  idempotencyKey?: string;
}

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const baseUrl = getApiBaseUrl();
  const url = `${baseUrl}${path.startsWith('/') ? path : `/${path}`}`;

  const headers = new Headers(options.headers);
  if (options.body !== undefined && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  if (options.idempotencyKey) {
    headers.set('Idempotency-Key', options.idempotencyKey);
  }

  let response: Response;
  try {
    response = await fetch(url, {
      ...options,
      headers,
      body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
    });
  } catch {
    throw new ApiError(
      `Cannot connect to the backend server (${baseUrl}). Please verify the server is running and try again.`,
      0,
      'NETWORK_ERROR',
      undefined,
      true,
    );
  }

  const rawText = await response.text();
  let parsed: ApiErrorPayload | T | null = null;
  if (rawText) {
    try {
      parsed = JSON.parse(rawText) as ApiErrorPayload | T;
    } catch {
      parsed = null;
    }
  }

  if (!response.ok) {
    const errPayload = (parsed && typeof parsed === 'object' ? parsed : {}) as ApiErrorPayload;
    const message =
      errPayload.message ||
      (response.status === 404
        ? 'The requested record was not found.'
        : `Request failed with status ${response.status}.`);

    throw new ApiError(
      message,
      errPayload.status ?? response.status,
      errPayload.code ?? `HTTP_${response.status}`,
      errPayload.errors,
      false,
    );
  }

  return parsed as T;
}

export function extractErrorMessages(error: unknown): {
  title: string;
  details: string[];
  isNetworkError: boolean;
} {
  if (error instanceof ApiError) {
    const details: string[] = [];
    if (error.fieldErrors) {
      for (const messages of Object.values(error.fieldErrors)) {
        for (const msg of messages) {
          if (msg && !details.includes(msg)) {
            details.push(msg);
          }
        }
      }
    }
    return {
      title: error.message,
      details,
      isNetworkError: error.isNetworkError,
    };
  }

  if (error instanceof Error) {
    return { title: error.message, details: [], isNetworkError: false };
  }

  return {
    title: 'An unexpected error occurred. Please try again.',
    details: [],
    isNetworkError: false,
  };
}
