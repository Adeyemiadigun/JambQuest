export function AuroraSketchBackdrop() {
  return (
    <div
      aria-hidden="true"
      className="pointer-events-none absolute inset-0 overflow-hidden"
    >
      {/* Ethereal Aurora luminous ribbons (lightweight pure SVG — crisp at every DPI) */}
      <svg
        viewBox="0 0 1440 760"
        fill="none"
        preserveAspectRatio="xMidYMin slice"
        className="absolute inset-0 h-full w-full"
      >
        <defs>
          <radialGradient
            id="jq-aurora-teal"
            cx="0"
            cy="0"
            r="1"
            gradientUnits="userSpaceOnUse"
            gradientTransform="translate(1080 120) rotate(148) scale(640 360)"
          >
            <stop offset="0%" stopColor="#14B8A6" stopOpacity="0.24" />
            <stop offset="48%" stopColor="#0F766E" stopOpacity="0.10" />
            <stop offset="100%" stopColor="#F7F8FA" stopOpacity="0" />
          </radialGradient>

          <radialGradient
            id="jq-aurora-sky"
            cx="0"
            cy="0"
            r="1"
            gradientUnits="userSpaceOnUse"
            gradientTransform="translate(760 40) rotate(22) scale(560 280)"
          >
            <stop offset="0%" stopColor="#38BDF8" stopOpacity="0.20" />
            <stop offset="55%" stopColor="#99F6E4" stopOpacity="0.09" />
            <stop offset="100%" stopColor="#F7F8FA" stopOpacity="0" />
          </radialGradient>

          <radialGradient
            id="jq-aurora-left"
            cx="0"
            cy="0"
            r="1"
            gradientUnits="userSpaceOnUse"
            gradientTransform="translate(180 140) rotate(12) scale(420 260)"
          >
            <stop offset="0%" stopColor="#0F766E" stopOpacity="0.11" />
            <stop offset="100%" stopColor="#F7F8FA" stopOpacity="0" />
          </radialGradient>

          <linearGradient id="jq-ribbon" x1="340" y1="0" x2="1420" y2="420" gradientUnits="userSpaceOnUse">
            <stop offset="0%" stopColor="#0F766E" stopOpacity="0" />
            <stop offset="45%" stopColor="#0F766E" stopOpacity="0.14" />
            <stop offset="78%" stopColor="#38BDF8" stopOpacity="0.16" />
            <stop offset="100%" stopColor="#38BDF8" stopOpacity="0" />
          </linearGradient>
        </defs>

        <rect width="1440" height="760" fill="url(#jq-aurora-teal)" />
        <rect width="1440" height="760" fill="url(#jq-aurora-sky)" />
        <rect width="1440" height="760" fill="url(#jq-aurora-left)" />

        {/* Flowing ethereal silk ribbon */}
        <path
          d="M 420 -40 C 660 110, 920 24, 1180 165 C 1310 235, 1390 290, 1480 260 L 1480 390 C 1340 430, 1210 355, 1070 280 C 860 168, 620 230, 380 80 Z"
          fill="url(#jq-ribbon)"
        />

        {/* Conceptual Sketch: Architectural drafting arcs & coordinate ticks (right side) */}
        <g stroke="#0D1117" strokeOpacity="0.10" strokeWidth="1">
          {/* Concentric protractor arcs */}
          <circle cx="1180" cy="190" r="190" strokeDasharray="4 5" />
          <circle cx="1180" cy="190" r="275" strokeOpacity="0.06" />
          {/* 60% mastery calibration arc highlight */}
          <path
            d="M 1180 0 A 190 190 0 1 1 1026 301"
            stroke="#0F766E"
            strokeOpacity="0.28"
            strokeWidth="1.5"
          />
          {/* Crosshair axes */}
          <line x1="940" y1="190" x2="1420" y2="190" />
          <line x1="1180" y1="-20" x2="1180" y2="410" />
          {/* Tangent physics vector */}
          <path
            d="M 960 330 Q 1120 120 1340 245"
            stroke="#0F766E"
            strokeOpacity="0.22"
            strokeWidth="1.25"
            strokeDasharray="3 4"
          />
          {/* Coordinate registration ticks */}
          <path d="M 1174 70 H 1186 M 1174 130 H 1186 M 1174 250 H 1186 M 1174 310 H 1186" />
          <path d="M 1060 184 V 196 M 1120 184 V 196 M 1240 184 V 196 M 1300 184 V 196" />
        </g>

        {/* Subtle technical annotations */}
        <g fill="#0D1117" fillOpacity="0.26" fontFamily="monospace" fontSize="10">
          <text x="1192" y="64">60% MASTERY</text>
          <text x="1248" y="180">θ = 45°</text>
          <text x="1028" y="318">R = u² sin 2θ / g</text>
        </g>
      </svg>

      {/* Bottom seamless fade into porcelain canvas */}
      <div className="absolute inset-x-0 bottom-0 h-32 bg-gradient-to-b from-transparent to-[var(--color-surface-canvas)]" />
    </div>
  );
}
