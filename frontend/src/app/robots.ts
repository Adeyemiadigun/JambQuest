import type { MetadataRoute } from "next";

export default function robots(): MetadataRoute.Robots {
  const siteUrl = process.env.NEXT_PUBLIC_SITE_URL ?? "https://jamquest.app";

  return {
    rules: [
      {
        userAgent: "*",
        allow: ["/", "/login", "/register"],
        disallow: [
          "/dashboard",
          "/syllabus",
          "/practice",
          "/mocks",
          "/mistakes",
          "/history",
          "/analytics",
          "/settings",
          "/exam",
        ],
      },
    ],
    sitemap: `${siteUrl}/sitemap.xml`,
  };
}
