import type { Metadata, Viewport } from "next";
import { DM_Sans, IBM_Plex_Mono, Playfair_Display } from "next/font/google";
import { Providers } from "@/components/providers";
import "./globals.css";

const playfair = Playfair_Display({
  subsets: ["latin"],
  weight: ["400", "500", "600"],
  variable: "--font-playfair",
  display: "swap",
});

const dmSans = DM_Sans({
  subsets: ["latin"],
  weight: ["400", "500", "600"],
  variable: "--font-dm-sans",
  display: "swap",
});

const ibmPlexMono = IBM_Plex_Mono({
  subsets: ["latin"],
  weight: ["400", "500"],
  variable: "--font-ibm-plex-mono",
  display: "swap",
});

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://jamquest.app";

export const metadata: Metadata = {
  metadataBase: new URL(siteUrl),
  title: {
    default: "JAMB UTME CBT Practice for Science Students | JamQuest",
    template: "%s | JamQuest",
  },
  description:
    "Practice JAMB UTME Physics, Chemistry, Biology, and English by topic. Track 60% mastery, clear mistakes over two UTC days, and sit 180-question mocks.",
  applicationName: "JamQuest",
  keywords: [
    "JAMB UTME CBT practice",
    "JAMB Physics past questions",
    "JAMB Chemistry practice",
    "JAMB Biology CBT",
    "UTME 180 question mock",
    "Nigerian science students exam prep",
  ],
  alternates: {
    canonical: "/",
  },
  openGraph: {
    type: "website",
    locale: "en_NG",
    url: "/",
    siteName: "JamQuest",
    title: "JAMB UTME CBT Practice for Science Students | JamQuest",
    description:
      "Drill Physics, Chemistry, Biology, and English by topic. Track 60% mastery, fix weak foundations, and sit full 180-question UTME mocks.",
  },
  twitter: {
    card: "summary_large_image",
    title: "JAMB UTME CBT Practice for Science Students | JamQuest",
    description:
      "Topic-tagged JAMB UTME CBT practice, two-day mistake transfer, and 180-question exam mocks.",
  },
  manifest: "/manifest.webmanifest",
};

export const viewport: Viewport = {
  width: "device-width",
  initialScale: 1,
  themeColor: "#F7F8FA",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html
      lang="en"
      className={`${playfair.variable} ${dmSans.variable} ${ibmPlexMono.variable}`}
    >
      <body className="min-h-[100dvh] bg-[var(--color-surface-canvas)] text-[var(--color-text-primary)]">
        <Providers>{children}</Providers>
      </body>
    </html>
  );
}
