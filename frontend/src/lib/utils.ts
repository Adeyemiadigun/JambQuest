import { clsx, type ClassValue } from "clsx";
import { twMerge } from "tailwind-merge";

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

export function formatDurationSeconds(totalSeconds: number): string {
  const safe = Math.max(0, Math.floor(totalSeconds));
  const hours = Math.floor(safe / 3600);
  const minutes = Math.floor((safe % 3600) / 60);
  const seconds = safe % 60;

  if (hours > 0) {
    return [hours, minutes, seconds]
      .map((part) => String(part).padStart(2, "0"))
      .join(":");
  }

  return `${String(minutes).padStart(2, "0")}:${String(seconds).padStart(2, "0")}`;
}

export function formatUtcDate(isoString: string | null | undefined): string {
  if (!isoString) return "—";
  const date = new Date(isoString);
  if (Number.isNaN(date.getTime())) return "—";

  return new Intl.DateTimeFormat("en-NG", {
    day: "numeric",
    month: "short",
    year: "numeric",
  }).format(date);
}

export function formatPercent(value: number): string {
  return `${Math.round(value)}%`;
}

const MINOR_WORDS = new Set([
  "a",
  "an",
  "and",
  "as",
  "at",
  "by",
  "for",
  "from",
  "in",
  "into",
  "of",
  "on",
  "or",
  "the",
  "to",
  "with",
]);

const ACRONYMS = new Set([
  "AC",
  "ATP",
  "DC",
  "DNA",
  "EM",
  "EMF",
  "HIV",
  "AIDS",
  "II",
  "III",
  "IV",
  "IUPAC",
  "JAMB",
  "PH",
  "RNA",
  "SHM",
  "SI",
  "STP",
  "UTME",
]);

/**
 * Formats ALL-CAPS database topic titles (e.g. "NEWTON'S LAWS OF MOTION. LAW OF CONSERVATION")
 * into crisp editorial Title Case while preserving scientific acronyms.
 */
export function formatTopicName(raw: string | null | undefined): string {
  if (!raw) return "";
  const trimmed = raw.trim();
  if (!trimmed) return "";

  // Only normalize if the string is predominantly uppercase.
  const letters = trimmed.replace(/[^A-Za-z]/g, "");
  const upperCount = (trimmed.match(/[A-Z]/g) ?? []).length;
  const isAllCaps = letters.length > 3 && upperCount / letters.length > 0.78;
  if (!isAllCaps) return trimmed;

  return trimmed
    .replace(/\s*\.\s+/g, " · ")
    .split(/\s+/)
    .map((word, index) => {
      if (word === "·" || word === "&" || word === "-") return word;
      const cleanUpper = word.replace(/[^A-Za-z]/g, "").toUpperCase();
      if (cleanUpper === "PH") return word.replace(/ph/i, "pH");
      if (ACRONYMS.has(cleanUpper)) return word.toUpperCase();

      const lower = word.toLowerCase();
      if (index > 0 && MINOR_WORDS.has(lower)) {
        return lower;
      }
      // Capitalize first alphabetic char (handles leading parens or quotes)
      return lower.replace(/[a-z]/, (c) => c.toUpperCase());
    })
    .join(" ");
}
