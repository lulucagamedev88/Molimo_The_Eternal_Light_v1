import React, { useCallback, useEffect, useState } from 'react';
import { PixelButton, PixelDivider, PixelPanel } from './PixelFrame';
import {
  MapMarkerKind,
  PixelCompassRose,
  PixelCornerOrnament,
  PixelMapMarker,
} from './PixelSprites';
import { VeinsOverlay } from './VeinsOverlay';

type ExplorationState = 'EXPLORED' | 'DISCOVERED' | 'UNKNOWN';
type CompassDirection = 'NORTH' | 'SOUTH' | 'EAST' | 'WEST';
type MapResolution = '1920x1080' | '2560x1080' | '3440x1440';
type WorldMapTab = 'estados' | 'responsividade' | 'recursos' | 'unity';

interface MapRegionDemo {
  id: string;
  name: string;
  code: string;
  state: ExplorationState;
  description: string;
  xPct: number;
  yPct: number;
  wPct: number;
  hPct: number;
  iconKind: MapMarkerKind;
}

interface MapMarkerDemo {
  id: string;
  label: string;
  kind: MapMarkerKind;
  regionId: string;
  xPct: number;
  yPct: number;
  description: string;
}

interface LegendConfigItem {
  id: string;
  label: string;
  kind: MapMarkerKind | 'explored' | 'unknown';
  visible: boolean;
}

const INITIAL_REGIONS: MapRegionDemo[] = [
  {
    id: 'reg-central',
    name: 'Setor Cartográfico 01 (Centro)',
    code: 'SEC-01',
    state: 'EXPLORED',
    description: 'Área demonstrativa explorada. Pronta para receber a cartografia definitiva.',
    xPct: 37,
    yPct: 36,
    wPct: 26,
    hPct: 28,
    iconKind: 'important',
  },
  {
    id: 'reg-north',
    name: 'Setor Cartográfico 02 (Norte)',
    code: 'SEC-02',
    state: 'DISCOVERED',
    description: 'Zona descoberta a norte, com marcadores preliminares ainda por confirmar.',
    xPct: 38,
    yPct: 10,
    wPct: 24,
    hPct: 22,
    iconKind: 'objective',
  },
  {
    id: 'reg-east',
    name: 'Setor Cartográfico 03 (Este)',
    code: 'SEC-03',
    state: 'EXPLORED',
    description: 'Quadrante este explorado com pontos de interesse configuráveis.',
    xPct: 68,
    yPct: 34,
    wPct: 23,
    hPct: 28,
    iconKind: 'poi',
  },
  {
    id: 'reg-west',
    name: 'Setor Cartográfico 04 (Oeste)',
    code: 'SEC-04',
    state: 'UNKNOWN',
    description: 'Registo oculto reservado para futura descoberta durante a exploração.',
    xPct: 9,
    yPct: 33,
    wPct: 24,
    hPct: 30,
    iconKind: 'poi',
  },
  {
    id: 'reg-south',
    name: 'Setor Cartográfico 05 (Sul)',
    code: 'SEC-05',
    state: 'DISCOVERED',
    description: 'Área descoberta com passagem atualmente bloqueada até progressão futura.',
    xPct: 39,
    yPct: 68,
    wPct: 24,
    hPct: 22,
    iconKind: 'locked',
  },
];

const INITIAL_MARKERS: MapMarkerDemo[] = [
  {
    id: 'mk-objective',
    label: 'Objetivo Principal (Demo)',
    kind: 'objective',
    regionId: 'reg-north',
    xPct: 50,
    yPct: 21,
    description: 'Marcador genérico configurável para o objetivo principal ativo.',
  },
  {
    id: 'mk-important',
    label: 'Área Importante (Demo)',
    kind: 'important',
    regionId: 'reg-central',
    xPct: 43,
    yPct: 46,
    description: 'Ponto estrutural demonstrativo dentro do setor explorado.',
  },
  {
    id: 'mk-poi-east',
    label: 'Ponto de Interesse A (Demo)',
    kind: 'poi',
    regionId: 'reg-east',
    xPct: 79,
    yPct: 47,
    description: 'Marco genérico configurável para locais secundários ou santuários.',
  },
  {
    id: 'mk-poi-west',
    label: 'Ponto de Interesse B (Demo)',
    kind: 'poi',
    regionId: 'reg-west',
    xPct: 20,
    yPct: 48,
    description: 'Marcador oculto enquanto a região permanecer no estado Desconhecida.',
  },
  {
    id: 'mk-locked',
    label: 'Região Bloqueada (Demo)',
    kind: 'locked',
    regionId: 'reg-south',
    xPct: 51,
    yPct: 78,
    description: 'Acesso restrito demonstrativo aguardando condição de desbloqueio.',
  },
];

const INITIAL_LEGEND: LegendConfigItem[] = [
  { id: 'leg-kim', label: 'Kim — Posição atual', kind: 'kim', visible: true },
  { id: 'leg-obj', label: 'Objetivo principal', kind: 'objective', visible: true },
  { id: 'leg-poi', label: 'Ponto de interesse', kind: 'poi', visible: true },
  { id: 'leg-imp', label: 'Área importante', kind: 'important', visible: true },
  { id: 'leg-lock', label: 'Região bloqueada', kind: 'locked', visible: true },
  { id: 'leg-exp', label: 'Região explorada', kind: 'explored', visible: true },
  { id: 'leg-unk', label: 'Região desconhecida', kind: 'unknown', visible: true },
];

const WORLD_MAP_ASSETS = [
  { name: 'map_main_frame.png', dims: '40×40 px', slice: '10, 10, 10, 10', usage: 'Moldura principal do artefacto cartográfico' },
  { name: 'map_canvas_placeholder_bg.png', dims: '64×64 px', slice: 'Wrap: Repeat', usage: 'Base cartográfica neutra substituível' },
  { name: 'map_compass_rose_base.png', dims: '40×40 px', slice: 'Simple', usage: 'Rosa dos ventos ancestral em Ouro e Marfim' },
  { name: 'map_dir_btn_normal / active / disabled.png', dims: '20×20 px', slice: '4, 4, 4, 4', usage: 'Botões direcionais N/S/E/O (3 estados)' },
  { name: 'map_marker_kim.png', dims: '16×16 px', slice: 'Simple', usage: 'Marcador exclusivo de Kim (Champanhe/Marfim)' },
  { name: 'map_marker_objective / poi / important / locked.png', dims: '16×16 px', slice: 'Simple', usage: 'Marcadores configuráveis de mapa' },
  { name: 'map_region_explored / discovered_frame.png', dims: '24×24 px', slice: '5, 5, 5, 5', usage: 'Molduras de estados Explorada e Descoberta' },
  { name: 'map_region_unknown_veil.png', dims: '24×24 px', slice: '4, 4, 4, 4', usage: 'Véu escurecido de região Desconhecida' },
  { name: 'map_info_panel_bg.png & map_legend_bg.png', dims: '32×32 / 24×24', slice: '8.. / 6..', usage: 'Painel informativo e Legenda configurável' },
];

const PAN_LIMIT_X = 28;
const PAN_LIMIT_Y = 26;
const PAN_STEP = 14;

export const WorldMapProposal: React.FC<{
  showGrid?: boolean;
  showVeins?: boolean;
}> = ({ showGrid = false, showVeins = true }) => {
  const [regions, setRegions] = useState<MapRegionDemo[]>(INITIAL_REGIONS);
  const [selectedRegionId, setSelectedRegionId] = useState<string>('reg-central');
  const [selectedMarkerId, setSelectedMarkerId] = useState<string | null>(null);
  const [kimPos, setKimPos] = useState<{ xPct: number; yPct: number }>({ xPct: 52, yPct: 50 });

  // Pan offsets relative to centered cartography (-PAN_LIMIT .. +PAN_LIMIT %)
  const [panX, setPanX] = useState<number>(0);
  const [panY, setPanY] = useState<number>(0);
  const [activeDir, setActiveDir] = useState<CompassDirection | null>(null);
  const [keyboardEnabled, setKeyboardEnabled] = useState<boolean>(true);

  // Replaceable background & legend config
  const [showLegend, setShowLegend] = useState<boolean>(true);
  const [legendItems, setLegendItems] = useState<LegendConfigItem[]>(INITIAL_LEGEND);
  const [customMapMode, setCustomMapMode] = useState<'neutral' | 'slot_preview'>('neutral');
  const [viewportRes, setViewportRes] = useState<MapResolution>('1920x1080');
  const [showSafeMargins, setShowSafeMargins] = useState<boolean>(false);
  const [activeTab, setActiveTab] = useState<WorldMapTab>('estados');

  const isUltrawide = viewportRes === '2560x1080' || viewportRes === '3440x1440';

  const canNorth = panY < PAN_LIMIT_Y;
  const canSouth = panY > -PAN_LIMIT_Y;
  const canWest = panX < PAN_LIMIT_X;
  const canEast = panX > -PAN_LIMIT_X;

  const panMap = useCallback(
    (dir: CompassDirection) => {
      setActiveDir(dir);
      if (dir === 'NORTH') setPanY((y) => Math.min(PAN_LIMIT_Y, y + PAN_STEP));
      if (dir === 'SOUTH') setPanY((y) => Math.max(-PAN_LIMIT_Y, y - PAN_STEP));
      if (dir === 'WEST') setPanX((x) => Math.min(PAN_LIMIT_X, x + PAN_STEP));
      if (dir === 'EAST') setPanX((x) => Math.max(-PAN_LIMIT_X, x - PAN_STEP));
    },
    []
  );

  // Clear pressed highlight after 240ms while preserving keyboard & click responsiveness
  useEffect(() => {
    if (!activeDir) return;
    const t = window.setTimeout(() => setActiveDir(null), 240);
    return () => window.clearTimeout(t);
  }, [activeDir]);

  // Keyboard navigation for map panning (never moves character)
  useEffect(() => {
    if (!keyboardEnabled) return;
    const onKeyDown = (e: KeyboardEvent) => {
      const target = e.target as HTMLElement | null;
      if (target && (target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || target.isContentEditable)) {
        return;
      }
      if (e.key === 'ArrowUp' || e.key === 'w' || e.key === 'W') {
        e.preventDefault();
        panMap('NORTH');
      } else if (e.key === 'ArrowDown' || e.key === 's' || e.key === 'S') {
        e.preventDefault();
        panMap('SOUTH');
      } else if (e.key === 'ArrowRight' || e.key === 'd' || e.key === 'D') {
        e.preventDefault();
        panMap('EAST');
      } else if (e.key === 'ArrowLeft' || e.key === 'a' || e.key === 'A') {
        e.preventDefault();
        panMap('WEST');
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [keyboardEnabled, panMap]);

  const centerOnKim = () => {
    const targetX = Math.max(-PAN_LIMIT_X, Math.min(PAN_LIMIT_X, Math.round((50 - kimPos.xPct) * 0.7)));
    const targetY = Math.max(-PAN_LIMIT_Y, Math.min(PAN_LIMIT_Y, Math.round((50 - kimPos.yPct) * 0.7)));
    setPanX(targetX);
    setPanY(targetY);
    setSelectedMarkerId('mk-kim');
  };

  const selectedRegion = regions.find((r) => r.id === selectedRegionId) ?? regions[0];
  const selectedMarker =
    selectedMarkerId === 'mk-kim'
      ? {
          id: 'mk-kim',
          label: 'Kim — Posição Atual',
          kind: 'kim' as MapMarkerKind,
          regionId: selectedRegion.id,
          xPct: kimPos.xPct,
          yPct: kimPos.yPct,
          description:
            'Marcador exclusivo da protagonista Kim, posicionado de forma independente da imagem cartográfica.',
        }
      : INITIAL_MARKERS.find((m) => m.id === selectedMarkerId) ?? null;

  const markerParentRegion = selectedMarker
    ? regions.find((r) => r.id === selectedMarker.regionId) ?? selectedRegion
    : selectedRegion;

  const isInfoUnknown =
    selectedMarkerId === 'mk-kim' ? false : markerParentRegion.state === 'UNKNOWN';

  const updateSelectedRegion = (patch: Partial<MapRegionDemo>) => {
    setRegions((prev) =>
      prev.map((r) => (r.id === selectedRegion.id ? { ...r, ...patch } : r))
    );
  };

  const moveKimToPreset = (xPct: number, yPct: number) => {
    setKimPos({ xPct, yPct });
    setSelectedMarkerId('mk-kim');
  };

  const toggleLegendRow = (id: string) => {
    setLegendItems((prev) =>
      prev.map((item) => (item.id === id ? { ...item, visible: !item.visible } : item))
    );
  };

  const stateBadge = (state: ExplorationState) => {
    if (state === 'EXPLORED') {
      return {
        label: 'EXPLORADA · EXPLORED',
        textClass: 'text-[#E8CD8A]',
        bgClass: 'bg-[#26211B] shadow-[inset_0_0_0_1px_#C99E4C]',
      };
    }
    if (state === 'DISCOVERED') {
      return {
        label: 'DESCOBERTA · DISCOVERED',
        textClass: 'text-[#7B9456]',
        bgClass: 'bg-[#1D1915] shadow-[inset_0_0_0_1px_#5B6E43]',
      };
    }
    return {
      label: 'DESCONHECIDA · UNKNOWN',
      textClass: 'text-[#A89B82]',
      bgClass: 'bg-[#110F0D] shadow-[inset_0_0_0_1px_#3E3429]',
    };
  };

  const renderDirButton = (
    dir: CompassDirection,
    shortLabel: string,
    fullLabel: string,
    enabled: boolean
  ) => {
    const isPressed = activeDir === dir && enabled;
    return (
      <button
        type="button"
        disabled={!enabled}
        onClick={() => panMap(dir)}
        aria-label={`Navegar mapa para ${fullLabel}`}
        title={enabled ? `Deslocar mapa para ${fullLabel}` : `Limite ${fullLabel} atingido`}
        className={`font-pixel px-2.5 py-1.5 text-[11px] min-w-[68px] min-h-[34px] flex items-center justify-center gap-1 whitespace-nowrap shrink-0 transition-colors cursor-pointer focus-visible:outline-2 focus-visible:outline-[#E8CD8A] ${
          !enabled
            ? 'bg-[#14110E] text-[#5E4B38] shadow-[inset_0_0_0_2px_#26211B,0_0_0_2px_#0A0807] cursor-not-allowed'
            : isPressed
            ? 'bg-[#E8CD8A] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#FFFFFF,inset_0_-2px_0_0_#7A5A32,0_0_0_2px_#0A0807]'
            : 'bg-[#26211B] text-[#F4EFE4] hover:bg-[#332C24] hover:text-[#E8CD8A] shadow-[inset_0_2px_0_0_#C99E4C,inset_0_-2px_0_0_#110F0D,0_0_0_2px_#0A0807]'
        }`}
      >
        <span>{shortLabel}</span>
        <span className="text-[9px] opacity-80">{fullLabel}</span>
      </button>
    );
  };

  const activeBadge = stateBadge(markerParentRegion.state);

  return (
    <div className="space-y-6">
      {/* Header Toolbar */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">04. World Map — Artefacto Cartográfico</h3>
          <p className="text-sm text-[#A89B82]">
            Arquitetura visual e funcional desacoplada da ilustração definitiva, com navegação N/S/E/O, marcador de Kim, estados de exploração e legenda.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() =>
              setCustomMapMode((m) => (m === 'neutral' ? 'slot_preview' : 'neutral'))
            }
            className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
              customMapMode === 'slot_preview'
                ? 'bg-[#C99E4C] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#F4EFE4,0_0_0_2px_#0A0807]'
                : 'bg-[#26211B] text-[#D6CCB8] hover:text-[#F4EFE4] shadow-[inset_0_0_0_2px_#5E4B38]'
            }`}
          >
            {customMapMode === 'neutral'
              ? 'Camada: Base Neutra'
              : 'Camada: Slot Arte Substituível'}
          </button>

          <button
            type="button"
            onClick={() => setShowLegend((v) => !v)}
            className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
              showLegend
                ? 'bg-[#26211B] text-[#E8CD8A] shadow-[inset_0_0_0_2px_#C99E4C]'
                : 'bg-[#1A1714] text-[#A89B82] shadow-[inset_0_0_0_2px_#3E3429]'
            }`}
          >
            {showLegend ? 'Legenda: Visível' : 'Legenda: Oculta'}
          </button>

          <PixelButton size="sm" variant="primary" onClick={centerOnKim}>
            Centrar em Kim
          </PixelButton>
        </div>
      </div>

      {/* Main World Map Viewport (Dominant Cartographic Artifact) */}
      <PixelPanel variant="ancestral" className="overflow-hidden">
        <div
          className={`relative w-full ${
            isUltrawide ? 'aspect-[21/9]' : 'aspect-[16/9]'
          } min-h-[540px] bg-[#110F0D] overflow-hidden select-none`}
        >
          {/* Outer Dark Obsidian + The Veins Backdrop */}
          {showVeins && <VeinsOverlay opacity={0.08} offsetX={12} offsetY={16} className="z-0" />}
          {showGrid && <div className="absolute inset-0 pixel-grid-overlay pointer-events-none z-30" />}

          {/* Safe Margin Overlay */}
          {showSafeMargins && (
            <div
              className="absolute inset-3 sm:inset-5 border border-dashed border-[#E8CD8A]/35 pointer-events-none z-30"
              aria-hidden="true"
            >
              <span className="absolute -top-0.5 right-2 bg-[#110F0D]/90 px-1.5 py-0.5 font-mono text-[10px] text-[#E8CD8A]">
                Área Segura · {viewportRes.replace('x', ' × ')} ({isUltrawide ? '21:9' : '16:9'})
              </span>
            </div>
          )}

          {/* Top Bar Inside Artifact: Title + Pan Coordinates */}
          <div className="relative z-20 flex flex-wrap items-center justify-between gap-3 px-4 sm:px-6 py-2.5 bg-[#14110E]/95 border-b-2 border-[#3E3429]">
            <div className="flex items-center gap-2.5">
              <PixelMapMarker kind="important" size={18} />
              <span className="font-pixel text-sm sm:text-base text-[#E8CD8A] tracking-wider">
                MAPA DO REINO — ARTEFACTO CARTOGRÁFICO
              </span>
            </div>
            <div className="flex items-center gap-3 text-[11px] font-mono tabular-nums text-[#A89B82]">
              <span>
                Deslocamento: X {panX > 0 ? `+${panX}` : panX}% · Y {panY > 0 ? `+${panY}` : panY}%
              </span>
              <span aria-hidden="true">·</span>
              <span>Teclado: {keyboardEnabled ? 'Setas / WASD ativo' : 'Desativado'}</span>
            </div>
          </div>

          {/* Central Cartographic Viewport + Docked Overlays */}
          <div className="relative h-[calc(100%-46px)] w-full overflow-hidden">
            {/* Pannable Virtual Cartographic Plane (150% width/height so N/S/E/W pans smoothly without stretching) */}
            <div
              className="absolute left-1/2 top-1/2 w-[155%] h-[155%] transition-transform duration-200 ease-out"
              style={{
                transform: `translate(calc(-50% + ${panX}%), calc(-50% + ${panY}%))`,
              }}
            >
              {/* Layer 1: Neutral Replaceable Cartographic Surface */}
              <div
                className="absolute inset-0 bg-[#14110E]"
                style={{
                  backgroundImage:
                    customMapMode === 'neutral'
                      ? 'linear-gradient(to right, rgba(94,75,56,0.16) 1px, transparent 1px), linear-gradient(to bottom, rgba(94,75,56,0.16) 1px, transparent 1px)'
                      : 'radial-gradient(circle at 52% 48%, rgba(122,90,50,0.20) 0%, rgba(91,110,67,0.10) 35%, rgba(20,17,14,0.96) 75%), linear-gradient(to right, rgba(201,158,76,0.14) 1px, transparent 1px), linear-gradient(to bottom, rgba(201,158,76,0.14) 1px, transparent 1px)',
                  backgroundSize: '64px 64px',
                }}
              />

              {/* Subtle Veins Texture over dark cartography (kept low so markers stay dominant) */}
              {showVeins && <VeinsOverlay opacity={0.055} offsetX={44} offsetY={28} className="z-[1]" />}

              {/* Ancient Cartographic Coordinate Axis Labels (Neutral A1-C3) */}
              <div className="absolute inset-8 border border-[#3E3429]/60 pointer-events-none z-[2]">
                <div className="absolute top-2 left-3 font-mono text-[10px] text-[#7A6E5B]">
                  {customMapMode === 'neutral'
                    ? 'ÁREA CARTOGRÁFICA NEUTRA · PRONTA PARA ILUSTRAÇÃO PIXEL ART'
                    : 'CAMADA SUBSTITUÍVEL (Cartography_Base Sprite / RawImage)'}
                </div>
                <div className="absolute bottom-2 right-3 font-mono text-[10px] text-[#7A6E5B]">
                  NO · NE · SO · SE (Camada de Fundo Independente)
                </div>
              </div>

              {/* Layer 2: Demonstrative Regions (EXPLORED / DISCOVERED / UNKNOWN) */}
              {regions.map((region) => {
                const isSelected = selectedRegionId === region.id && selectedMarkerId === null;
                const stateStyles =
                  region.state === 'EXPLORED'
                    ? 'bg-[#26211B]/55 border-2 border-[#C99E4C] hover:bg-[#332C24]/65'
                    : region.state === 'DISCOVERED'
                    ? 'bg-[#1D1915]/65 border-2 border-dashed border-[#7B9456] hover:bg-[#26211B]/70'
                    : 'bg-[#0A0807]/88 border-2 border-[#3E3429] hover:border-[#7A5A32]';

                return (
                  <button
                    key={region.id}
                    type="button"
                    onClick={() => {
                      setSelectedRegionId(region.id);
                      setSelectedMarkerId(null);
                    }}
                    style={{
                      left: `${region.xPct}%`,
                      top: `${region.yPct}%`,
                      width: `${region.wPct}%`,
                      height: `${region.hPct}%`,
                    }}
                    className={`absolute z-10 p-3 flex flex-col justify-between text-left transition-colors cursor-pointer focus-visible:outline-2 focus-visible:outline-[#E8CD8A] ${stateStyles} ${
                      isSelected ? 'ring-2 ring-[#F4EFE4]' : ''
                    }`}
                  >
                    <div className="flex items-start justify-between gap-2">
                      <span className="font-mono text-[10px] text-[#A89B82] tracking-wider">
                        {region.code}
                      </span>
                      <span
                        className={`font-pixel text-[10px] px-1.5 py-0.5 ${
                          region.state === 'EXPLORED'
                            ? 'bg-[#C99E4C] text-[#110F0D] font-bold'
                            : region.state === 'DISCOVERED'
                            ? 'bg-[#5B6E43] text-[#F4EFE4]'
                            : 'bg-[#1A1714] text-[#A89B82] border border-[#3E3429]'
                        }`}
                      >
                        {region.state === 'EXPLORED'
                          ? 'EXPLORADA'
                          : region.state === 'DISCOVERED'
                          ? 'DESCOBERTA'
                          : 'DESCONHECIDA'}
                      </span>
                    </div>

                    <div>
                      <div
                        className={`font-pixel text-xs sm:text-sm ${
                          region.state === 'UNKNOWN' ? 'text-[#7A6E5B]' : 'text-[#F4EFE4]'
                        }`}
                      >
                        {region.state === 'UNKNOWN' ? 'Área Não Revelada' : region.name}
                      </div>
                      {region.state === 'UNKNOWN' && (
                        <div className="text-[10px] text-[#7A6E5B] mt-0.5">
                          Informação oculta até exploração
                        </div>
                      )}
                    </div>
                  </button>
                );
              })}

              {/* Layer 3: Configurable Markers (Hidden if parent region is UNKNOWN) */}
              {INITIAL_MARKERS.map((marker) => {
                const parent = regions.find((r) => r.id === marker.regionId);
                if (parent && parent.state === 'UNKNOWN') {
                  return null;
                }
                const isSelected = selectedMarkerId === marker.id;
                return (
                  <button
                    key={marker.id}
                    type="button"
                    onClick={(e) => {
                      e.stopPropagation();
                      setSelectedRegionId(marker.regionId);
                      setSelectedMarkerId(marker.id);
                    }}
                    style={{ left: `${marker.xPct}%`, top: `${marker.yPct}%` }}
                    aria-label={marker.label}
                    className={`absolute -translate-x-1/2 -translate-y-1/2 z-20 flex flex-col items-center gap-1 p-1 cursor-pointer transition-transform duration-150 hover:scale-110 focus-visible:outline-2 focus-visible:outline-[#E8CD8A] ${
                      isSelected ? 'scale-110' : ''
                    }`}
                  >
                    <span
                      className={`p-1 bg-[#110F0D]/90 ${
                        isSelected
                          ? 'shadow-[0_0_0_2px_#F4EFE4,0_2px_0_0_#0A0807]'
                          : 'shadow-[0_0_0_1px_#7A5A32,0_2px_0_0_#0A0807]'
                      }`}
                    >
                      <PixelMapMarker kind={marker.kind} size={22} />
                    </span>
                    <span className="font-pixel text-[10px] bg-[#110F0D]/90 text-[#D6CCB8] px-1.5 py-0.5 border border-[#3E3429] whitespace-nowrap">
                      {marker.label}
                    </span>
                  </button>
                );
              })}

              {/* Layer 4: Exclusive Kim Current Position Marker (Independent, Champagne/Ivory Highlight) */}
              <button
                type="button"
                onClick={(e) => {
                  e.stopPropagation();
                  setSelectedMarkerId('mk-kim');
                }}
                style={{ left: `${kimPos.xPct}%`, top: `${kimPos.yPct}%` }}
                aria-label="Kim — Posição Atual"
                className="absolute -translate-x-1/2 -translate-y-1/2 z-30 flex flex-col items-center gap-1 cursor-pointer transition-transform duration-150 hover:scale-110 focus-visible:outline-2 focus-visible:outline-[#F4EFE4]"
              >
                <span
                  className={`p-1.5 bg-[#1A1714] shadow-[0_0_0_2px_#E8CD8A,0_0_0_4px_#0A0807] ${
                    selectedMarkerId === 'mk-kim' ? 'ring-2 ring-[#F4EFE4]' : ''
                  }`}
                >
                  <PixelMapMarker kind="kim" size={28} />
                </span>
                <span className="font-pixel text-[11px] bg-[#C99E4C] text-[#110F0D] font-bold px-2 py-0.5 shadow-[0_0_0_2px_#0A0807] whitespace-nowrap">
                  KIM · POSIÇÃO ATUAL
                </span>
              </button>
            </div>

            {/* Overlay Top-Left: Configurable Legend (Map Legend) */}
            {showLegend && (
              <div className="absolute top-3 left-3 z-20 w-[224px] bg-[#14110E]/95 shadow-[inset_0_2px_0_0_#7A5A32,inset_0_0_0_2px_#5E4B38,0_4px_0_0_#0A0807] p-3">
                {showVeins && <VeinsOverlay opacity={0.07} offsetX={8} offsetY={12} className="z-0" />}
                <div className="relative z-10 space-y-2">
                  <div className="flex items-center justify-between border-b border-[#3E3429] pb-1.5">
                    <span className="font-pixel text-xs text-[#E8CD8A] tracking-wider">LEGENDA</span>
                    <button
                      type="button"
                      onClick={() => setShowLegend(false)}
                      className="font-mono text-[10px] text-[#A89B82] hover:text-[#F4EFE4] cursor-pointer"
                    >
                      Ocultar
                    </button>
                  </div>
                  <div className="space-y-1.5">
                    {legendItems
                      .filter((i) => i.visible)
                      .map((item) => (
                        <div key={item.id} className="flex items-center gap-2 text-[11px] text-[#D6CCB8]">
                          {item.kind === 'explored' ? (
                            <span className="w-4 h-4 shrink-0 bg-[#26211B] border-2 border-[#C99E4C]" />
                          ) : item.kind === 'unknown' ? (
                            <span className="w-4 h-4 shrink-0 bg-[#0A0807] border-2 border-[#3E3429]" />
                          ) : (
                            <PixelMapMarker kind={item.kind} size={16} />
                          )}
                          <span className="truncate">{item.label}</span>
                        </div>
                      ))}
                  </div>
                </div>
              </div>
            )}

            {/* Overlay Bottom-Left: Ancestral Compass Rose + 4 Mandatory Directional Buttons */}
            <div
              className="absolute bottom-3 left-3 z-20 bg-[#14110E]/95 shadow-[inset_0_2px_0_0_#C99E4C,inset_0_0_0_2px_#5E4B38,0_4px_0_0_#0A0807] p-3"
              aria-label="Navegação Direcional do Mapa"
            >
              {showVeins && <VeinsOverlay opacity={0.07} offsetX={16} offsetY={20} className="z-0" />}
              <div className="relative z-10 flex flex-col items-center gap-1.5">
                {renderDirButton('NORTH', 'N', 'NORTE', canNorth)}

                <div className="flex items-center gap-1.5">
                  {renderDirButton('WEST', 'O', 'OESTE', canWest)}

                  <button
                    type="button"
                    onClick={centerOnKim}
                    title="Centrar mapa na posição atual de Kim"
                    className="p-1 bg-[#110F0D] shadow-[inset_0_0_0_2px_#7A5A32] hover:shadow-[inset_0_0_0_2px_#E8CD8A] cursor-pointer"
                  >
                    <PixelCompassRose size={52} />
                  </button>

                  {renderDirButton('EAST', 'E', 'ESTE', canEast)}
                </div>

                {renderDirButton('SOUTH', 'S', 'SUL', canSouth)}

                <div className="text-[9px] font-mono text-[#A89B82] pt-0.5 text-center">
                  Deslocamento do mapa (não move Kim)
                </div>
              </div>
            </div>

            {/* Overlay Top-Right / Docked: Compact Region & Marker Info Panel */}
            <div className="absolute top-3 right-3 z-20 w-[250px] sm:w-[278px] bg-[#14110E]/95 shadow-[inset_0_2px_0_0_#C99E4C,inset_0_0_0_2px_#7A5A32,0_4px_0_0_#0A0807] p-3.5">
              {showVeins && <VeinsOverlay opacity={0.08} offsetX={30} offsetY={12} className="z-0" />}
              <span className="absolute top-0 left-0 pointer-events-none">
                <PixelCornerOrnament corner="tl" size={12} />
              </span>
              <span className="absolute top-0 right-0 pointer-events-none">
                <PixelCornerOrnament corner="tr" size={12} />
              </span>
              <span className="absolute bottom-0 left-0 pointer-events-none">
                <PixelCornerOrnament corner="bl" size={12} />
              </span>
              <span className="absolute bottom-0 right-0 pointer-events-none">
                <PixelCornerOrnament corner="br" size={12} />
              </span>

              <div className="relative z-10 space-y-2.5">
                <div className="flex items-start gap-2.5">
                  <div className="w-10 h-10 bg-[#110F0D] shadow-[inset_0_0_0_2px_#7A5A32] flex items-center justify-center shrink-0">
                    <PixelMapMarker
                      kind={
                        isInfoUnknown
                          ? 'locked'
                          : selectedMarker
                          ? selectedMarker.kind
                          : selectedRegion.iconKind
                      }
                      size={24}
                    />
                  </div>
                  <div className="min-w-0 flex-1 space-y-1">
                    <div className="font-pixel text-sm text-[#F4EFE4] leading-snug">
                      {isInfoUnknown
                        ? 'Região Desconhecida'
                        : selectedMarker
                        ? selectedMarker.label
                        : selectedRegion.name}
                    </div>
                    <div
                      className={`inline-block font-pixel text-[10px] px-1.5 py-0.5 ${
                        selectedMarkerId === 'mk-kim'
                          ? 'bg-[#C99E4C] text-[#110F0D] font-bold'
                          : `${activeBadge.bgClass} ${activeBadge.textClass}`
                      }`}
                    >
                      {selectedMarkerId === 'mk-kim'
                        ? 'LOCALIZAÇÃO ATUAL · KIM'
                        : activeBadge.label}
                    </div>
                  </div>
                </div>

                <PixelDivider />

                <p className="text-xs text-[#D6CCB8] leading-relaxed">
                  {isInfoUnknown
                    ? 'Informação ainda não revelada. A exploração desta zona é necessária para desbloquear dados e marcadores.'
                    : selectedMarker
                    ? selectedMarker.description
                    : selectedRegion.description}
                </p>

                <div className="pt-1 flex items-center justify-between text-[10px] font-mono text-[#A89B82] border-t border-[#26211B]">
                  <span>
                    {selectedMarkerId === 'mk-kim'
                      ? `Coord. Kim: ${kimPos.xPct}%, ${kimPos.yPct}%`
                      : `Setor: ${markerParentRegion.code}`}
                  </span>
                  <span>Dados demonstrativos</span>
                </div>
              </div>
            </div>
          </div>
        </div>
      </PixelPanel>

      {/* Interactive Configuration & Prototype Testing Bar */}
      <PixelPanel
        variant="royal"
        veins={showVeins}
        veinsOpacity={0.07}
        veinsOffset={[24, 18]}
        className="p-5 bg-[#161310]"
      >
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5">
          {/* Left: Region State & Editable Info Demo */}
          <div className="lg:col-span-6 space-y-3">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <span className="font-pixel text-xs text-[#E8CD8A]">
                Testar Estado & Dados de: {selectedRegion.code}
              </span>
              <div className="flex flex-wrap gap-1">
                {(['EXPLORED', 'DISCOVERED', 'UNKNOWN'] as ExplorationState[]).map((st) => (
                  <button
                    key={st}
                    type="button"
                    onClick={() => updateSelectedRegion({ state: st })}
                    className={`font-pixel px-2 py-1 text-[11px] cursor-pointer ${
                      selectedRegion.state === st
                        ? 'bg-[#C99E4C] text-[#110F0D] font-bold'
                        : 'bg-[#26211B] text-[#D6CCB8] shadow-[inset_0_0_0_1px_#5E4B38]'
                    }`}
                  >
                    {st === 'EXPLORED'
                      ? 'Explorada'
                      : st === 'DISCOVERED'
                      ? 'Descoberta'
                      : 'Desconhecida'}
                  </button>
                ))}
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
              <div>
                <label htmlFor="map-region-name" className="block text-[11px] text-[#A89B82] mb-1">
                  Nome demonstrativo (editável)
                </label>
                <input
                  id="map-region-name"
                  type="text"
                  value={selectedRegion.name}
                  onChange={(e) => updateSelectedRegion({ name: e.target.value })}
                  className="w-full bg-[#110F0D] text-[#F4EFE4] px-2.5 py-1.5 text-xs shadow-[inset_0_0_0_2px_#5E4B38] focus:shadow-[inset_0_0_0_2px_#C99E4C] focus:outline-none"
                />
              </div>
              <div>
                <label htmlFor="map-region-desc" className="block text-[11px] text-[#A89B82] mb-1">
                  Descrição curta (editável)
                </label>
                <input
                  id="map-region-desc"
                  type="text"
                  value={selectedRegion.description}
                  onChange={(e) => updateSelectedRegion({ description: e.target.value })}
                  className="w-full bg-[#110F0D] text-[#F4EFE4] px-2.5 py-1.5 text-xs shadow-[inset_0_0_0_2px_#5E4B38] focus:shadow-[inset_0_0_0_2px_#C99E4C] focus:outline-none"
                />
              </div>
            </div>
          </div>

          {/* Right: Reposition Kim + Resolution & Keyboard Toggles */}
          <div className="lg:col-span-6 space-y-3 lg:border-l-2 lg:border-[#26211B] lg:pl-5">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <span className="font-pixel text-xs text-[#E8CD8A]">
                Reposicionar Marcador de Kim (Independente do Fundo)
              </span>
              <div className="flex flex-wrap gap-1.5">
                {[
                  { label: 'Centro', x: 52, y: 50 },
                  { label: 'Norte', x: 50, y: 24 },
                  { label: 'Este', x: 75, y: 49 },
                  { label: 'Sul', x: 48, y: 74 },
                ].map((pos) => (
                  <button
                    key={pos.label}
                    type="button"
                    onClick={() => moveKimToPreset(pos.x, pos.y)}
                    className="font-pixel px-2.5 py-1 text-[11px] bg-[#26211B] text-[#F4EFE4] hover:bg-[#332C24] shadow-[inset_0_0_0_1px_#7A5A32] cursor-pointer"
                  >
                    {pos.label}
                  </button>
                ))}
              </div>
            </div>

            <div className="flex flex-wrap items-center justify-between gap-3 pt-1">
              <div className="flex flex-wrap items-center gap-1.5">
                {(['1920x1080', '2560x1080', '3440x1440'] as MapResolution[]).map((res) => (
                  <button
                    key={res}
                    type="button"
                    onClick={() => setViewportRes(res)}
                    className={`font-mono px-2.5 py-1.5 text-xs cursor-pointer ${
                      viewportRes === res
                        ? 'bg-[#C99E4C] text-[#110F0D] font-bold'
                        : 'bg-[#26211B] text-[#D6CCB8] shadow-[inset_0_0_0_1px_#5E4B38]'
                    }`}
                  >
                    {res === '1920x1080'
                      ? '1920×1080 (16:9)'
                      : res === '2560x1080'
                      ? '2560×1080 (21:9)'
                      : '3440×1440 (21:9)'}
                  </button>
                ))}
              </div>

              <div className="flex flex-wrap items-center gap-3 text-xs text-[#D6CCB8]">
                <label className="inline-flex items-center gap-1.5 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={keyboardEnabled}
                    onChange={(e) => setKeyboardEnabled(e.target.checked)}
                    className="accent-[#C99E4C]"
                  />
                  <span>Teclado (Setas/WASD)</span>
                </label>
                <label className="inline-flex items-center gap-1.5 cursor-pointer">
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

            {/* Configurable Legend Toggles */}
            <div className="flex flex-wrap items-center gap-x-3 gap-y-1 pt-1 border-t border-[#26211B] text-[11px] text-[#A89B82]">
              <span className="font-pixel text-[#E8CD8A]">Legenda configurável:</span>
              {legendItems.map((item) => (
                <label key={item.id} className="inline-flex items-center gap-1 cursor-pointer hover:text-[#F4EFE4]">
                  <input
                    type="checkbox"
                    checked={item.visible}
                    onChange={() => toggleLegendRow(item.id)}
                    className="accent-[#C99E4C]"
                  />
                  <span>{item.label.split(' — ')[0]}</span>
                </label>
              ))}
            </div>
          </div>
        </div>
      </PixelPanel>

      {/* Deliverables Breakdown */}
      <PixelPanel
        variant="ancestral"
        veins={showVeins}
        veinsOpacity={0.065}
        veinsOffset={[14, 30]}
        className="p-5 md:p-6"
      >
        <div className="flex flex-wrap items-center justify-between gap-4 pb-4">
          <div>
            <h4 className="font-pixel text-lg text-[#F4EFE4]">Entregáveis do World Map</h4>
            <p className="text-xs text-[#A89B82]">
              Estados de exploração, controlos direcionais, adaptação 16:9 / 21:9, sprites PNG individuais e estrutura Unity 6.5.
            </p>
          </div>
          <div className="flex flex-wrap gap-1.5">
            {(
              [
                { id: 'estados', label: 'Estados & Navegação' },
                { id: 'responsividade', label: '16:9 & 21:9' },
                { id: 'recursos', label: 'Recursos PNG' },
                { id: 'unity', label: 'Integração Unity 6.5' },
              ] as { id: WorldMapTab; label: string }[]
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

        {activeTab === 'estados' && (
          <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#C99E4C] space-y-2">
              <div className="font-pixel text-xs text-[#E8CD8A]">EXPLORED — EXPLORADA</div>
              <p className="text-xs text-[#D6CCB8] leading-relaxed">
                Região visitada com moldura em Ouro Antigo, visibilidade total de marcadores e descrição desbloqueada no painel informativo.
              </p>
            </div>
            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#5B6E43] space-y-2">
              <div className="font-pixel text-xs text-[#7B9456]">DISCOVERED — DESCOBERTA</div>
              <p className="text-xs text-[#D6CCB8] leading-relaxed">
                Região conhecida no mapa com contorno tracejado em Verde-oliva/Areia, diferenciada das áreas já exploradas.
              </p>
            </div>
            <div className="bg-[#0A0807] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2">
              <div className="font-pixel text-xs text-[#A89B82]">UNKNOWN — DESCONHECIDA</div>
              <p className="text-xs text-[#A89B82] leading-relaxed">
                Região escurecida pelo véu cartográfico; oculta marcadores e omite detalhes não revelados no painel informativo.
              </p>
            </div>
          </div>
        )}

        {activeTab === 'responsividade' && (
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
            {[
              {
                title: '1920 × 1080 (16:9)',
                aspectClass: 'aspect-[16/9]',
                note: 'Área cartográfica central ampla com Rosa dos Ventos à esquerda, Legenda superior e Painel Informativo à direita.',
              },
              {
                title: '2560 × 1080 & 3440 × 1440 (21:9)',
                aspectClass: 'aspect-[21/9]',
                note: 'Em ultrawide, a janela revela mais área horizontal do mapa sem esticar a textura nem afastar os controlos das margens seguras.',
              },
            ].map((item) => (
              <div key={item.title} className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3">
                <div className="font-pixel text-sm text-[#E8CD8A]">{item.title}</div>
                <div className={`relative w-full ${item.aspectClass} bg-[#110F0D] overflow-hidden border border-[#5E4B38] p-2`}>
                  {showVeins && <VeinsOverlay opacity={0.09} offsetX={8} offsetY={8} />}
                  <div className="relative z-10 h-full border border-dashed border-[#E8CD8A]/30 flex flex-col justify-between p-2">
                    <div className="flex justify-between items-start">
                      <div className="bg-[#14110E] border border-[#5E4B38] px-1.5 py-0.5 font-pixel text-[8px] text-[#E8CD8A]">
                        LEGENDA
                      </div>
                      <div className="bg-[#14110E] border border-[#C99E4C] px-2 py-1 font-pixel text-[8px] text-[#F4EFE4]">
                        PAINEL INFO
                      </div>
                    </div>
                    <div className="self-center flex items-center gap-1.5 bg-[#110F0D]/90 border border-[#E8CD8A] px-2 py-0.5">
                      <PixelMapMarker kind="kim" size={12} />
                      <span className="font-pixel text-[8px] text-[#E8CD8A]">KIM</span>
                    </div>
                    <div className="flex items-end justify-between">
                      <div className="bg-[#14110E] border border-[#C99E4C] px-1.5 py-0.5 font-pixel text-[8px] text-[#F4EFE4]">
                        N / S / E / O
                      </div>
                      <span className="font-mono text-[8px] text-[#A89B82]">Cartografia 1:1</span>
                    </div>
                  </div>
                </div>
                <p className="text-xs text-[#A89B82]">{item.note}</p>
              </div>
            ))}
          </div>
        )}

        {activeTab === 'recursos' && (
          <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] overflow-x-auto">
            <table className="w-full text-left text-xs border-collapse">
              <thead>
                <tr className="border-b-2 border-[#26211B] text-[#E8CD8A] font-pixel">
                  <th className="py-2 pr-4">Sprite PNG</th>
                  <th className="py-2 pr-4">Dimensões</th>
                  <th className="py-2 pr-4">9-Slice (L,B,R,T)</th>
                  <th className="py-2">Utilização uGUI</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#26211B] text-[#D6CCB8]">
                {WORLD_MAP_ASSETS.map((row) => (
                  <tr key={row.name}>
                    <td className="py-1.5 pr-4 font-mono text-[#F4EFE4]">{row.name}</td>
                    <td className="py-1.5 pr-4 font-mono tabular-nums">{row.dims}</td>
                    <td className="py-1.5 pr-4 font-mono tabular-nums text-[#C99E4C]">{row.slice}</td>
                    <td className="py-1.5">{row.usage}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {activeTab === 'unity' && (
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 text-xs text-[#D6CCB8]">
            <div className="lg:col-span-7 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5">
              <div className="font-pixel text-sm text-[#E8CD8A]">Organização dos Novos Ficheiros</div>
              <pre className="font-mono text-[11px] text-[#F4EFE4] bg-[#110F0D] p-3 overflow-x-auto leading-relaxed">
{`Assets/MolimoByLulucaGameDev/
├── Art/UI/WorldMap/
│   ├── map_main_frame.png                 (40×40 · 9-slice 10,10,10,10)
│   ├── map_canvas_placeholder_bg.png      (64×64 · Repeat)
│   ├── map_compass_rose_base.png          (40×40 · Simple)
│   ├── map_dir_btn_normal/active/disabled (20×20 · 9-slice 4,4,4,4)
│   ├── map_marker_kim / objective / poi / important / locked.png (16×16)
│   ├── map_region_explored / discovered / unknown_veil.png (24×24)
│   └── map_info_panel_bg.png & map_legend_bg.png
├── Scripts/WorldMap/
│   ├── MolimoWorldMapModels.cs
│   ├── MolimoWorldMapController.cs
│   ├── MolimoWorldMapInfoPanel.cs
│   └── MolimoWorldMapLegendView.cs
└── Documentation/WORLD_MAP_INTEGRATION.md`}
              </pre>
            </div>

            <div className="lg:col-span-5 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5 leading-relaxed">
              <div className="font-pixel text-sm text-[#E8CD8A]">Orientações para Unity 6.5</div>
              <ul className="list-disc pl-4 space-y-1.5">
                <li>
                  <strong>Protótipo Web Interativo:</strong> este ecrã valida a arquitetura visual, navegação N/S/E/O, marcador de Kim e estados sem ligação ao motor Unity nem criação de prefabs/cenas no Editor.
                </li>
                <li>
                  <strong>Ilustração Substituível:</strong> em Unity 6.5, passe o sprite definitivo para{' '}
                  <code className="font-mono text-[#F4EFE4]">MolimoWorldMapController.SetCartographyArtwork(Sprite)</code> sem reconstruir os marcadores nem os painéis.
                </li>
                <li>
                  <strong>Posição de Kim:</strong> atualize{' '}
                  <code className="font-mono text-[#E8CD8A]">SetKimNormalizedPosition(Vector2)</code> diretamente a partir dos dados de posição do mundo no jogo.
                </li>
              </ul>
            </div>
          </div>
        )}
      </PixelPanel>
    </div>
  );
};
