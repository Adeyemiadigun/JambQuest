import * as React from "react";
import { Slot } from "@radix-ui/react-slot";
import { cva, type VariantProps } from "class-variance-authority";
import { cn } from "@/lib/utils";

const buttonVariants = cva(
  "group relative inline-flex items-center justify-center gap-2 overflow-hidden whitespace-nowrap rounded-[4px] font-medium tracking-[-0.01em] transition-[background-color,border-color,color,transform] duration-200 ease-[cubic-bezier(0.22,1,0.36,1)] active:scale-[0.985] disabled:pointer-events-none disabled:opacity-50",
  {
    variants: {
      variant: {
        primary:
          "border border-[#0F766E] bg-[#0F766E] text-white hover:border-[#0D1117] hover:bg-[#0D1117]",
        ink:
          "border border-[#0D1117] bg-[#0D1117] text-white hover:border-[#0F766E] hover:bg-[#0F766E]",
        secondary:
          "border border-[rgba(13,17,23,0.22)] bg-transparent text-[var(--color-text-primary)] hover:border-[var(--color-text-primary)] hover:bg-[var(--color-text-primary)] hover:text-white",
        ghost:
          "text-[var(--color-text-secondary)] hover:bg-[var(--color-surface-subtle)] hover:text-[var(--color-text-primary)]",
        danger:
          "border border-[var(--color-status-fail)]/35 bg-transparent text-[var(--color-status-fail)] hover:bg-[var(--color-status-fail)] hover:text-white",
      },
      size: {
        sm: "min-h-[38px] px-3.5 text-xs",
        md: "min-h-[44px] px-5 text-sm",
        lg: "min-h-[50px] px-6 text-sm",
        icon: "h-11 w-11",
      },
    },
    defaultVariants: {
      variant: "primary",
      size: "md",
    },
  }
);

export interface ButtonProps
  extends React.ButtonHTMLAttributes<HTMLButtonElement>,
    VariantProps<typeof buttonVariants> {
  asChild?: boolean;
}

export const Button = React.forwardRef<HTMLButtonElement, ButtonProps>(
  ({ className, variant, size, asChild = false, ...props }, ref) => {
    const Comp = asChild ? Slot : "button";
    return (
      <Comp
        ref={ref}
        className={cn(buttonVariants({ variant, size }), className)}
        {...props}
      />
    );
  }
);
Button.displayName = "Button";

/**
 * Kinetic vertical text-roll label inspired by Kokonut UI SlideTextButton.
 * Both labels share one CSS grid cell so width never shifts on hover.
 */
export function KineticLabel({
  text,
  hoverText,
  className,
}: {
  text: string;
  hoverText?: string;
  className?: string;
}) {
  const nextText = hoverText ?? text;
  return (
    <span className={cn("relative inline-block overflow-hidden leading-tight", className)}>
      <span className="grid justify-items-center transition-transform duration-200 ease-[cubic-bezier(0.77,0,0.175,1)] group-hover:-translate-y-full group-focus-visible:-translate-y-full motion-reduce:transition-none">
        <span className="col-start-1 row-start-1 block opacity-100 transition-opacity duration-200 group-hover:opacity-0 group-focus-visible:opacity-0">
          {text}
        </span>
        <span
          aria-hidden="true"
          className="col-start-1 row-start-1 block translate-y-full opacity-0 transition-opacity duration-200 group-hover:opacity-100 group-focus-visible:opacity-100"
        >
          {nextText}
        </span>
      </span>
    </span>
  );
}

/**
 * Kept as a clean inline icon wrapper (zero translucent AI box) for backwards compatibility.
 */
export function ButtonIconWell({
  children,
  className,
}: {
  children: React.ReactNode;
  className?: string;
}) {
  return (
    <span
      aria-hidden="true"
      className={cn(
        "inline-flex items-center transition-transform duration-200 ease-[cubic-bezier(0.22,1,0.36,1)] group-hover:translate-x-1",
        className
      )}
    >
      {children}
    </span>
  );
}
