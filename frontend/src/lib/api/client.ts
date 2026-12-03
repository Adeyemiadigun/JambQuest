import type { AuthResponse, ProblemDetails } from "@/types/api";
import { useAuthStore } from "@/stores/auth-store";

const DEFAULT_API_BASE_URL = "http://localhost:5173";

export function getApiBaseUrl(): string {
  return (
    process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ||
    DEFAULT_API_BASE_URL
  );
}

export class ApiError extends Error {
  readonly status: number;
  readonly title: string;
  readonly detail: string;
  readonly type?: string;
  readonly traceId?: string;
  readonly fieldErrors: Record<string, string[]>;
  readonly retryAfterSeconds?: number;

  constructor(options: {
    status: number;
    title: string;
    detail: string;
    type?: string;
    traceId?: string;
    fieldErrors?: Record<string, string[]>;
    retryAfterSeconds?: number;
  }) {
    super(options.detail || options.title);
    this.name = "ApiError";
    this.status = options.status;
    this.title = options.title;
    this.detail = options.detail;
    this.type = options.type;
    this.traceId = options.traceId;
    this.fieldErrors = options.fieldErrors ?? {};
    this.retryAfterSeconds = options.retryAfterSeconds;
  }
}

let refreshPromise: Promise<string | null> | null = null;

export function resetRefreshMutexForTests() {
  refreshPromise = null;
}

function generateCorrelationId(): string {
  if (typeof crypto !== "undefined" && typeof crypto.randomUUID === "function") {
    return crypto.randomUUID();
  }
  return `jq-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

async function parseApiError(response: Response): Promise<ApiError> {
  const retryHeader = response.headers.get("Retry-After");
  const retryAfterSeconds = retryHeader ? Number.parseInt(retryHeader, 10) : undefined;

  let problem: ProblemDetails | null = null;
  try {
    const text = await response.text();
    if (text) {
      problem = JSON.parse(text) as ProblemDetails;
    }
  } catch {
    problem = null;
  }

  return new ApiError({
    status: response.status,
    title: problem?.title || response.statusText || "Request failed",
    detail:
      problem?.detail ||
      problem?.title ||
      `Request failed with status ${response.status}.`,
    type: problem?.type,
    traceId: problem?.traceId,
    fieldErrors: problem?.errors ?? {},
    retryAfterSeconds: Number.isFinite(retryAfterSeconds)
      ? retryAfterSeconds
      : undefined,
  });
}

async function performSingleFlightRefresh(): Promise<string | null> {
  if (refreshPromise) {
    return refreshPromise;
  }

  const { refreshToken, setSession, clearSession } = useAuthStore.getState();
  if (!refreshToken) {
    clearSession();
    return null;
  }

  refreshPromise = (async () => {
    try {
      const refreshHeaders = new Headers({
        "Content-Type": "application/json",
        Accept: "application/json",
        "X-Correlation-ID": generateCorrelationId(),
      });
      const response = await fetch(`${getApiBaseUrl()}/api/v1/auth/refresh`, {
        method: "POST",
        headers: refreshHeaders,
        body: JSON.stringify({ refreshToken }),
      });

      if (!response.ok) {
        clearSession();
        return null;
      }

      const auth = (await response.json()) as AuthResponse;
      setSession(auth);
      return auth.token;
    } catch {
      clearSession();
      return null;
    } finally {
      refreshPromise = null;
    }
  })();

  return refreshPromise;
}

export interface ApiRequestOptions extends Omit<RequestInit, "body"> {
  body?: unknown;
  skipAuth?: boolean;
  query?: Record<string, string | number | boolean | null | undefined>;
}

function buildUrl(
  path: string,
  query?: Record<string, string | number | boolean | null | undefined>
): string {
  const normalizedPath = path.startsWith("/") ? path : `/${path}`;
  const url = new URL(`${getApiBaseUrl()}/api/v1${normalizedPath}`);

  if (query) {
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined && value !== null && value !== "") {
        url.searchParams.set(key, String(value));
      }
    }
  }

  return url.toString();
}

const NO_REFRESH_PATHS = new Set([
  "/auth/login",
  "/auth/register",
  "/auth/refresh",
]);

export async function apiRequest<T>(
  path: string,
  options: ApiRequestOptions = {}
): Promise<T> {
  const { body, skipAuth = false, query, headers: customHeaders, ...rest } = options;
  const url = buildUrl(path, query);

  const execute = async (tokenOverride?: string | null): Promise<Response> => {
    const token =
      tokenOverride !== undefined
        ? tokenOverride
        : skipAuth
          ? null
          : useAuthStore.getState().accessToken;

    const headers = new Headers(customHeaders);
    headers.set("Accept", "application/json");
    headers.set("X-Correlation-ID", generateCorrelationId());

    const isFormData =
      typeof FormData !== "undefined" && body instanceof FormData;

    if (body !== undefined && !isFormData && !headers.has("Content-Type")) {
      headers.set("Content-Type", "application/json");
    }
    if (token) {
      headers.set("Authorization", `Bearer ${token}`);
    }

    return fetch(url, {
      ...rest,
      headers,
      body:
        body === undefined
          ? undefined
          : isFormData
            ? (body as FormData)
            : JSON.stringify(body),
    });
  };

  let response = await execute();

  if (
    response.status === 401 &&
    !skipAuth &&
    !NO_REFRESH_PATHS.has(path)
  ) {
    const nextToken = await performSingleFlightRefresh();
    if (nextToken) {
      response = await execute(nextToken);
    }
  }

  if (!response.ok) {
    throw await parseApiError(response);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  const text = await response.text();
  if (!text) {
    return undefined as T;
  }

  return JSON.parse(text) as T;
}
