import React, { useCallback, useEffect, useId, useMemo, useRef, useState } from 'react';
import { PixelButton, PixelDivider, PixelPanel } from './PixelFrame';
import { PixelCrestEmblem } from './PixelSprites';

type TransitionPhase = 'OPEN' | 'CLOSING' | 'CLOSED_HOLD' | 'OPENING';
type PropagationDirection =
  | 'edges_to_center'
  | 'center_to_edges'
  | 'left_to_right'
  | 'right_to_left'
  | 'top_to_bottom'
  | 'bottom_to_top';
type TransitionResolution = '1920x1080' | '2560x1080' | '3440x1440';
type TransitionTab = 'ciclo' | 'responsividade' | 'parametros' | 'unity';

interface TransitionConfig {
  durationMs: number;
  propagationSpeed: number;
  textureScale: number;
  veinsOpacity: number;
  contrastIntensity: number;
  goldColor: string;
  backgroundColor: string;
  direction: PropagationDirection;
}

const GOLD_PRESETS = [
  { label: 'Ouro Antigo', hex: '#C99E4C' },
  { label: 'Ouro Champanhe', hex: '#E8CD8A' },
  { label: 'Bronze', hex: '#7A5A32' },
];

const BG_PRESETS = [
  { label: 'Obsidiana', hex: '#110F0D' },
  { label: 'Castanho Escuro', hex: '#16110C' },
  { label: 'Marrom Profundo', hex: '#1E150D' },
  { label: 'Preto', hex: '#0A0807' },
];

const DIRECTION_OPTIONS: { id: PropagationDirection; label: string }[] = [
  { id: 'edges_to_center', label: 'Extremidades → Centro' },
  { id: 'center_to_edges', label: 'Centro → Extremidades' },
  { id: 'left_to_right', label: 'Esquerda → Direita' },
  { id: 'right_to_left', label: 'Direita → Esquerda' },
  { id: 'top_to_bottom', label: 'Cima → Baixo' },
  { id: 'bottom_to_top', label: 'Baixo → Cima' },
];

const GRID_COLS = 24;
const GRID_ROWS = 14;

interface MaskCell {
  col: number;
  row: number;
  order: number;
}

function buildMaskCells(direction: PropagationDirection): MaskCell[] {
  const cells: MaskCell[] = [];
  for (let row = 0; row < GRID_ROWS; row++) {
    for (let col = 0; col < GRID_COLS; col++) {
      const nx = (col + 0.5) / GRID_COLS;
      const ny = (row + 0.5) / GRID_ROWS;
      const edgeDist = Math.min(nx, 1 - nx, ny, 1 - ny) * 2; // 0 at edges, 1 at center
      const jitter = (((col * 37 + row * 19 + col * row * 7) % 13) / 13) * 0.18;

      let baseOrder = edgeDist;
      if (direction === 'center_to_edges') baseOrder = 1 - edgeDist;
      else if (direction === 'left_to_right') baseOrder = nx;
      else if (direction === 'right_to_left') baseOrder = 1 - nx;
      else if (direction === 'top_to_bottom') baseOrder = ny;
      else if (direction === 'bottom_to_top') baseOrder = 1 - ny;

      const order = Math.max(0, Math.min(1, baseOrder * 0.82 + jitter));
      cells.push({ col, row, order });
    }
  }
  return cells;
}

/**
 * Curtain renderer using the exact 320x200 approved "The Veins" geometric pattern
 * (preserving every line, square, bisected rectangle, and stepped branch).
 */
const VeinsTransitionCurtain: React.FC<{
  progress: number; // 0 = fully open, 1 = full coverage
  config: TransitionConfig;
  className?: string;
}> = ({ progress, config, className = '' }) => {
  const uid = useId().replace(/:/g, '');
  const primaryPatternId = `veins-p-${uid}`;
  const secondaryPatternId = `veins-s-${uid}`;
  const bgMaskId = `bg-mask-${uid}`;
  const veinsMaskId = `veins-mask-${uid}`;
  const densityMaskId = `density-mask-${uid}`;

  const cells = useMemo(() => buildMaskCells(config.direction), [config.direction]);

  if (progress <= 0.001) return null;

  // Apply propagation speed curve cleanly while guaranteeing 0 -> 0 and 1 -> 1
  const shaped = Math.min(1, Math.max(0, Math.pow(progress, 1 / config.propagationSpeed)));
  const isFullHold = progress >= 0.995;

  const secondaryColor =
    config.goldColor.toUpperCase() === '#E8CD8A'
      ? '#F4EFE4'
      : config.goldColor.toUpperCase() === '#7A5A32'
      ? '#C99E4C'
      : '#E8CD8A';

  const primaryOpacity = Math.min(1, config.veinsOpacity * config.contrastIntensity);
  const secondaryOpacity = Math.min(1, config.veinsOpacity * 0.72 * config.contrastIntensity);

  const renderApprovedVeinsTile = (patternId: string, strokeMain: string, strokeNode: string, offsetX: number, offsetY: number) => (
    <pattern
      id={patternId}
      width="320"
      height="200"
      patternUnits="userSpaceOnUse"
      patternTransform={`translate(${offsetX}, ${offsetY}) scale(${config.textureScale})`}
    >
      <g fill="none" stroke={strokeMain} strokeWidth="1">
        <rect x="14" y="10" width="12" height="12" />
        <path d="M26 16 H44 V28 H56" />
        <rect x="56" y="22" width="14" height="10" />
        <path d="M63 22 V6 M70 27 H92 V14" />
        <rect x="86" y="4" width="16" height="10" />
        <path d="M94 4 V14 M102 9 H118" />

        <rect x="128" y="14" width="20" height="12" />
        <path d="M138 14 V26 M138 26 V42 H120" />
        <rect x="108" y="36" width="12" height="12" />
        <path d="M108 42 H82 V58 H64" />
        <path d="M148 20 H176 V8 H194" />
        <rect x="194" y="4" width="14" height="14" />
        <path d="M201 18 V36 H224" />

        <rect x="224" y="28" width="18" height="12" />
        <path d="M233 28 V14 H260 V24" />
        <rect x="256" y="24" width="10" height="10" />
        <path d="M266 29 H292 V12 H310" />
        <rect x="284" y="42" width="16" height="14" />
        <path d="M284 49 H262 V68" />
        <path d="M300 49 H320" />

        <path d="M0 44 H22 V64 H38" />
        <rect x="38" y="56" width="14" height="14" />
        <path d="M45 70 V88 H24 V104" />
        <path d="M52 63 H78" />
        <rect x="78" y="56" width="10" height="10" />
        <path d="M88 61 H104 V80" />

        <rect x="136" y="72" width="24" height="24" />
        <path d="M148 72 V54 H168 V42" />
        <path d="M136 84 H116 V72 H104" />
        <path d="M160 86 H188 V70 H202" />
        <rect x="202" y="62" width="14" height="14" />
        <path d="M216 69 H238 V88 H254" />
        <path d="M148 96 V116 H172" />

        <rect x="172" y="108" width="22" height="14" />
        <path d="M183 108 V122 M194 115 H220 V98" />
        <rect x="254" y="82" width="18" height="12" />
        <path d="M263 82 V94 M272 88 H296 V110 H314" />

        <rect x="8" y="104" width="16" height="12" />
        <path d="M16 116 V138 H36" />
        <rect x="36" y="128" width="14" height="14" />
        <path d="M50 135 H76 V118 H94" />
        <rect x="94" y="110" width="12" height="12" />
        <path d="M100 122 V146 H124" />
        <path d="M76 135 V158 H54 V172" />

        <rect x="124" y="140" width="16" height="16" />
        <path d="M132 156 V176 H104 V192" />
        <path d="M140 148 H164 V166 H190" />
        <rect x="190" y="158" width="14" height="14" />
        <path d="M197 158 V138 H222" />
        <path d="M204 165 H236 V182 H256" />

        <rect x="256" y="172" width="18" height="14" />
        <path d="M265 172 V150 H242 V132" />
        <rect x="234" y="120" width="14" height="12" />
        <path d="M248 126 H280 V144 H298" />
        <rect x="298" y="136" width="12" height="12" />
        <path d="M304 148 V176 H286" />
        <path d="M274 179 H320" />

        <rect x="18" y="168" width="14" height="12" />
        <path d="M25 180 V200 M32 174 H54" />
        <path d="M160 176 V200 M0 165 H18" />
        <path d="M201 0 V4 M14 0 V10 M160 0 V12" />
      </g>

      <g fill="none" stroke={strokeNode} strokeWidth="1">
        <rect x="136" y="72" width="24" height="24" />
        <rect x="144" y="80" width="8" height="8" />
        <rect x="56" y="22" width="14" height="10" />
        <rect x="202" y="62" width="14" height="14" />
        <rect x="36" y="128" width="14" height="14" />
        <rect x="256" y="172" width="18" height="14" />
      </g>
    </pattern>
  );

  return (
    <div className={`pointer-events-none select-none overflow-hidden ${className}`}>
      {/* Solid fallback when 100% covered to guarantee zero bleed-through */}
      {isFullHold && (
        <div
          className="absolute inset-0"
          style={{ backgroundColor: config.backgroundColor }}
        />
      )}

      {/* Masked stepped pixel-art curtain & progressive Veins layers */}
      <svg
        aria-hidden="true"
        className="absolute inset-0 w-full h-full pixel-art"
        shapeRendering="crispEdges"
        preserveAspectRatio="none"
      >
        <defs>
          {renderApprovedVeinsTile(primaryPatternId, config.goldColor, secondaryColor, 0, 0)}
          {renderApprovedVeinsTile(secondaryPatternId, secondaryColor, config.goldColor, 96, 58)}

          {/* Stepped dark curtain mask (trails slightly behind leading veins) */}
          <mask id={bgMaskId} maskUnits="objectBoundingBox" maskContentUnits="objectBoundingBox">
            <rect x="0" y="0" width="1" height="1" fill="black" />
            {cells.map((cell) => {
              const threshold = cell.order * 0.72 + 0.14;
              const local = Math.max(0, Math.min(1, (shaped - threshold) / 0.18));
              if (local <= 0) return null;
              const w = 1 / GRID_COLS;
              const h = 1 / GRID_ROWS;
              const lum = Math.round(local * 255);
              return (
                <rect
                  key={`b-${cell.col}-${cell.row}`}
                  x={cell.col * w}
                  y={cell.row * h}
                  width={w + 0.002}
                  height={h + 0.002}
                  fill={`rgb(${lum},${lum},${lum})`}
                />
              );
            })}
          </mask>

          {/* Primary Veins propagation mask (leads from extremities) */}
          <mask id={veinsMaskId} maskUnits="objectBoundingBox" maskContentUnits="objectBoundingBox">
            <rect x="0" y="0" width="1" height="1" fill="black" />
            {cells.map((cell) => {
              const threshold = cell.order * 0.68;
              const local = Math.max(0, Math.min(1, (shaped - threshold) / 0.16));
              if (local <= 0) return null;
              const w = 1 / GRID_COLS;
              const h = 1 / GRID_ROWS;
              const lum = Math.round(local * 255);
              return (
                <rect
                  key={`v-${cell.col}-${cell.row}`}
                  x={cell.col * w}
                  y={cell.row * h}
                  width={w + 0.002}
                  height={h + 0.002}
                  fill={`rgb(${lum},${lum},${lum})`}
                />
              );
            })}
          </mask>

          {/* Secondary density mask (thickens branches between 35% and 100%) */}
          <mask id={densityMaskId} maskUnits="objectBoundingBox" maskContentUnits="objectBoundingBox">
            <rect x="0" y="0" width="1" height="1" fill="black" />
            {cells.map((cell) => {
              const threshold = 0.28 + cell.order * 0.56;
              const local = Math.max(0, Math.min(1, (shaped - threshold) / 0.16));
              if (local <= 0) return null;
              const w = 1 / GRID_COLS;
              const h = 1 / GRID_ROWS;
              const lum = Math.round(local * 255);
              return (
                <rect
                  key={`d-${cell.col}-${cell.row}`}
                  x={cell.col * w}
                  y={cell.row * h}
                  width={w + 0.002}
                  height={h + 0.002}
                  fill={`rgb(${lum},${lum},${lum})`}
                />
              );
            })}
          </mask>
        </defs>

        {/* 1. Dark obsidian / deep brown curtain */}
        <rect
          width="100%"
          height="100%"
          fill={config.backgroundColor}
          mask={isFullHold ? undefined : `url(#${bgMaskId})`}
        />

        {/* 2. Primary golden veins (exact VeinsOverlay tile) */}
        <rect
          width="100%"
          height="100%"
          fill={`url(#${primaryPatternId})`}
          fillOpacity={primaryOpacity}
          mask={isFullHold ? undefined : `url(#${veinsMaskId})`}
        />

        {/* 3. Secondary geometric density layer (exact VeinsOverlay tile shifted) */}
        <rect
          width="100%"
          height="100%"
          fill={`url(#${secondaryPatternId})`}
          fillOpacity={secondaryOpacity}
          mask={isFullHold ? undefined : `url(#${densityMaskId})`}
        />
      </svg>
    </div>
  );
};

/**
 * Purely demonstrative pixel-art scene silhouettes (zero coupling to real game scenes).
 */
const DemoSceneBackdrop: React.FC<{ scene: 'scene_a' | 'scene_b' }> = ({ scene }) => {
  if (scene === 'scene_a') {
    return (
      <div className="absolute inset-0 bg-[#1B1712] flex flex-col justify-between p-6 sm:p-8">
        <div className="flex items-center justify-between">
          <div className="bg-[#110F0D]/90 px-3 py-1.5 shadow-[inset_0_0_0_2px_#7A5A32]">
            <span className="font-pixel text-xs text-[#E8CD8A]">CENA DEMO A · ÁREA EXTERIOR</span>
          </div>
          <span className="font-mono text-[11px] text-[#A89B82]">Cena demonstrativa independente</span>
        </div>

        {/* Pixel-art architectural ruin silhouette */}
        <svg
          viewBox="0 0 320 120"
          shapeRendering="crispEdges"
          className="w-full max-w-[680px] mx-auto pixel-art opacity-90"
          aria-hidden="true"
        >
          <rect x="0" y="96" width="320" height="24" fill="#26211B" />
          <rect x="0" y="94" width="320" height="2" fill="#5E4B38" />
          {/* Desert & olive horizon */}
          <rect x="20" y="80" width="44" height="14" fill="#332C24" />
          <rect x="248" y="82" width="52" height="12" fill="#332C24" />
          <rect x="74" y="86" width="24" height="8" fill="#5B6E43" />
          <rect x="218" y="86" width="22" height="8" fill="#5B6E43" />
          {/* Twin ancestral obelisks + solar arch */}
          <rect x="110" y="34" width="16" height="60" fill="#332C24" />
          <rect x="114" y="38" width="8" height="52" fill="#26211B" />
          <rect x="116" y="42" width="4" height="12" fill="#C99E4C" />
          <rect x="194" y="34" width="16" height="60" fill="#332C24" />
          <rect x="198" y="38" width="8" height="52" fill="#26211B" />
          <rect x="200" y="42" width="4" height="12" fill="#C99E4C" />
          <rect x="126" y="28" width="68" height="10" fill="#5E4B38" />
          <rect x="132" y="30" width="56" height="6" fill="#C99E4C" />
          <rect x="152" y="18" width="16" height="16" fill="#E8CD8A" />
          <rect x="156" y="22" width="8" height="8" fill="#F4EFE4" />
        </svg>

        <div className="flex items-center justify-between text-xs text-[#D6CCB8]">
          <span>Estado: Cena Anterior Ativa</span>
          <span className="font-mono text-[#A89B82]">Sem dependências externas</span>
        </div>
      </div>
    );
  }

  return (
    <div className="absolute inset-0 bg-[#121411] flex flex-col justify-between p-6 sm:p-8">
      <div className="flex items-center justify-between">
        <div className="bg-[#110F0D]/90 px-3 py-1.5 shadow-[inset_0_0_0_2px_#C99E4C]">
          <span className="font-pixel text-xs text-[#F4EFE4]">CENA DEMO B · CÂMARA ANCESTRAL</span>
        </div>
        <span className="font-mono text-[11px] text-[#E8CD8A]">Nova cena carregada</span>
      </div>

      {/* Pixel-art sanctuary interior */}
      <svg
        viewBox="0 0 320 120"
        shapeRendering="crispEdges"
        className="w-full max-w-[680px] mx-auto pixel-art opacity-95"
        aria-hidden="true"
      >
        <rect x="0" y="96" width="320" height="24" fill="#1A1714" />
        <rect x="0" y="94" width="320" height="2" fill="#7A5A32" />
        <rect x="44" y="16" width="232" height="78" fill="#161310" />
        <rect x="44" y="16" width="14" height="78" fill="#26211B" />
        <rect x="262" y="16" width="14" height="78" fill="#26211B" />
        <rect x="92" y="24" width="12" height="70" fill="#332C24" />
        <rect x="216" y="24" width="12" height="70" fill="#332C24" />
        {/* Sacred central plinth */}
        <rect x="136" y="72" width="48" height="22" fill="#3E3429" />
        <rect x="142" y="66" width="36" height="6" fill="#7A5A32" />
        <rect x="150" y="40" width="20" height="20" fill="#C99E4C" />
        <rect x="154" y="44" width="12" height="12" fill="#E8CD8A" />
        <rect x="158" y="48" width="4" height="4" fill="#F4EFE4" />
      </svg>

      <div className="flex items-center justify-between text-xs text-[#E8CD8A]">
        <span>Estado: Próxima Cena Revelada</span>
        <span className="font-mono text-[#D6CCB8]">Transição concluída</span>
      </div>
    </div>
  );
};

export const TransitionCanvasProposal: React.FC<{
  showGrid?: boolean;
  showVeins?: boolean;
}> = ({ showGrid = false }) => {
  const [config, setConfig] = useState<TransitionConfig>({
    durationMs: 1400,
    propagationSpeed: 1.0,
    textureScale: 1.0,
    veinsOpacity: 0.85,
    contrastIntensity: 1.05,
    goldColor: '#C99E4C',
    backgroundColor: '#110F0D',
    direction: 'edges_to_center',
  });

  const [progress, setProgress] = useState<number>(0);
  const [phase, setPhase] = useState<TransitionPhase>('OPEN');
  const [activeScene, setActiveScene] = useState<'scene_a' | 'scene_b'>('scene_a');
  const [statusMessage, setStatusMessage] = useState<string>('Cena pronta e visível.');
  const [viewportRes, setViewportRes] = useState<TransitionResolution>('1920x1080');
  const [showSafeMargins, setShowSafeMargins] = useState<boolean>(false);
  const [fullscreenTest, setFullscreenTest] = useState<boolean>(false);
  const [activeTab, setActiveTab] = useState<TransitionTab>('ciclo');

  const rafRef = useRef<number | null>(null);
  const holdTimerRef = useRef<number | null>(null);

  const stopAnimations = useCallback(() => {
    if (rafRef.current !== null) {
      cancelAnimationFrame(rafRef.current);
      rafRef.current = null;
    }
    if (holdTimerRef.current !== null) {
      window.clearTimeout(holdTimerRef.current);
      holdTimerRef.current = null;
    }
  }, []);

  useEffect(() => {
    return () => stopAnimations();
  }, [stopAnimations]);

  const animateProgress = useCallback(
    (from: number, to: number, onComplete: () => void) => {
      stopAnimations();
      const startTime = performance.now();
      const duration = Math.max(250, config.durationMs);

      const step = (now: number) => {
        const elapsed = now - startTime;
        const t = Math.min(1, elapsed / duration);
        const value = from + (to - from) * t;
        setProgress(value);

        if (t < 1) {
          rafRef.current = requestAnimationFrame(step);
        } else {
          rafRef.current = null;
          setProgress(to);
          onComplete();
        }
      };

      rafRef.current = requestAnimationFrame(step);
    },
    [config.durationMs, stopAnimations]
  );

  const handleCloseTransition = () => {
    setPhase('CLOSING');
    setStatusMessage('A fechar a tela com As Veias do Reino...');
    animateProgress(progress >= 0.99 ? 0 : progress, 1, () => {
      setPhase('CLOSED_HOLD');
      setStatusMessage('Cobertura total ativa. A aguardar preparação da próxima cena.');
    });
  };

  const handleOpenTransition = () => {
    const startFrom = progress <= 0.01 ? 1 : progress;
    if (progress <= 0.01) {
      setProgress(1);
    }
    setPhase('OPENING');
    setStatusMessage('A abrir a cortina de veias para revelar a cena...');
    animateProgress(startFrom, 0, () => {
      setPhase('OPEN');
      setStatusMessage('Cena totalmente visível.');
    });
  };

  const handlePlayFullTransition = (useFullscreen = false) => {
    if (useFullscreen) setFullscreenTest(true);
    setPhase('CLOSING');
    setStatusMessage('1/3 · A fechar cena atual...');

    animateProgress(0, 1, () => {
      setPhase('CLOSED_HOLD');
      setStatusMessage('2/3 · Cobertura total: a preparar próxima cena oculta...');

      holdTimerRef.current = window.setTimeout(() => {
        setActiveScene((prev) => (prev === 'scene_a' ? 'scene_b' : 'scene_a'));
        setPhase('OPENING');
        setStatusMessage('3/3 · Próxima cena pronta — a retrair As Veias...');

        animateProgress(1, 0, () => {
          setPhase('OPEN');
          setStatusMessage('Transição completa concluída.');
          if (useFullscreen) {
            setFullscreenTest(false);
          }
        });
      }, 650);
    });
  };

  const handleManualScrub = (val: number) => {
    stopAnimations();
    setProgress(val);
    if (val >= 0.995) {
      setPhase('CLOSED_HOLD');
      setStatusMessage('Cobertura total (100%) — a próxima cena permanece oculta até estar pronta.');
    } else if (val <= 0.005) {
      setPhase('OPEN');
      setStatusMessage('Cena pronta e visível (0%).');
    } else {
      setPhase('CLOSING');
      setStatusMessage(`Pré-visualização manual (${Math.round(val * 100)}%).`);
    }
  };

  const isUltrawide = viewportRes === '2560x1080' || viewportRes === '3440x1440';

  const phaseBadge =
    phase === 'CLOSED_HOLD'
      ? { text: 'COBERTURA TOTAL (HOLD)', cls: 'bg-[#C99E4C] text-[#110F0D] font-bold' }
      : phase === 'CLOSING'
      ? { text: 'CLOSE TRANSITION', cls: 'bg-[#7A5A32] text-[#F4EFE4]' }
      : phase === 'OPENING'
      ? { text: 'OPEN TRANSITION', cls: 'bg-[#5B6E43] text-[#F4EFE4]' }
      : { text: 'ABERTA (IDLE)', cls: 'bg-[#26211B] text-[#E8CD8A]' };

  return (
    <div className="space-y-6">
      {/* Fullscreen Real-Viewport Overlay Test */}
      {fullscreenTest && (
        <div
          className="fixed inset-0 z-50 pointer-events-auto"
          role="status"
          aria-live="polite"
          aria-label="Demonstração em ecrã inteiro do Transition Canvas"
        >
          <VeinsTransitionCurtain progress={progress} config={config} className="w-full h-full" />
        </div>
      )}

      {/* Header + Mandatory 3 Demonstration Buttons */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">05. Transition Canvas — The Veins</h3>
          <p className="text-sm text-[#A89B82]">
            Componente independente em tela inteira com As Veias do Reino para transições entre cenas, áreas, menus e carregamento.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <PixelButton size="sm" variant="secondary" onClick={handleCloseTransition}>
            CLOSE TRANSITION
          </PixelButton>
          <PixelButton size="sm" variant="secondary" onClick={handleOpenTransition}>
            OPEN TRANSITION
          </PixelButton>
          <PixelButton size="sm" variant="primary" onClick={() => handlePlayFullTransition(false)}>
            PLAY FULL TRANSITION
          </PixelButton>
        </div>
      </div>

      {/* Real-Time Transition Viewport */}
      <PixelPanel variant="ancestral" className="overflow-hidden">
        <div
          className={`relative w-full ${
            isUltrawide ? 'aspect-[21/9]' : 'aspect-[16/9]'
          } min-h-[460px] bg-[#110F0D] overflow-hidden select-none`}
        >
          {/* Underlying Demonstrative Scene (A or B) */}
          <DemoSceneBackdrop scene={activeScene} />

          {/* Independent Transition Canvas Overlay */}
          <VeinsTransitionCurtain
            progress={progress}
            config={config}
            className="absolute inset-0 z-20"
          />

          {/* Closed-Hold Indicator Pill (Only visible inside prototype frame for inspection) */}
          {phase === 'CLOSED_HOLD' && (
            <div className="absolute inset-0 z-30 flex items-center justify-center pointer-events-none p-4">
              <div className="bg-[#110F0D]/90 px-5 py-3 shadow-[inset_0_2px_0_0_#E8CD8A,inset_0_0_0_2px_#7A5A32,0_4px_0_0_#0A0807] flex items-center gap-3">
                <PixelCrestEmblem size={28} />
                <div>
                  <div className="font-pixel text-sm text-[#E8CD8A]">COBERTURA COMPLETA · 100%</div>
                  <div className="text-[11px] text-[#D6CCB8]">
                    Próxima cena preparada ocultamente antes da abertura.
                  </div>
                </div>
              </div>
            </div>
          )}

          {showGrid && <div className="absolute inset-0 pixel-grid-overlay pointer-events-none z-40" />}

          {showSafeMargins && (
            <div
              className="absolute inset-4 sm:inset-6 border border-dashed border-[#E8CD8A]/35 pointer-events-none z-40"
              aria-hidden="true"
            >
              <span className="absolute -top-0.5 right-2 bg-[#110F0D]/90 px-1.5 py-0.5 font-mono text-[10px] text-[#E8CD8A]">
                Overlay Ecrã Inteiro · {viewportRes.replace('x', ' × ')} ({isUltrawide ? '21:9' : '16:9'})
              </span>
            </div>
          )}
        </div>

        {/* Status Footer Strip inside Preview */}
        <div className="bg-[#14110E] border-t-2 border-[#3E3429] px-4 py-2.5 flex flex-wrap items-center justify-between gap-3 text-xs">
          <div className="flex items-center gap-2.5">
            <span className={`font-pixel px-2 py-0.5 text-[11px] ${phaseBadge.cls}`}>
              {phaseBadge.text}
            </span>
            <span className="text-[#D6CCB8]">{statusMessage}</span>
          </div>

          <div className="flex flex-wrap items-center gap-3">
            {phase === 'CLOSED_HOLD' && (
              <button
                type="button"
                onClick={() => setActiveScene((s) => (s === 'scene_a' ? 'scene_b' : 'scene_a'))}
                className="font-pixel px-2.5 py-1 text-[11px] bg-[#26211B] text-[#E8CD8A] shadow-[inset_0_0_0_1px_#C99E4C] cursor-pointer"
              >
                Trocar Cena Oculta ({activeScene === 'scene_a' ? 'A → B' : 'B → A'})
              </button>
            )}
            <button
              type="button"
              onClick={() => handlePlayFullTransition(true)}
              className="font-pixel px-2.5 py-1 text-[11px] bg-[#26211B] text-[#F4EFE4] hover:text-[#E8CD8A] shadow-[inset_0_0_0_1px_#7A5A32] cursor-pointer"
            >
              Testar em Ecrã Inteiro
            </button>
            <span className="font-mono tabular-nums text-[#E8CD8A]">
              {Math.round(progress * 100)}%
            </span>
          </div>
        </div>
      </PixelPanel>

      {/* Configurable Parameters Panel (All 8 Requested Parameters + Manual Scrub) */}
      <PixelPanel variant="royal" className="p-5 bg-[#161310]">
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-6">
          {/* Sliders */}
          <div className="lg:col-span-7 grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div className="space-y-1.5">
              <div className="flex justify-between text-xs">
                <label htmlFor="tc-duration" className="font-pixel text-[#E8CD8A]">
                  Duração da Animação
                </label>
                <span className="font-mono tabular-nums text-[#F4EFE4]">{config.durationMs} ms</span>
              </div>
              <input
                id="tc-duration"
                type="range"
                min={600}
                max={3000}
                step={100}
                value={config.durationMs}
                onChange={(e) => setConfig((c) => ({ ...c, durationMs: Number(e.target.value) }))}
                className="w-full accent-[#C99E4C]"
              />
            </div>

            <div className="space-y-1.5">
              <div className="flex justify-between text-xs">
                <label htmlFor="tc-speed" className="font-pixel text-[#E8CD8A]">
                  Velocidade de Propagação
                </label>
                <span className="font-mono tabular-nums text-[#F4EFE4]">
                  {config.propagationSpeed.toFixed(1)}×
                </span>
              </div>
              <input
                id="tc-speed"
                type="range"
                min={0.5}
                max={2.5}
                step={0.1}
                value={config.propagationSpeed}
                onChange={(e) =>
                  setConfig((c) => ({ ...c, propagationSpeed: Number(e.target.value) }))
                }
                className="w-full accent-[#C99E4C]"
              />
            </div>

            <div className="space-y-1.5">
              <div className="flex justify-between text-xs">
                <label htmlFor="tc-scale" className="font-pixel text-[#E8CD8A]">
                  Escala da Textura (The Veins)
                </label>
                <span className="font-mono tabular-nums text-[#F4EFE4]">
                  {config.textureScale.toFixed(2)}×
                </span>
              </div>
              <input
                id="tc-scale"
                type="range"
                min={0.75}
                max={2.0}
                step={0.25}
                value={config.textureScale}
                onChange={(e) => setConfig((c) => ({ ...c, textureScale: Number(e.target.value) }))}
                className="w-full accent-[#C99E4C]"
              />
            </div>

            <div className="space-y-1.5">
              <div className="flex justify-between text-xs">
                <label htmlFor="tc-opacity" className="font-pixel text-[#E8CD8A]">
                  Opacidade das Veias
                </label>
                <span className="font-mono tabular-nums text-[#F4EFE4]">
                  {Math.round(config.veinsOpacity * 100)}%
                </span>
              </div>
              <input
                id="tc-opacity"
                type="range"
                min={0.25}
                max={1.0}
                step={0.05}
                value={config.veinsOpacity}
                onChange={(e) => setConfig((c) => ({ ...c, veinsOpacity: Number(e.target.value) }))}
                className="w-full accent-[#C99E4C]"
              />
            </div>

            <div className="space-y-1.5">
              <div className="flex justify-between text-xs">
                <label htmlFor="tc-contrast" className="font-pixel text-[#E8CD8A]">
                  Intensidade do Contraste
                </label>
                <span className="font-mono tabular-nums text-[#F4EFE4]">
                  {config.contrastIntensity.toFixed(2)}×
                </span>
              </div>
              <input
                id="tc-contrast"
                type="range"
                min={0.6}
                max={1.6}
                step={0.05}
                value={config.contrastIntensity}
                onChange={(e) =>
                  setConfig((c) => ({ ...c, contrastIntensity: Number(e.target.value) }))
                }
                className="w-full accent-[#C99E4C]"
              />
            </div>

            <div className="space-y-1.5">
              <div className="flex justify-between text-xs">
                <label htmlFor="tc-scrub" className="font-pixel text-[#F4EFE4]">
                  Inspeção Manual do Progresso
                </label>
                <span className="font-mono tabular-nums text-[#E8CD8A]">
                  {Math.round(progress * 100)}%
                </span>
              </div>
              <input
                id="tc-scrub"
                type="range"
                min={0}
                max={1}
                step={0.01}
                value={progress}
                onChange={(e) => handleManualScrub(Number(e.target.value))}
                className="w-full accent-[#E8CD8A]"
              />
            </div>
          </div>

          {/* Colors, Direction & Resolution */}
          <div className="lg:col-span-5 space-y-3.5 lg:border-l-2 lg:border-[#26211B] lg:pl-5">
            <div className="space-y-1.5">
              <span className="block font-pixel text-xs text-[#E8CD8A]">Cor Dourada (Tema)</span>
              <div className="flex flex-wrap gap-1.5">
                {GOLD_PRESETS.map((g) => (
                  <button
                    key={g.hex}
                    type="button"
                    onClick={() => setConfig((c) => ({ ...c, goldColor: g.hex }))}
                    className={`font-pixel px-2.5 py-1 text-[11px] flex items-center gap-1.5 cursor-pointer ${
                      config.goldColor === g.hex
                        ? 'bg-[#C99E4C] text-[#110F0D] font-bold'
                        : 'bg-[#26211B] text-[#D6CCB8] shadow-[inset_0_0_0_1px_#5E4B38]'
                    }`}
                  >
                    <span
                      className="w-2.5 h-2.5 border border-[#0A0807]"
                      style={{ backgroundColor: g.hex }}
                    />
                    {g.label}
                  </button>
                ))}
              </div>
            </div>

            <div className="space-y-1.5">
              <span className="block font-pixel text-xs text-[#E8CD8A]">Cor do Fundo (Cortina)</span>
              <div className="flex flex-wrap gap-1.5">
                {BG_PRESETS.map((bg) => (
                  <button
                    key={bg.hex}
                    type="button"
                    onClick={() => setConfig((c) => ({ ...c, backgroundColor: bg.hex }))}
                    className={`font-pixel px-2.5 py-1 text-[11px] flex items-center gap-1.5 cursor-pointer ${
                      config.backgroundColor === bg.hex
                        ? 'bg-[#C99E4C] text-[#110F0D] font-bold'
                        : 'bg-[#26211B] text-[#D6CCB8] shadow-[inset_0_0_0_1px_#5E4B38]'
                    }`}
                  >
                    <span
                      className="w-2.5 h-2.5 border border-[#5E4B38]"
                      style={{ backgroundColor: bg.hex }}
                    />
                    {bg.label}
                  </button>
                ))}
              </div>
            </div>

            <div className="space-y-1.5">
              <label htmlFor="tc-dir" className="block font-pixel text-xs text-[#E8CD8A]">
                Direção de Propagação
              </label>
              <select
                id="tc-dir"
                value={config.direction}
                onChange={(e) =>
                  setConfig((c) => ({ ...c, direction: e.target.value as PropagationDirection }))
                }
                className="w-full bg-[#110F0D] text-[#F4EFE4] px-2.5 py-1.5 text-xs shadow-[inset_0_0_0_2px_#5E4B38] focus:shadow-[inset_0_0_0_2px_#C99E4C] focus:outline-none"
              >
                {DIRECTION_OPTIONS.map((d) => (
                  <option key={d.id} value={d.id}>
                    {d.label}
                  </option>
                ))}
              </select>
            </div>

            <div className="flex flex-wrap items-center justify-between gap-2 pt-1">
              <div className="flex flex-wrap gap-1">
                {(['1920x1080', '2560x1080', '3440x1440'] as TransitionResolution[]).map((res) => (
                  <button
                    key={res}
                    type="button"
                    onClick={() => setViewportRes(res)}
                    className={`font-mono px-2 py-1 text-[11px] cursor-pointer ${
                      viewportRes === res
                        ? 'bg-[#C99E4C] text-[#110F0D] font-bold'
                        : 'bg-[#26211B] text-[#D6CCB8] shadow-[inset_0_0_0_1px_#5E4B38]'
                    }`}
                  >
                    {res.replace('x', '×')}
                  </button>
                ))}
              </div>
              <label className="inline-flex items-center gap-1.5 text-xs text-[#D6CCB8] cursor-pointer">
                <input
                  type="checkbox"
                  checked={showSafeMargins}
                  onChange={(e) => setShowSafeMargins(e.target.checked)}
                  className="accent-[#C99E4C]"
                />
                <span>Margens</span>
              </label>
            </div>
          </div>
        </div>
      </PixelPanel>

      {/* Deliverables & Architecture Panel */}
      <PixelPanel variant="ancestral" className="p-5 md:p-6">
        <div className="flex flex-wrap items-center justify-between gap-4 pb-4">
          <div>
            <h4 className="font-pixel text-lg text-[#F4EFE4]">Entregáveis do Transition Canvas</h4>
            <p className="text-xs text-[#A89B82]">
              Reutilização fiel de As Veias do Reino (sem nova textura), ciclo Close/Hold/Open, responsividade e scripts C# para Unity 6.5.
            </p>
          </div>
          <div className="flex flex-wrap gap-1.5">
            {(
              [
                { id: 'ciclo', label: 'Ciclo de Transição' },
                { id: 'responsividade', label: '16:9 & 21:9' },
                { id: 'parametros', label: 'Parâmetros & Controlo' },
                { id: 'unity', label: 'Integração Unity 6.5' },
              ] as { id: TransitionTab; label: string }[]
            ).map((t) => (
              <button
                key={t.id}
                type="button"
                onClick={() => setActiveTab(t.id)}
                className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
                  activeTab === t.id
                    ? 'bg-[#C99E4C] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#F4EFE4,0_0_0_2px_#0A0807]'
                    : 'bg-[#26211B] text-[#D6CCB8] hover:text-[#F4EFE4] shadow-[inset_0_0_0_2px_#5E4B38]'
                }`}
              >
                {t.label}
              </button>
            ))}
          </div>
        </div>

        <PixelDivider className="mb-5" />

        {activeTab === 'ciclo' && (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            {[
              { title: '1. Cena Atual (0%)', pct: 0, desc: 'Overlay inativo; a cena atual permanece visível sem bloqueio.' },
              { title: '2. Fechar — Propagação (50%)', pct: 0.5, desc: 'As linhas douradas de The Veins surgem nas extremidades e conectam-se.' },
              { title: '3. Cobertura Total (100%)', pct: 1, desc: 'Estado fechado aguarda preparação da nova cena sem a revelar antes.' },
              { title: '4. Abrir — Inverso (40%)', pct: 0.4, desc: 'As veias retraem-se em sentido inverso revelando a nova cena por baixo.' },
            ].map((item) => (
              <button
                key={item.title}
                type="button"
                onClick={() => handleManualScrub(item.pct)}
                className="text-left bg-[#14110E] p-3.5 shadow-[inset_0_0_0_2px_#3E3429] hover:shadow-[inset_0_0_0_2px_#C99E4C] space-y-2.5 cursor-pointer"
              >
                <div className="font-pixel text-xs text-[#E8CD8A]">{item.title}</div>
                <div className="relative h-20 w-full bg-[#1B1712] border border-[#5E4B38] overflow-hidden">
                  <VeinsTransitionCurtain progress={item.pct} config={config} className="absolute inset-0" />
                </div>
                <p className="text-[11px] text-[#A89B82] leading-snug">{item.desc}</p>
              </button>
            ))}
          </div>
        )}

        {activeTab === 'responsividade' && (
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
            {[
              {
                title: '1920 × 1080 (16:9)',
                aspectClass: 'aspect-[16/9]',
                note: 'O padrão 320×200 de The Veins repete em 1:1 por cima de todo o ecrã sem esticar linhas ou quadrados.',
              },
              {
                title: '2560 × 1080 & 3440 × 1440 (21:9)',
                aspectClass: 'aspect-[21/9]',
                note: 'Em ultrawide, o tiling horizontal acrescenta novas repetições preservando nitidez pixel art e cobertura total.',
              },
            ].map((item) => (
              <div key={item.title} className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3">
                <div className="font-pixel text-sm text-[#E8CD8A]">{item.title}</div>
                <div className={`relative w-full ${item.aspectClass} bg-[#1B1712] border border-[#5E4B38] overflow-hidden`}>
                  <VeinsTransitionCurtain progress={0.68} config={config} className="absolute inset-0" />
                </div>
                <p className="text-xs text-[#A89B82]">{item.note}</p>
              </div>
            ))}
          </div>
        )}

        {activeTab === 'parametros' && (
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-xs text-[#D6CCB8]">
            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2">
              <div className="font-pixel text-sm text-[#E8CD8A]">Controlo Programático</div>
              <ul className="list-disc pl-4 space-y-1.5">
                <li><strong>CloseTransition():</strong> anima de 0% até 100% e entra em <code>ClosedHold</code>.</li>
                <li><strong>OpenTransition():</strong> anima de 100% até 0% para revelar a nova cena.</li>
                <li><strong>PlayFullTransition(routine):</strong> garante troca de cena apenas quando <code>IsFullyCovered == true</code>.</li>
              </ul>
            </div>
            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2">
              <div className="font-pixel text-sm text-[#E8CD8A]">Parâmetros Expostos</div>
              <p className="leading-relaxed">
                Duração da animação, velocidade de propagação, escala da textura, opacidade das veias, intensidade do contraste, cor dourada, cor do fundo e direção de propagação.
              </p>
            </div>
          </div>
        )}

        {activeTab === 'unity' && (
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 text-xs text-[#D6CCB8]">
            <div className="lg:col-span-7 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5">
              <div className="font-pixel text-sm text-[#E8CD8A]">Organização para Unity 6.5</div>
              <pre className="font-mono text-[11px] text-[#F4EFE4] bg-[#110F0D] p-3 overflow-x-auto leading-relaxed">
{`Assets/MolimoByLulucaGameDev/
├── Art/UI/Veins/
│   └── veins_kingdom_tile.png              (Reutilizado sem duplicar)
├── Scripts/Transitions/
│   ├── MolimoTransitionEnums.cs
│   └── MolimoTransitionCanvasController.cs (Sorting Order 32000)
└── Documentation/TRANSITION_CANVAS_INTEGRATION.md`}
              </pre>
            </div>
            <div className="lg:col-span-5 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5 leading-relaxed">
              <div className="font-pixel text-sm text-[#E8CD8A]">Nota de Implementação</div>
              <p>
                Esta demonstração é um protótipo Web interativo; não está ligada ao motor Unity nem criou prefabs ou cenas no Unity Editor. Os scripts C# em <code className="font-mono text-[#F4EFE4]">Scripts/Transitions/</code> estão prontos para montagem no Canvas overlay de Unity 6.5 reutilizando <code className="font-mono text-[#E8CD8A]">veins_kingdom_tile.png</code>.
              </p>
            </div>
          </div>
        )}
      </PixelPanel>
    </div>
  );
};
