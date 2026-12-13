import { ArrowSquareOut } from "@phosphor-icons/react";

/**
 * Structural subset shared by the published topic note (`StudyNoteDto`) and a
 * student's personal note (`StudentStudyNoteDto`) — both carry the same
 * reader fields, so one article component renders either.
 */
export interface StudyNoteArticleNote {
  title: string;
  content: string;
  keyConcepts: string | null;
  keyFormulas: string | null;
  workedExample: string | null;
  videoUrl: string | null;
  suggestedVideosJson?: string | null;
  suggestedSearchQuery?: string | null;
}

interface SuggestedVideo {
  title: string;
  url: string;
  channel?: string;
}

/**
 * `suggestedVideosJson` is a JSON string written by the generation pipeline
 * (array of `{ title, url, channel, relevanceScore }`, camelCase). Parse
 * defensively: malformed JSON or unexpected entries yield no videos rather
 * than breaking the reader.
 */
function parseSuggestedVideos(json: string | null | undefined): SuggestedVideo[] {
  if (!json) return [];

  try {
    const parsed: unknown = JSON.parse(json);
    if (!Array.isArray(parsed)) return [];

    const videos: SuggestedVideo[] = [];
    for (const entry of parsed) {
      if (!entry || typeof entry !== "object") continue;
      const candidate = entry as Record<string, unknown>;
      const url = candidate.url ?? candidate.videoUrl;
      if (typeof url !== "string" || url.trim() === "") continue;
      // Defense in depth: never render a non-HTTPS href from parsed JSON.
      if (!url.startsWith("https://")) continue;
      videos.push({
        title: typeof candidate.title === "string" && candidate.title.trim() !== "" ? candidate.title : url,
        url,
        channel: typeof candidate.channel === "string" && candidate.channel.trim() !== "" ? candidate.channel : undefined,
      });
    }
    return videos;
  } catch {
    return [];
  }
}

const videoLinkClassName =
  "inline-flex min-h-[44px] items-center gap-2 rounded-[4px] border border-[var(--color-border-strong)] px-4 text-sm font-medium text-[var(--color-accent-ink)] transition-colors hover:bg-[var(--color-accent-tint)]";

export function StudyNoteArticle({ note }: { note: StudyNoteArticleNote }) {
  const seenVideoUrls = new Set<string>(note.videoUrl ? [note.videoUrl] : []);
  const suggestedVideos = parseSuggestedVideos(note.suggestedVideosJson).filter((video) => {
    if (seenVideoUrls.has(video.url)) return false;
    seenVideoUrls.add(video.url);
    return true;
  });
  const searchQuery = note.suggestedSearchQuery?.trim() ? note.suggestedSearchQuery : null;
  const showSearchFallback = !note.videoUrl && suggestedVideos.length === 0 && searchQuery !== null;

  return (
    <article className="space-y-6">
      <header className="space-y-2">
        <p className="font-mono-tabular text-[11px] uppercase tracking-[0.14em] text-[var(--color-accent-ink)]">
          Topic study dossier
        </p>
        <h1 className="font-display text-3xl font-medium tracking-tight text-[var(--color-text-primary)] sm:text-4xl">
          {note.title}
        </h1>
      </header>

      <div className="divide-y divide-[var(--color-border-hairline)] rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-elevated)]">
        <section className="space-y-2.5 p-6">
          <h2 className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
            Concept summary
          </h2>
          <p className="max-w-[68ch] whitespace-pre-line text-sm leading-[1.75] text-[var(--color-text-primary)] sm:text-base">
            {note.content}
          </p>
        </section>

        {note.keyConcepts ? (
          <section className="space-y-2.5 p-6">
            <h2 className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
              Key concepts
            </h2>
            <p className="max-w-[68ch] whitespace-pre-line text-sm leading-[1.75] text-[var(--color-text-secondary)]">
              {note.keyConcepts}
            </p>
          </section>
        ) : null}

        {note.keyFormulas ? (
          <section className="space-y-2.5 p-6">
            <h2 className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-accent-ink)]">
              Key formulas
            </h2>
            <pre className="overflow-x-auto rounded-[4px] border-l-2 border-[var(--color-accent)] bg-[var(--color-surface-canvas)] p-4 font-mono-tabular text-xs leading-relaxed text-[var(--color-text-primary)] sm:text-sm">
              {note.keyFormulas}
            </pre>
          </section>
        ) : null}

        {note.workedExample ? (
          <section className="space-y-2.5 p-6">
            <h2 className="font-mono-tabular text-[11px] font-medium uppercase tracking-wider text-[var(--color-text-muted)]">
              Worked example
            </h2>
            <div className="rounded-[4px] border border-[var(--color-border-hairline)] bg-[var(--color-surface-canvas)] p-4">
              <p className="max-w-[68ch] whitespace-pre-line text-sm leading-[1.75] text-[var(--color-text-secondary)]">
                {note.workedExample}
              </p>
            </div>
          </section>
        ) : null}

        {note.videoUrl || suggestedVideos.length > 0 || showSearchFallback ? (
          <section className="space-y-3 p-6">
            {note.videoUrl ? (
              <a
                href={note.videoUrl}
                target="_blank"
                rel="noreferrer"
                className={videoLinkClassName}
              >
                Watch walkthrough video
                <ArrowSquareOut size={16} weight="regular" />
              </a>
            ) : null}

            {suggestedVideos.length > 0 ? (
              <ul className="space-y-2">
                {suggestedVideos.map((video) => (
                  <li key={video.url}>
                    <a
                      href={video.url}
                      target="_blank"
                      rel="noreferrer"
                      className={videoLinkClassName}
                    >
                      <span>
                        {video.title}
                        {video.channel ? (
                          <span className="text-[var(--color-text-muted)]"> · {video.channel}</span>
                        ) : null}
                      </span>
                      <ArrowSquareOut size={16} weight="regular" />
                    </a>
                  </li>
                ))}
              </ul>
            ) : null}

            {showSearchFallback ? (
              <a
                href={`https://www.youtube.com/results?search_query=${encodeURIComponent(searchQuery)}`}
                target="_blank"
                rel="noreferrer"
                className={videoLinkClassName}
              >
                Search YouTube for walkthroughs
                <ArrowSquareOut size={16} weight="regular" />
              </a>
            ) : null}
          </section>
        ) : null}
      </div>
    </article>
  );
}
