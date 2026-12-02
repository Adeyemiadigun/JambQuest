import Link from "next/link";
import { BrandLogo } from "@/components/shared/brand-logo";
import { KineticLabel } from "@/components/ui/button";

const PLATFORM_LINKS = [
  { href: "#diagnostics", label: "Topic diagnostics" },
  { href: "#mistake-bank", label: "Mistake bank" },
  { href: "#utme-mock", label: "UTME 180-Q Mock" },
  { href: "#faq", label: "Exam FAQ" },
] as const;

const STUDY_LINKS = [
  { href: "/register", label: "Create student account" },
  { href: "/login", label: "Sign in" },
  { href: "/syllabus", label: "Syllabus & notes" },
  { href: "/practice/new", label: "Timed practice" },
] as const;

const SUBJECT_LIST = [
  "Use of English",
  "Physics",
  "Chemistry",
  "Biology",
] as const;

export function LandingFooter() {
  return (
    <footer className="border-t border-[#0B5A54] bg-gradient-to-b from-[#0F766E] to-[#0B5A54] text-white">
      <div className="mx-auto max-w-[1280px] px-4 py-14 sm:px-6 md:py-20 lg:px-8">
        <div className="grid grid-cols-1 gap-10 md:grid-cols-12 md:gap-8">
          {/* Brand & UTME Thesis Column */}
          <div className="space-y-4 md:col-span-5">
            <BrandLogo href="/" size="md" inverted />
            <p className="max-w-[40ch] text-sm leading-relaxed text-white/80">
              Topic-tagged JAMB UTME CBT practice for Nigerian science students.
              Build 60% mastery across every syllabus topic and test your pace
              on full 180-question mocks.
            </p>
            <div className="flex flex-wrap gap-1.5 pt-1">
              {SUBJECT_LIST.map((subject) => (
                <span
                  key={subject}
                  className="rounded-[var(--radius-keycap)] border border-white/20 bg-white/10 px-2.5 py-1 text-xs text-white/90"
                >
                  {subject}
                </span>
              ))}
            </div>
            <div className="pt-2">
              <Link
                href="/register"
                className="group inline-flex min-h-[48px] w-full items-center justify-center rounded-[4px] border border-white bg-white px-6 text-sm font-medium text-[#0B5A54] transition-[background-color,color,transform] duration-200 hover:bg-transparent hover:text-white active:scale-[0.985] sm:w-auto"
              >
                <KineticLabel text="Start free practice" hoverText="Begin timed drill →" />
              </Link>
            </div>
          </div>

          {/* Link Columns */}
          <div className="grid grid-cols-2 gap-8 md:col-span-4">
            <div className="space-y-3">
              <h3 className="text-xs font-medium text-white">Platform</h3>
              <ul className="space-y-2.5 text-sm text-white/75">
                {PLATFORM_LINKS.map((link) => (
                  <li key={link.href}>
                    <a
                      href={link.href}
                      className="transition-colors duration-150 hover:text-white"
                    >
                      {link.label}
                    </a>
                  </li>
                ))}
              </ul>
            </div>

            <div className="space-y-3">
              <h3 className="text-xs font-medium text-white">
                Study workspace
              </h3>
              <ul className="space-y-2.5 text-sm text-white/75">
                {STUDY_LINKS.map((link) => (
                  <li key={link.href}>
                    <Link
                      href={link.href}
                      className="transition-colors duration-150 hover:text-white"
                    >
                      {link.label}
                    </Link>
                  </li>
                ))}
              </ul>
            </div>
          </div>

          {/* Utilitarian Exam Calibration Ledger */}
          <div className="md:col-span-3">
            <div className="rounded-[var(--radius-core)] border border-white/15 bg-white/[0.07] p-4">
              <h3 className="text-xs font-medium text-white">
                Exam calibration
              </h3>
              <dl className="mt-3 space-y-2.5 text-xs">
                <div className="flex items-center justify-between gap-2">
                  <dt className="text-white/70">Topic mastery line</dt>
                  <dd className="font-mono-tabular font-medium text-white">
                    60%
                  </dd>
                </div>
                <div className="flex items-center justify-between gap-2">
                  <dt className="text-white/70">Full UTME mock</dt>
                  <dd className="font-mono-tabular font-medium text-white">
                    180 Qs / 120m
                  </dd>
                </div>
                <div className="flex items-center justify-between gap-2">
                  <dt className="text-white/70">Mistake transfer</dt>
                  <dd className="font-mono-tabular font-medium text-white">
                    2 UTC days
                  </dd>
                </div>
                <div className="flex items-center justify-between gap-2">
                  <dt className="text-white/70">Speed benchmark</dt>
                  <dd className="font-mono-tabular font-medium text-white">
                    40s / Q
                  </dd>
                </div>
              </dl>
            </div>
          </div>
        </div>

        {/* Bottom Utility & Disclaimer Bar */}
        <div className="mt-12 flex flex-col gap-3 border-t border-white/15 pt-6 text-xs text-white/70 sm:flex-row sm:items-center sm:justify-between">
          <p className="font-mono-tabular">
            © {new Date().getFullYear()} JamQuest. Built for Nigerian UTME
            science candidates.
          </p>
          <p>
            Projected /400 scores are practice estimates, not official JAMB UTME
            results.
          </p>
        </div>
      </div>
    </footer>
  );
}
