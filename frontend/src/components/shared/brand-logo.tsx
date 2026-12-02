import Link from "next/link";
import { cn } from "@/lib/utils";

interface BrandMarkSvgProps {
  className?: string;
  size?: number;
  inverted?: boolean;
}

export function BrandMarkSvg({
  className,
  size = 28,
  inverted = false,
}: BrandMarkSvgProps) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 32 32"
      fill="none"
      xmlns="http://www.w3.org/2000/svg"
      aria-hidden="true"
      className={cn("shrink-0", className)}
    >
      <rect
        x="2"
        y="2"
        width="28"
        height="28"
        rx="7.5"
        fill={inverted ? "#FFFFFF" : "var(--color-surface-elevated, #FFFFFF)"}
        stroke={inverted ? "rgba(255,255,255,0.9)" : "var(--color-text-primary, #0D1117)"}
        strokeOpacity={inverted ? "1" : "0.16"}
        strokeWidth="1.25"
      />
      <path
        d="M6.5 9V6.5H9M23 6.5H25.5V9M25.5 23V25.5H23M9 25.5H6.5V23"
        stroke="#0D1117"
        strokeOpacity="0.22"
        strokeWidth="1.1"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
      <circle
        cx="15.5"
        cy="15.5"
        r="7.25"
        stroke="#0D1117"
        strokeOpacity="0.14"
        strokeWidth="1.75"
      />
      <path
        d="M15.5 8.25 A 7.25 7.25 0 1 1 9.63 19.76"
        stroke="#0F766E"
        strokeWidth="2.2"
        strokeLinecap="round"
      />
      <path
        d="M18.2 18.2L23.5 23.5"
        stroke="#0D1117"
        strokeWidth="2.2"
        strokeLinecap="round"
      />
      <circle cx="15.5" cy="15.5" r="2.1" fill="#0F766E" />
    </svg>
  );
}

interface BrandLogoProps {
  href?: string;
  size?: "sm" | "md" | "lg";
  inverted?: boolean;
  className?: string;
}

export function BrandLogo({
  href = "/",
  size = "md",
  inverted = false,
  className,
}: BrandLogoProps) {
  const iconSize = size === "sm" ? 24 : size === "lg" ? 34 : 28;
  const textClass =
    size === "sm" ? "text-lg" : size === "lg" ? "text-2xl" : "text-xl";

  return (
    <Link
      href={href}
      className={cn(
        "group inline-flex items-center gap-2.5 transition-opacity duration-150 hover:opacity-90",
        inverted ? "text-white" : "text-[var(--color-text-primary)]",
        className
      )}
    >
      <BrandMarkSvg
        size={iconSize}
        inverted={inverted}
        className="transition-transform duration-200 ease-[var(--ease-atelier)] group-hover:scale-[1.03]"
      />
      <span
        className={cn(
          "font-display font-medium tracking-[-0.015em]",
          inverted ? "text-white" : "text-[var(--color-text-primary)]",
          textClass
        )}
      >
        JamQuest
      </span>
    </Link>
  );
}
