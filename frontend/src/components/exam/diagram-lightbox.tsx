"use client";

import { useEffect, useState } from "react";
import { ArrowClockwise, MagnifyingGlassPlus, X } from "@phosphor-icons/react";
import { Button } from "@/components/ui/button";

interface DiagramLightboxProps {
  imageUrl: string | null;
  hasDiagram: boolean;
  diagramDescription: string | null;
}

function normalizeImageUrl(rawUrl: string | null): string | null {
  if (!rawUrl) return null;
  const trimmed = rawUrl.trim();
  if (!trimmed) return null;
  // Upgrade http:// Cloudinary URLs to https:// so HTTPS pages never block mixed content.
  if (trimmed.startsWith("http://res.cloudinary.com/")) {
    return `https://${trimmed.slice("http://".length)}`;
  }
  return trimmed;
}

export function DiagramLightbox({
  imageUrl,
  hasDiagram,
  diagramDescription,
}: DiagramLightboxProps) {
  const normalizedUrl = normalizeImageUrl(imageUrl);
  const [failed, setFailed] = useState(false);
  const [retrySeed, setRetrySeed] = useState(0);
  const [zoomOpen, setZoomOpen] = useState(false);

  useEffect(() => {
    setFailed(false);
    setRetrySeed(0);
    setZoomOpen(false);
  }, [normalizedUrl]);

  if (!normalizedUrl && !hasDiagram) {
    return null;
  }

  if (!normalizedUrl || failed) {
    return (
      <div className="drafting-grid space-y-2 rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-4">
        <p className="text-xs font-medium text-[var(--color-text-secondary)]">
          Diagram description
        </p>
        <p className="text-sm leading-relaxed text-[var(--color-text-primary)]">
          {diagramDescription ||
            "Diagram unavailable right now. Check your connection to reload."}
        </p>
        {normalizedUrl ? (
          <Button
            type="button"
            variant="secondary"
            size="sm"
            onClick={() => {
              setFailed(false);
              setRetrySeed((n) => n + 1);
            }}
          >
            <ArrowClockwise size={14} weight="regular" />
            Retry image
          </Button>
        ) : null}
      </div>
    );
  }

  const separator = normalizedUrl.includes("?") ? "&" : "?";
  const src =
    retrySeed > 0
      ? `${normalizedUrl}${separator}r=${retrySeed}`
      : normalizedUrl;

  return (
    <>
      <div className="overflow-hidden rounded-[var(--radius-control)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
        <button
          type="button"
          onClick={() => setZoomOpen(true)}
          aria-label="Zoom question diagram"
          className="group relative block w-full text-left"
        >
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img
            src={src}
            alt={diagramDescription || "Question diagram"}
            loading="eager"
            referrerPolicy="no-referrer"
            onError={() => setFailed(true)}
            className="mx-auto max-h-64 w-full bg-[var(--color-surface-elevated)] object-contain p-2"
          />
          <span className="absolute bottom-2 right-2 inline-flex items-center gap-1 rounded-[var(--radius-keycap)] border border-[var(--color-border-strong)] bg-[var(--color-surface-elevated)]/95 px-2 py-1 text-[11px] font-medium text-[var(--color-text-secondary)]">
            <MagnifyingGlassPlus size={14} weight="regular" />
            Tap to zoom
          </span>
        </button>
      </div>

      {zoomOpen ? (
        <div
          role="dialog"
          aria-modal="true"
          aria-label="Expanded question diagram"
          className="fixed inset-0 z-50 flex flex-col bg-[var(--color-text-primary)]/90 p-4"
        >
          <div className="flex justify-end pb-3">
            <button
              type="button"
              onClick={() => setZoomOpen(false)}
              aria-label="Close diagram"
              className="inline-flex h-11 w-11 items-center justify-center rounded-[var(--radius-control)] bg-[var(--color-surface-elevated)] text-[var(--color-text-primary)]"
            >
              <X size={20} weight="regular" />
            </button>
          </div>
          <div className="flex flex-1 items-center justify-center overflow-auto">
            {/* eslint-disable-next-line @next/next/no-img-element */}
            <img
              src={src}
              alt={diagramDescription || "Expanded question diagram"}
              referrerPolicy="no-referrer"
              className="max-h-full max-w-full rounded-[var(--radius-control)] bg-white object-contain p-2"
            />
          </div>
        </div>
      ) : null}
    </>
  );
}
