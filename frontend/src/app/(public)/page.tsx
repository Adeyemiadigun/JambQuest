import Link from "next/link";
import { Button, KineticLabel } from "@/components/ui/button";
import { BrandLogo } from "@/components/shared/brand-logo";
import { PageReveal, SectionReveal } from "@/components/shared/motion";
import { SketchUnderline } from "@/components/shared/surfaces";
import { AuroraSketchBackdrop } from "@/components/landing/aurora-sketch-backdrop";
import { HeroCbtPreview } from "@/components/landing/hero-cbt-preview";
import {
  DiagnosticsShowcase,
  MistakeBankShowcase,
  UtmeMockShowcase,
} from "@/components/landing/showcases";
import { FaqAccordion } from "@/components/landing/faq-accordion";
import { LandingFooter } from "@/components/landing/footer";

const FAQ_ITEMS = [
  {
    question: "How does JamQuest calculate the projected /400 UTME score?",
    answer:
      "Full mocks follow the JAMB subject split: 60 questions in Use of English and 40 questions each in three science subjects. JamQuest weights each subject by its share of the 180-question paper and scales the combined result to 400. It is a practice estimate, not an official JAMB score.",
  },
  {
    question: "Why does a missed question take two UTC days to resolve?",
    answer:
      "Repeating a question five minutes after seeing the answer tests short-term memory. JamQuest keeps missed items in your Mistake Bank until you answer the original or a linked sibling variation correctly on two separate UTC calendar days.",
  },
  {
    question: "Which JAMB science subjects can I practice?",
    answer:
      "You can drill Use of English, Physics, Chemistry, and Biology either across a full subject or inside a single syllabus topic, with study notes and formulas attached to weak topics.",
  },
  {
    question: "Does JamQuest work on Android phones with slow mobile data?",
    answer:
      "Yes. Every exam screen is designed mobile-first for portrait Android phones with large tap targets, text fallbacks for physics diagrams on weak connections, and local session recovery if your tab reloads mid-test.",
  },
] as const;

const STRUCTURED_DATA = {
  "@context": "https://schema.org",
  "@graph": [
    {
      "@type": "SoftwareApplication",
      name: "JamQuest",
      applicationCategory: "EducationalApplication",
      operatingSystem: "Web, Android, iOS",
      audience: {
        "@type": "EducationalAudience",
        educationalRole: "student",
      },
      description:
        "Topic-tagged JAMB UTME CBT practice platform for Nigerian science students covering Use of English, Physics, Chemistry, and Biology.",
    },
    {
      "@type": "FAQPage",
      mainEntity: FAQ_ITEMS.map((item) => ({
        "@type": "Question",
        name: item.question,
        acceptedAnswer: {
          "@type": "Answer",
          text: item.answer,
        },
      })),
    },
  ],
};

export default function LandingPage() {
  return (
    <div className="min-h-[100dvh] bg-[var(--color-surface-canvas)] text-[var(--color-text-primary)]">
      {/* Structured Data (JSON-LD) for Search Engines */}
      <script
        type="application/ld+json"
        dangerouslySetInnerHTML={{ __html: JSON.stringify(STRUCTURED_DATA) }}
      />

      {/* Quiet Single-Line Navbar */}
      <header className="sticky top-0 z-30 border-b border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)]/90 backdrop-blur-md">
        <div className="mx-auto flex h-16 max-w-[1280px] items-center justify-between px-4 sm:px-6 lg:px-8">
          <BrandLogo href="/" size="md" />

          <nav
            aria-label="Primary navigation"
            className="hidden items-center gap-7 text-sm text-[var(--color-text-secondary)] md:flex"
          >
            <a
              href="#diagnostics"
              className="transition-colors duration-150 hover:text-[var(--color-text-primary)]"
            >
              Diagnostics
            </a>
            <a
              href="#mistake-bank"
              className="transition-colors duration-150 hover:text-[var(--color-text-primary)]"
            >
              Mistake bank
            </a>
            <a
              href="#utme-mock"
              className="transition-colors duration-150 hover:text-[var(--color-text-primary)]"
            >
              UTME Mock
            </a>
            <a
              href="#faq"
              className="transition-colors duration-150 hover:text-[var(--color-text-primary)]"
            >
              FAQ
            </a>
          </nav>

          <div className="flex items-center gap-3">
            <Link
              href="/login"
              className="px-2 py-2 text-sm text-[var(--color-text-secondary)] transition-colors duration-150 hover:text-[var(--color-text-primary)]"
            >
              Sign in
            </Link>
            <Button
              asChild
              size="sm"
              className="sm:min-h-[40px] sm:px-4 sm:text-sm"
            >
              <Link href="/register">
                <KineticLabel text="Start free practice" hoverText="Open workspace →" />
              </Link>
            </Button>
          </div>
        </div>
      </header>

      <main>
        {/* Hero Section: Ethereal Aurora + Conceptual Sketch + Interactive Live CBT */}
        <section className="relative overflow-hidden border-b border-[var(--color-border-hairline)]">
          <AuroraSketchBackdrop />

          <div className="relative mx-auto max-w-[1280px] px-4 pb-16 pt-12 sm:px-6 md:pb-24 md:pt-20 lg:px-8">
            <PageReveal className="max-w-[680px] space-y-5">
              <h1 className="font-display text-4xl font-medium leading-[1.08] tracking-[-0.02em] text-[var(--color-text-primary)] sm:text-5xl lg:text-6xl">
                Practice JAMB UTME until each topic{" "}
                <SketchUnderline>holds under time</SketchUnderline>
              </h1>
              <p className="max-w-[56ch] text-base leading-relaxed text-[var(--color-text-secondary)]">
                Drill Physics, Chemistry, Biology, and Use of English by topic.
                Track 60% mastery, repair weak foundations, and sit full
                180-question mocks on your phone.
              </p>
              <div className="flex flex-col gap-3 pt-1 sm:flex-row sm:items-center">
                <Button asChild size="lg" className="w-full sm:w-auto">
                  <Link href="/register">
                    <KineticLabel text="Start free practice" hoverText="Begin timed drill →" />
                  </Link>
                </Button>
                <Button
                  asChild
                  variant="secondary"
                  size="lg"
                  className="w-full sm:w-auto"
                >
                  <Link href="/login">
                    <KineticLabel text="Sign in" hoverText="Continue practice" />
                  </Link>
                </Button>
              </div>
            </PageReveal>

            <PageReveal delay={0.1} className="mt-10 md:mt-14">
              <HeroCbtPreview />
            </PageReveal>
          </div>
        </section>

        {/* Section 2: Diagnostics — Interactive Prerequisite Dependency Map */}
        <section
          id="diagnostics"
          className="mx-auto max-w-[1280px] px-4 py-16 sm:px-6 md:py-24 lg:px-8"
        >
          <SectionReveal className="grid grid-cols-1 gap-8 lg:grid-cols-12 lg:items-center">
            <div className="space-y-4 lg:col-span-5">
              <h2 className="font-display text-3xl font-medium leading-tight text-[var(--color-text-primary)] sm:text-4xl">
                Fix the foundation topic before you lose marks
              </h2>
              <p className="text-sm leading-relaxed text-[var(--color-text-secondary)] sm:text-base">
                You see your best score beside the 60% mastery line on each
                topic. When Projectile Motion sits at 35%, JamQuest points you
                to Vectors and opens the worked formulas you need first.
              </p>
              <p className="font-mono-tabular text-xs text-[var(--color-text-muted)]">
                Select any topic card to inspect its foundation diagnosis.
              </p>
            </div>

            <div className="lg:col-span-7">
              <DiagnosticsShowcase />
            </div>
          </SectionReveal>
        </section>

        {/* Section 3: Mistake Bank — 2-Day UTC Transfer + Smart Retake + 40s Quadrant */}
        <section
          id="mistake-bank"
          className="border-y border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]"
        >
          <SectionReveal className="mx-auto max-w-[1280px] px-4 py-16 sm:px-6 md:py-24 lg:px-8">
            <div className="mb-10 max-w-[600px] space-y-2.5">
              <h2 className="font-display text-3xl font-medium text-[var(--color-text-primary)] sm:text-4xl">
                Prove you remember missed questions across two days
              </h2>
              <p className="text-sm leading-relaxed text-[var(--color-text-secondary)] sm:text-base">
                Answering the same stem five minutes later tests short-term
                memory. JamQuest keeps missed questions active until you pass
                the original or a sibling variation on two separate UTC days.
              </p>
            </div>

            <MistakeBankShowcase />
          </SectionReveal>
        </section>

        {/* Section 4: UTME Mock — /400 Radial Gauge + 120-Min Fatigue Curve */}
        <section
          id="utme-mock"
          className="mx-auto max-w-[1280px] px-4 py-16 sm:px-6 md:py-24 lg:px-8"
        >
          <SectionReveal className="aurora-milestone-wash space-y-8 rounded-[var(--radius-shell)] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-5 sm:p-8 lg:p-10">
            <div className="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
              <div className="max-w-[600px] space-y-2.5">
                <h2 className="font-display text-3xl font-medium text-[var(--color-text-primary)] sm:text-4xl">
                  Sit a full 180-question mock before exam morning
                </h2>
                <p className="text-sm leading-relaxed text-[var(--color-text-secondary)] sm:text-base">
                  Answer 60 English questions and 40 each in three science
                  subjects inside a 120-minute clock. Check your projected /400
                  score against your target cutoff and spot late-exam fatigue.
                </p>
              </div>

              <Button asChild size="lg" className="w-full shrink-0 sm:w-auto">
                <Link href="/register">
                  <KineticLabel text="Start free practice" hoverText="Launch 180-Q mock →" />
                </Link>
              </Button>
            </div>

            <UtmeMockShowcase />
          </SectionReveal>
        </section>

        {/* Section 5: Concise UTME FAQ (SEO + Objection Handling) */}
        <section
          id="faq"
          className="mx-auto max-w-[1280px] px-4 pb-16 pt-4 sm:px-6 md:pb-24 lg:px-8"
        >
          <SectionReveal className="grid grid-cols-1 gap-8 lg:grid-cols-12">
            <div className="space-y-2 lg:col-span-4">
              <h2 className="font-display text-3xl font-medium text-[var(--color-text-primary)]">
                Common questions
              </h2>
              <p className="text-sm leading-relaxed text-[var(--color-text-secondary)]">
                How scoring, two-day mistake transfer, and mobile practice work.
              </p>
            </div>

            <div className="lg:col-span-8">
              <FaqAccordion items={FAQ_ITEMS} />
            </div>
          </SectionReveal>
        </section>
      </main>

      <LandingFooter />
    </div>
  );
}
