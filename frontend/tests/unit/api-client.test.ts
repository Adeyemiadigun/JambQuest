import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  ApiError,
  apiRequest,
  resetRefreshMutexForTests,
} from "@/lib/api/client";
import { studyNotesApi } from "@/lib/api/learning";
import { useAuthStore } from "@/stores/auth-store";

describe("apiRequest HTTP client", () => {
  const fetchMock = vi.fn<typeof fetch>();

  beforeEach(() => {
    vi.stubGlobal("fetch", fetchMock);
    resetRefreshMutexForTests();
    useAuthStore.getState().clearSession();
    fetchMock.mockReset();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("attaches Bearer token and X-Correlation-ID header", async () => {
    useAuthStore.getState().setSession({
      token: "access-1",
      refreshToken: "refresh-1",
      email: "student@jamquest.ng",
      userId: 7,
      expiresAt: "2026-12-02T20:00:00Z",
    });

    fetchMock.mockResolvedValueOnce(
      new Response(JSON.stringify({ ok: true }), {
        status: 200,
        headers: { "Content-Type": "application/json" },
      })
    );

    const data = await apiRequest<{ ok: boolean }>("/syllabus");
    expect(data.ok).toBe(true);

    const [, init] = fetchMock.mock.calls[0]!;
    const headers = init?.headers as Headers;
    expect(headers.get("Authorization")).toBe("Bearer access-1");
    expect(headers.get("X-Correlation-ID")).toBeTruthy();
  });

  it("uses a single-flight mutex when concurrent requests hit 401", async () => {
    useAuthStore.getState().setSession({
      token: "expired-token",
      refreshToken: "refresh-old",
      email: "student@jamquest.ng",
      userId: 7,
      expiresAt: "2026-12-02T17:00:00Z",
    });

    let refreshCalls = 0;

    fetchMock.mockImplementation(async (input, init) => {
      const url = String(input);
      const headers = new Headers(init?.headers);
      const authHeader = headers.get("Authorization");

      if (url.endsWith("/api/v1/auth/refresh")) {
        refreshCalls += 1;
        await new Promise((resolve) => setTimeout(resolve, 15));
        return new Response(
          JSON.stringify({
            token: "fresh-token",
            refreshToken: "refresh-rotated",
            email: "student@jamquest.ng",
            userId: 7,
            expiresAt: "2026-12-02T20:00:00Z",
          }),
          { status: 200, headers: { "Content-Type": "application/json" } }
        );
      }

      if (authHeader === "Bearer expired-token") {
        return new Response(
          JSON.stringify({ title: "Unauthorized", status: 401 }),
          { status: 401, headers: { "Content-Type": "application/problem+json" } }
        );
      }

      return new Response(JSON.stringify({ path: url }), {
        status: 200,
        headers: { "Content-Type": "application/json" },
      });
    });

    const results = await Promise.all([
      apiRequest<{ path: string }>("/syllabus"),
      apiRequest<{ path: string }>("/mistakes/count"),
      apiRequest<{ path: string }>("/attempts/dashboard"),
    ]);

    expect(refreshCalls).toBe(1);
    expect(results).toHaveLength(3);
    expect(useAuthStore.getState().accessToken).toBe("fresh-token");
    expect(useAuthStore.getState().refreshToken).toBe("refresh-rotated");
  });

  it("parses RFC 7807 ProblemDetails field errors and 429 Retry-After", async () => {
    fetchMock.mockResolvedValueOnce(
      new Response(
        JSON.stringify({
          type: "https://jamquest.app/problems/validation-error",
          title: "One or more validation errors occurred.",
          status: 400,
          traceId: "trace-abc",
          errors: {
            email: ["Email already registered"],
          },
        }),
        { status: 400, headers: { "Content-Type": "application/problem+json" } }
      )
    );

    await expect(
      apiRequest("/auth/register", {
        method: "POST",
        body: { email: "dup@jamquest.ng", password: "password123" },
        skipAuth: true,
      })
    ).rejects.toMatchObject({
      status: 400,
      traceId: "trace-abc",
      fieldErrors: { email: ["Email already registered"] },
    });

    fetchMock.mockResolvedValueOnce(
      new Response(
        JSON.stringify({
          title: "Too many requests",
          detail: "Rate limit exceeded.",
          status: 429,
        }),
        {
          status: 429,
          headers: {
            "Content-Type": "application/problem+json",
            "Retry-After": "45",
          },
        }
      )
    );

    try {
      await apiRequest("/auth/login", {
        method: "POST",
        body: { email: "a@b.com", password: "password123" },
        skipAuth: true,
      });
      expect.unreachable("Expected ApiError");
    } catch (error) {
      expect(error).toBeInstanceOf(ApiError);
      expect((error as ApiError).status).toBe(429);
      expect((error as ApiError).retryAfterSeconds).toBe(45);
    }
  });
});

describe("studyNotesApi.requestPersonal focus body", () => {
  const fetchMock = vi.fn<typeof fetch>();

  beforeEach(() => {
    vi.stubGlobal("fetch", fetchMock);
    resetRefreshMutexForTests();
    useAuthStore.getState().clearSession();
    fetchMock.mockReset();
    // Fresh Response per call: a consumed body cannot be read twice.
    fetchMock.mockImplementation(async () =>
      new Response(JSON.stringify({ id: 5, status: "processing" }), {
        status: 202,
        headers: { "Content-Type": "application/json" },
      })
    );
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("posts the trimmed focusText when a focus is supplied", async () => {
    await studyNotesApi.requestPersonal(21, "  vernier calliper readings  ");

    const [url, init] = fetchMock.mock.calls[0]!;
    expect(String(url)).toContain("/study-notes/topic/21/request-personal");
    expect(init?.method).toBe("POST");
    expect(init?.body).toBe(JSON.stringify({ focusText: "vernier calliper readings" }));
  });

  it("posts no body when the focus is omitted or blank", async () => {
    await studyNotesApi.requestPersonal(21);
    await studyNotesApi.requestPersonal(21, "   ");

    expect(fetchMock.mock.calls[0]?.[1]?.body).toBeUndefined();
    expect(fetchMock.mock.calls[1]?.[1]?.body).toBeUndefined();
  });
});
