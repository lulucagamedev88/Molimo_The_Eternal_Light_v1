import React, { useId } from 'react';

interface VeinsOverlayProps {
  /** Opacity between 0.05 and 0.12 for subtle ancestral engraving */
  opacity?: number;
  /** Offset shift in px so adjacent panels don't align identically */
  offsetX?: number;
  offsetY?: number;
  className?: string;
}

/**
 * "As Veias do Reino" (The Veins of the Kingdom)
 * Crisp pixel-art SVG engraving pattern inspired by the attached reference:
 * irregular orthogonal veins, varied squares, bisected rectangles, and stepped branches
 * rendered exclusively in discreet Antique Gold (#C99E4C) and Champagne Gold (#E8CD8A).
 */
export const VeinsOverlay: React.FC<VeinsOverlayProps> = ({
  opacity = 0.08,
  offsetX = 0,
  offsetY = 0,
  className = '',
}) => {
  const patternId = useId().replace(/:/g, '');

  return (
    <svg
      aria-hidden="true"
      className={`pointer-events-none select-none absolute inset-0 w-full h-full pixel-art ${className}`}
      shapeRendering="crispEdges"
      style={{ opacity }}
    >
      <defs>
        <pattern
          id={patternId}
          width="320"
          height="200"
          patternUnits="userSpaceOnUse"
          patternTransform={`translate(${offsetX}, ${offsetY})`}
        >
          {/* Group 1: Antique Gold (#C99E4C) primary irregular orthogonal veins & varied nodes */}
          <g fill="none" stroke="#C99E4C" strokeWidth="1">
            {/* Top-left cluster */}
            <rect x="14" y="10" width="12" height="12" />
            <path d="M26 16 H44 V28 H56" />
            <rect x="56" y="22" width="14" height="10" />
            <path d="M63 22 V6 M70 27 H92 V14" />
            <rect x="86" y="4" width="16" height="10" />
            <path d="M94 4 V14 M102 9 H118" />

            {/* Mid-top irregular split rectangles & branches */}
            <rect x="128" y="14" width="20" height="12" />
            <path d="M138 14 V26 M138 26 V42 H120" />
            <rect x="108" y="36" width="12" height="12" />
            <path d="M108 42 H82 V58 H64" />
            <path d="M148 20 H176 V8 H194" />
            <rect x="194" y="4" width="14" height="14" />
            <path d="M201 18 V36 H224" />

            {/* Top-right cluster */}
            <rect x="224" y="28" width="18" height="12" />
            <path d="M233 28 V14 H260 V24" />
            <rect x="256" y="24" width="10" height="10" />
            <path d="M266 29 H292 V12 H310" />
            <rect x="284" y="42" width="16" height="14" />
            <path d="M284 49 H262 V68" />
            <path d="M300 49 H320" />

            {/* Upper-middle organic network */}
            <path d="M0 44 H22 V64 H38" />
            <rect x="38" y="56" width="14" height="14" />
            <path d="M45 70 V88 H24 V104" />
            <path d="M52 63 H78" />
            <rect x="78" y="56" width="10" height="10" />
            <path d="M88 61 H104 V80" />

            {/* Central sanctuary nexus (larger square node + radiating veins) */}
            <rect x="136" y="72" width="24" height="24" />
            <path d="M148 72 V54 H168 V42" />
            <path d="M136 84 H116 V72 H104" />
            <path d="M160 86 H188 V70 H202" />
            <rect x="202" y="62" width="14" height="14" />
            <path d="M216 69 H238 V88 H254" />
            <path d="M148 96 V116 H172" />

            {/* Split twin rectangles like reference */}
            <rect x="172" y="108" width="22" height="14" />
            <path d="M183 108 V122 M194 115 H220 V98" />
            <rect x="254" y="82" width="18" height="12" />
            <path d="M263 82 V94 M272 88 H296 V110 H314" />

            {/* Lower-left stepped veins */}
            <rect x="8" y="104" width="16" height="12" />
            <path d="M16 116 V138 H36" />
            <rect x="36" y="128" width="14" height="14" />
            <path d="M50 135 H76 V118 H94" />
            <rect x="94" y="110" width="12" height="12" />
            <path d="M100 122 V146 H124" />
            <path d="M76 135 V158 H54 V172" />

            {/* Bottom-center asymmetrical connections */}
            <rect x="124" y="140" width="16" height="16" />
            <path d="M132 156 V176 H104 V192" />
            <path d="M140 148 H164 V166 H190" />
            <rect x="190" y="158" width="14" height="14" />
            <path d="M197 158 V138 H222" />
            <path d="M204 165 H236 V182 H256" />

            {/* Bottom-right labyrinthine branches */}
            <rect x="256" y="172" width="18" height="14" />
            <path d="M265 172 V150 H242 V132" />
            <rect x="234" y="120" width="14" height="12" />
            <path d="M248 126 H280 V144 H298" />
            <rect x="298" y="136" width="12" height="12" />
            <path d="M304 148 V176 H286" />
            <path d="M274 179 H320" />

            {/* Bottom edge & wraparound continuity stems */}
            <rect x="18" y="168" width="14" height="12" />
            <path d="M25 180 V200 M32 174 H54" />
            <path d="M160 176 V200 M0 165 H18" />
            <path d="M201 0 V4 M14 0 V10 M160 0 V12" />
          </g>

          {/* Group 2: Champagne Gold (#E8CD8A) sparse sacred junction nodes */}
          <g fill="none" stroke="#E8CD8A" strokeWidth="1">
            <rect x="136" y="72" width="24" height="24" />
            <rect x="144" y="80" width="8" height="8" />
            <rect x="56" y="22" width="14" height="10" />
            <rect x="202" y="62" width="14" height="14" />
            <rect x="36" y="128" width="14" height="14" />
            <rect x="256" y="172" width="18" height="14" />
          </g>
        </pattern>
      </defs>

      <rect width="100%" height="100%" fill={`url(#${patternId})`} />
    </svg>
  );
};
