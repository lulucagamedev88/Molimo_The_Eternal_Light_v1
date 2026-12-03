import React, { useEffect, useRef, useState } from 'react';
import { PixelButton, PixelDivider, PixelPanel, PixelSlot } from './PixelFrame';
import {
  PixelAurumCoin,
  PixelCornerOrnament,
  PixelItemSprite,
  PixelKimDemoPortrait,
  PixelSpecialCrest,
} from './PixelSprites';
import { VeinsOverlay } from './VeinsOverlay';

type HudStateKey =
  | 'exploracao'
  | 'combate'
  | 'critico'
  | 'habilidade_disponivel'
  | 'stamina_baixa';

type AspectPreview = '16:9' | '16:10' | '21:9';
type SpecTab = 'componentes' | 'paleta' | 'dimensoes' | 'unity';

interface HudPreset {
  label: string;
  hp: number;
  stamina: number;
  defeats: number;
  condition: string;
  prompt: string;
  stance: string;
  elixirs: number;
}

const HUD_PRESETS: Record<HudStateKey, HudPreset> = {
  exploracao: {
    label: 'Exploração',
    hp: 100,
    stamina: 100,
    defeats: 3,
    condition: 'EXPLORAÇÃO',
    prompt: '[E] Examinar Altar da Luz Eterna',
    stance: 'Equilibrada',
    elixirs: 4,
  },
  combate: {
    label: 'Em Combate',
    hp: 85,
    stamina: 70,
    defeats: 6,
    condition: 'EM COMBATE',
    prompt: '[Botão Direito] Aparar Golpe Ancestral',
    stance: 'Guarda Ativa',
    elixirs: 3,
  },
  critico: {
    label: 'Vida Crítica',
    hp: 20,
    stamina: 55,
    defeats: 6,
    condition: 'VIDA CRÍTICA',
    prompt: '[Q] Consumir Seiva Real (Urgente)',
    stance: 'Postura Defensiva',
    elixirs: 1,
  },
  habilidade_disponivel: {
    label: 'Habilidade Disponível',
    hp: 85,
    stamina: 80,
    defeats: 10,
    condition: 'HABILIDADE PRONTA',
    prompt: '[R] Libertar Luz da Guardiã',
    stance: 'Aura Real',
    elixirs: 3,
  },
  stamina_baixa: {
    label: 'Stamina Baixa',
    hp: 75,
    stamina: 15,
    defeats: 6,
    condition: 'STAMINA BAIXA',
    prompt: 'Aguardar recuperação de resistência',
    stance: 'Fôlego Reduzido',
    elixirs: 2,
  },
};

const HUD_PALETTE_SWATCHES = [
  { name: 'Vermelho Rubi Escuro', hex: '#7C2424', role: 'Barra de Vida (Base)' },
  { name: 'Realce Rubi', hex: '#A83B3B', role: 'Chanfro Superior da Vida' },
  { name: 'Sombra Rubi / Rasto', hex: '#4A1212', role: 'Sombra e Rasto de Dano' },
  { name: 'Verde-Oliva Musgo', hex: '#5B6E43', role: 'Barra de Stamina (Base)' },
  { name: 'Salva Real', hex: '#7B9456', role: 'Realce da Stamina' },
  { name: 'Ouro Champanhe', hex: '#E8CD8A', role: 'Carga Especial & Destaques' },
  { name: 'Branco Marfim', hex: '#F4EFE4', role: 'Números, Molduras & Pronta' },
  { name: 'Ouro Antigo', hex: '#C99E4C', role: 'Moldura do Retrato & Barras' },
  { name: 'Bronze Profundo', hex: '#7A5A32', role: 'Sub-molduras & Divisores' },
  { name: 'Obsidiana / Basalto', hex: '#110F0D', role: 'Fundos Escuros do HUD' },
];

const HUD_DIMENSIONS = [
  { element: 'Painel Base HUD (StatusPanel)', nativePx: '122 × 46 px', scaledPx: '488 × 184 px (4×)', asset: 'panel_royal_bg.png' },
  { element: 'Moldura Retrato Kim', nativePx: '28 × 28 px', scaledPx: '112 × 112 px (4×)', asset: 'hud_kim_portrait_frame.png' },
  { element: 'Retrato Demo Kim', nativePx: '24 × 24 px', scaledPx: '96 × 96 px (4×)', asset: 'hud_kim_portrait_demo.png' },
  { element: 'Barra de Vida (Rubi + Rasto)', nativePx: '72 × 6 px', scaledPx: '288 × 24 px (4×)', asset: 'hud_health_fill_ruby.png + trail' },
  { element: 'Barra de Stamina (Oliva)', nativePx: '72 × 4 px', scaledPx: '288 × 16 px (4×)', asset: 'bar_fill_olive.png' },
  { element: 'Barra Carga Especial (Moldura)', nativePx: '72 × 5 px', scaledPx: '288 × 20 px (4×)', asset: 'hud_special_frame.png' },
  { element: 'Preenchimento Especial (Champanhe)', nativePx: '8 × 6 px (tiled)', scaledPx: '276 × 12 px (4×)', asset: 'hud_special_fill_champagne.png' },
  { element: 'Emblema Especial Disponível', nativePx: '16 × 16 px', scaledPx: '20 × 20 px', asset: 'hud_special_ready_crest.png' },
];

export const HudProposal: React.FC<{ showGrid?: boolean; showVeins?: boolean }> = ({
  showGrid = false,
  showVeins = true,
}) => {
  const maxHp = 100;
  const maxStamina = 100;

  const [presetKey, setPresetKey] = useState<HudStateKey>('combate');
  const [hp, setHp] = useState<number>(85);
  const [trailHp, setTrailHp] = useState<number>(85);
  const [stamina, setStamina] = useState<number>(70);
  const [defeats, setDefeats] = useState<number>(6);
  const [requiredDefeats, setRequiredDefeats] = useState<number>(10);
  const [criticalThreshold, setCriticalThreshold] = useState<number>(25);

  const [showNumbers, setShowNumbers] = useState<boolean>(true);
  const [autoRecoverStamina, setAutoRecoverStamina] = useState<boolean>(true);
  const [aspect, setAspect] = useState<AspectPreview>('16:9');
  const [showSafeMargins, setShowSafeMargins] = useState<boolean>(true);
  const [activeWeapon, setActiveWeapon] = useState<'aurora' | 'solsticio'>('aurora');
  const [specTab, setSpecTab] = useState<SpecTab>('componentes');
  const [imgError, setImgError] = useState<boolean>(false);

  const [readyFlourish, setReadyFlourish] = useState<boolean>(false);
  const [actionFeedback, setActionFeedback] = useState<string>(
    'Estado padrão ativo: Em Combate · Carga Especial sobe apenas por inimigos derrotados.'
  );

  const trailTimerRef = useRef<number | null>(null);
  const prevSpecialReadyRef = useRef<boolean>(false);

  const isCriticalHp = (hp / maxHp) * 100 <= criticalThreshold;
  const isLowStamina = (stamina / maxStamina) * 100 <= 25;
  const isSpecialReady = defeats >= requiredDefeats;

  // Trigger brief royal Champagne/Ivory highlight flourish when Special becomes ready
  useEffect(() => {
    if (!prevSpecialReadyRef.current && isSpecialReady) {
      setReadyFlourish(true);
      const t = window.setTimeout(() => setReadyFlourish(false), 900);
      prevSpecialReadyRef.current = true;
      return () => window.clearTimeout(t);
    }
    prevSpecialReadyRef.current = isSpecialReady;
  }, [isSpecialReady]);

  // Animated trailing damage indicator on Health Bar
  useEffect(() => {
    if (hp >= trailHp) {
      setTrailHp(hp);
      return;
    }
    if (trailTimerRef.current) window.clearTimeout(trailTimerRef.current);
    trailTimerRef.current = window.setTimeout(() => {
      setTrailHp(hp);
    }, 380);
    return () => {
      if (trailTimerRef.current) window.clearTimeout(trailTimerRef.current);
    };
  }, [hp, trailHp]);

  // Progressive stamina recovery when enabled
  useEffect(() => {
    if (!autoRecoverStamina || stamina >= maxStamina) return;
    const interval = window.setInterval(() => {
      setStamina((prev) => Math.min(maxStamina, prev + 2));
    }, 650);
    return () => window.clearInterval(interval);
  }, [autoRecoverStamina, stamina]);

  const applyPreset = (key: HudStateKey) => {
    const p = HUD_PRESETS[key];
    setPresetKey(key);
    setHp(p.hp);
    setTrailHp(p.hp);
    setStamina(p.stamina);
    setDefeats(key === 'habilidade_disponivel' ? requiredDefeats : Math.min(p.defeats, requiredDefeats));
    setActionFeedback(`Estado visual aplicado: ${p.label}.`);
  };

  const handleSimulateDamage = () => {
    setHp((prev) => Math.max(0, prev - 15));
    setActionFeedback('Dano recebido (-15 Vida). A Carga Especial não aumentou (apenas derrotas aumentam).');
  };

  const handleHeal = () => {
    setHp((prev) => Math.min(maxHp, prev + 20));
    setActionFeedback('Vida recuperada (+20 Vida).');
  };

  const handleConsumeStamina = () => {
    setStamina((prev) => Math.max(0, prev - 25));
    setActionFeedback('Stamina consumida (-25). Recuperação progressiva ativa se habilitada.');
  };

  const handleRecoverStamina = () => {
    setStamina((prev) => Math.min(maxStamina, prev + 30));
    setActionFeedback('Stamina recuperada (+30).');
  };

  const handleEnemyDefeated = () => {
    if (defeats >= requiredDefeats) {
      setActionFeedback('Carga Especial já está DISPONÍVEL no máximo.');
      return;
    }
    const next = Math.min(requiredDefeats, defeats + 1);
    setDefeats(next);
    setActionFeedback(
      next >= requiredDefeats
        ? `Inimigo derrotado (${next}/${requiredDefeats})! Habilidade Especial DISPONÍVEL.`
        : `Inimigo derrotado confirmado (+1). Carga Especial: ${next} / ${requiredDefeats}.`
    );
  };

  const handleCompleteCharge = () => {
    setDefeats(requiredDefeats);
    setActionFeedback(`Carga Especial completada (${requiredDefeats}/${requiredDefeats}) para demonstração.`);
  };

  const handleUseSpecialSkill = () => {
    if (!isSpecialReady) {
      setActionFeedback('Habilidade Especial indisponível — derrote mais inimigos para completar a carga.');
      return;
    }
    setDefeats(0);
    setActionFeedback('Habilidade Especial ativada! Carga reiniciada para 0 / ' + requiredDefeats + '.');
  };

  const handleLimitChange = (newLimit: number) => {
    const clamped = Math.max(5, Math.min(15, newLimit));
    setRequiredDefeats(clamped);
    setDefeats((prev) => Math.min(prev, clamped));
    setActionFeedback(`Limite de inimigos derrotados ajustado para ${clamped}.`);
  };

  const currentPreset = HUD_PRESETS[presetKey];
  const conditionBadge = isCriticalHp
    ? 'VIDA CRÍTICA'
    : isSpecialReady
    ? 'HABILIDADE PRONTA'
    : isLowStamina
    ? 'STAMINA BAIXA'
    : currentPreset.condition;

  const aspectClass =
    aspect === '21:9'
      ? 'aspect-[21/9]'
      : aspect === '16:10'
      ? 'aspect-[16/10]'
      : 'aspect-[16/9]';

  const hpSegments = 10;
  const hpFilled = Math.round((hp / maxHp) * hpSegments);
  const trailPct = Math.max(0, Math.min(100, (trailHp / maxHp) * 100));

  const stamSegments = 8;
  const stamFilled = Math.round((stamina / maxStamina) * stamSegments);

  const chargePct = Math.max(0, Math.min(100, (defeats / requiredDefeats) * 100));

  return (
    <div className="space-y-6">
      {/* Header & 5 Visual State Presets */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">01. HUD Oficial — MOLIMO: A Luz Eterna</h3>
          <p className="text-sm text-[#A89B82]">
            Composição horizontal no canto superior esquerdo: Retrato de Kim + Vida Rubi + Stamina Oliva + Carga Especial por derrotas.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-1.5">
          <span className="text-xs text-[#A89B82] mr-1">Estados Visuais (5):</span>
          {(Object.keys(HUD_PRESETS) as HudStateKey[]).map((key) => {
            const active = presetKey === key;
            return (
              <button
                key={key}
                type="button"
                onClick={() => applyPreset(key)}
                className={`font-pixel px-2.5 py-1.5 text-xs whitespace-nowrap shrink-0 transition-colors cursor-pointer ${
                  active
                    ? 'bg-[#C99E4C] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#F4EFE4,0_0_0_2px_#0A0807]'
                    : 'bg-[#26211B] text-[#D6CCB8] hover:text-[#F4EFE4] shadow-[inset_0_0_0_2px_#5E4B38]'
                }`}
              >
                {HUD_PRESETS[key].label}
              </button>
            );
          })}
        </div>
      </div>

      {/* Main Game Viewport Preview (1920x1080 / 16:10 / 21:9) */}
      <PixelPanel variant="ancestral" className="overflow-hidden">
        <div className={`relative w-full ${aspectClass} min-h-[430px] bg-[#1A1714] overflow-hidden select-none`}>
          {/* Top-down 2D Pixel Art Ruins Backdrop */}
          {!imgError ? (
            <img
              src="/src/assets/images/molimo_ruins_backdrop_1795934542682.jpg"
              alt="Cenário 2D Top-down de Molimo em pixel art"
              referrerPolicy="no-referrer"
              onError={() => setImgError(true)}
              className="absolute inset-0 w-full h-full object-cover pixel-art opacity-85"
            />
          ) : (
            <div className="absolute inset-0 bg-[#1D1914] flex items-center justify-center">
              <span className="font-pixel text-sm text-[#A89B82]">Cenário: Santuário Exterior de Solis</span>
            </div>
          )}

          {/* Atmospheric dark scrim for combat legibility */}
          <div
            className="absolute inset-0 pointer-events-none"
            style={{
              background:
                'radial-gradient(circle at center, rgba(17,15,13,0.10) 40%, rgba(17,15,13,0.72) 100%)',
            }}
          />

          {showGrid && <div className="absolute inset-0 pixel-grid-overlay pointer-events-none z-20" />}

          {/* Safe Area Margins Guide (1920x1080 safe zone) */}
          {showSafeMargins && (
            <div
              className="absolute inset-3 sm:inset-4 border border-dashed border-[#E8CD8A]/25 pointer-events-none z-20"
              aria-hidden="true"
            >
              <span className="absolute -top-0.5 right-2 bg-[#110F0D]/80 px-1.5 py-0.5 font-mono text-[9px] text-[#E8CD8A]/80">
                Margem Segura · {aspect === '16:9' ? '1920×1080 (16:9)' : aspect}
              </span>
            </div>
          )}

          {/* TOP-LEFT OFFICIAL HUD MODULE */}
          <div className="absolute top-4 left-4 md:top-6 md:left-6 z-10 w-[332px] sm:w-[392px]">
            <PixelPanel
              variant="royal"
              veins={showVeins}
              veinsOpacity={0.085}
              veinsOffset={[12, 8]}
              className="p-3 sm:p-3.5 bg-[#14110E]/95"
            >
              <div className="flex items-start gap-3 sm:gap-3.5">
                {/* A. CHARACTER PORTRAIT — KIM (Square, Left of Bars) */}
                <div className="flex flex-col items-center gap-1.5 shrink-0">
                  <div
                    className={`relative w-[82px] h-[82px] sm:w-[88px] sm:h-[88px] bg-[#110F0D] flex items-center justify-center transition-colors duration-200 ${
                      isCriticalHp
                        ? 'shadow-[inset_0_0_0_2px_#A83B3B,0_0_0_2px_#0A0807]'
                        : 'shadow-[inset_0_0_0_2px_#C99E4C,0_0_0_2px_#0A0807]'
                    }`}
                  >
                    {/* Inner bronze filigree border */}
                    <div className="w-[72px] h-[72px] sm:w-[76px] sm:h-[76px] bg-[#161310] shadow-[inset_0_0_0_1px_#7A5A32] flex items-center justify-center overflow-hidden">
                      <PixelKimDemoPortrait size={72} critical={isCriticalHp} />
                    </div>
                    <span className="absolute top-0 left-0">
                      <PixelCornerOrnament corner="tl" size={10} />
                    </span>
                    <span className="absolute top-0 right-0">
                      <PixelCornerOrnament corner="tr" size={10} />
                    </span>
                    <span className="absolute bottom-0 left-0">
                      <PixelCornerOrnament corner="bl" size={10} />
                    </span>
                    <span className="absolute bottom-0 right-0">
                      <PixelCornerOrnament corner="br" size={10} />
                    </span>
                  </div>

                  <div className="text-center leading-none">
                    <div className="font-pixel text-[11px] text-[#F4EFE4] tracking-wider">KIM</div>
                    <div
                      className={`font-pixel text-[9px] tracking-wider mt-0.5 ${
                        isCriticalHp
                          ? 'text-[#E07A68]'
                          : isSpecialReady
                          ? 'text-[#F4EFE4]'
                          : isLowStamina
                          ? 'text-[#D6CCB8]'
                          : 'text-[#E8CD8A]'
                      }`}
                    >
                      {conditionBadge}
                    </div>
                  </div>
                </div>

                {/* B, C, D. BARS STACK TO THE RIGHT OF PORTRAIT */}
                <div className="flex-1 min-w-0 space-y-2">
                  {/* B. HEALTH BAR — VIDA (Dark Ruby Red, Primary Hierarchy) */}
                  <div className="space-y-1">
                    <div className="flex items-center justify-between gap-2 text-xs">
                      <div className="flex items-center gap-1.5">
                        <span className="font-pixel text-[#F4EFE4] tracking-wide">VIDA</span>
                        {isCriticalHp && (
                          <span className="font-pixel text-[10px] px-1 bg-[#7C2424] text-[#F4EFE4] border border-[#A83B3B]">
                            CRÍTICA
                          </span>
                        )}
                      </div>
                      {showNumbers && (
                        <span
                          className={`font-mono text-xs tabular-nums font-semibold ${
                            isCriticalHp ? 'text-[#E07A68]' : 'text-[#F4EFE4]'
                          }`}
                        >
                          {hp} / {maxHp}
                        </span>
                      )}
                    </div>

                    <div
                      className={`relative p-[2px] bg-[#0A0807] ${
                        isCriticalHp
                          ? 'shadow-[inset_0_0_0_2px_#A83B3B]'
                          : 'shadow-[inset_0_0_0_2px_#C99E4C]'
                      }`}
                      role="progressbar"
                      aria-label="Barra de Vida"
                      aria-valuenow={hp}
                      aria-valuemin={0}
                      aria-valuemax={maxHp}
                    >
                      {/* Animated damage trail behind discrete ruby segments */}
                      <div className="relative h-4 bg-[#1A1714] overflow-hidden">
                        <div
                          className="absolute inset-y-0 left-0 bg-[#4A1212] transition-all duration-500 ease-out"
                          style={{ width: `${trailPct}%` }}
                        />
                        <div
                          className="relative z-10 grid h-full gap-[2px]"
                          style={{ gridTemplateColumns: `repeat(${hpSegments}, minmax(0, 1fr))` }}
                        >
                          {Array.from({ length: hpSegments }).map((_, idx) => {
                            const active = idx < hpFilled;
                            return (
                              <div
                                key={idx}
                                className="h-full transition-colors duration-150"
                                style={{
                                  backgroundColor: active
                                    ? isCriticalHp
                                      ? '#9E3229'
                                      : '#7C2424'
                                    : 'transparent',
                                  boxShadow: active
                                    ? `inset 0 2px 0 0 ${isCriticalHp ? '#C76D5C' : '#A83B3B'}, inset 0 -2px 0 0 #4A1212`
                                    : 'inset 0 1px 0 0 rgba(17,15,13,0.75)',
                                }}
                              />
                            );
                          })}
                        </div>
                      </div>
                    </div>
                  </div>

                  {/* C. STAMINA BAR — OLIVE GREEN (Secondary Hierarchy) */}
                  <div className="space-y-1">
                    <div className="flex items-center justify-between gap-2 text-[11px]">
                      <div className="flex items-center gap-1.5">
                        <span className="font-pixel text-[#D6CCB8] tracking-wide">STAMINA</span>
                        {isLowStamina && (
                          <span className="font-pixel text-[9px] px-1 bg-[#3B482B] text-[#E8CD8A] border border-[#7B9456]">
                            BAIXA
                          </span>
                        )}
                      </div>
                      {showNumbers && (
                        <span
                          className={`font-mono text-[11px] tabular-nums ${
                            isLowStamina ? 'text-[#E8CD8A]' : 'text-[#D6CCB8]'
                          }`}
                        >
                          {stamina} / {maxStamina}
                        </span>
                      )}
                    </div>

                    <div
                      className="p-[2px] bg-[#0A0807] shadow-[inset_0_0_0_2px_#7A5A32]"
                      role="progressbar"
                      aria-label="Barra de Stamina"
                      aria-valuenow={stamina}
                      aria-valuemin={0}
                      aria-valuemax={maxStamina}
                    >
                      <div
                        className="grid h-2.5 gap-[2px]"
                        style={{ gridTemplateColumns: `repeat(${stamSegments}, minmax(0, 1fr))` }}
                      >
                        {Array.from({ length: stamSegments }).map((_, idx) => {
                          const active = idx < stamFilled;
                          return (
                            <div
                              key={idx}
                              className="h-full transition-all duration-150"
                              style={{
                                backgroundColor: active ? '#5B6E43' : '#1E1A15',
                                boxShadow: active
                                  ? 'inset 0 2px 0 0 #7B9456, inset 0 -1px 0 0 #3B482B'
                                  : 'inset 0 1px 0 0 #14110E',
                              }}
                            />
                          );
                        })}
                      </div>
                    </div>
                  </div>

                  {/* D. SPECIAL SKILL CHARGE — CHAMPAGNE GOLD & IVORY (Confirmed Kills Only) */}
                  <div className="pt-0.5 space-y-1">
                    <div className="flex items-center justify-between gap-2 text-[11px]">
                      <div className="flex items-center gap-1.5 min-w-0">
                        <PixelSpecialCrest size={14} ready={isSpecialReady} />
                        <span
                          className={`font-pixel tracking-wide truncate ${
                            isSpecialReady ? 'text-[#F4EFE4] font-bold' : 'text-[#E8CD8A]'
                          }`}
                        >
                          {isSpecialReady ? 'DISPONÍVEL' : 'EM CARREGAMENTO'}
                        </span>
                      </div>
                      <span
                        className={`font-mono text-[11px] tabular-nums shrink-0 ${
                          isSpecialReady ? 'text-[#F4EFE4] font-bold' : 'text-[#E8CD8A]'
                        }`}
                      >
                        {defeats} / {requiredDefeats}
                      </span>
                    </div>

                    <div
                      className={`relative p-[2px] bg-[#0A0807] transition-all duration-300 ${
                        readyFlourish
                          ? 'shadow-[inset_0_0_0_2px_#F4EFE4,0_0_0_1px_#E8CD8A]'
                          : isSpecialReady
                          ? 'shadow-[inset_0_0_0_2px_#F4EFE4]'
                          : 'shadow-[inset_0_0_0_2px_#C99E4C]'
                      }`}
                      role="progressbar"
                      aria-label="Carga da Habilidade Especial"
                      aria-valuenow={defeats}
                      aria-valuemin={0}
                      aria-valuemax={requiredDefeats}
                    >
                      {/* Ornamental end caps */}
                      <div className="relative h-2.5 bg-[#1A1714] overflow-hidden">
                        <div
                          className="h-full transition-all duration-300"
                          style={{
                            width: `${chargePct}%`,
                            backgroundColor: isSpecialReady ? '#F4EFE4' : '#E8CD8A',
                            boxShadow: isSpecialReady
                              ? 'inset 0 1px 0 0 #FFFFFF, inset 0 -1px 0 0 #C99E4C'
                              : 'inset 0 1px 0 0 #F4EFE4, inset 0 -1px 0 0 #7A5A32',
                          }}
                        />
                        {/* Subtle tick marks for kill steps */}
                        <div
                          className="absolute inset-0 grid pointer-events-none"
                          style={{ gridTemplateColumns: `repeat(${requiredDefeats}, minmax(0, 1fr))` }}
                        >
                          {Array.from({ length: requiredDefeats }).map((_, i) => (
                            <div
                              key={i}
                              className={i < requiredDefeats - 1 ? 'border-r border-[#110F0D]/45' : ''}
                            />
                          ))}
                        </div>
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            </PixelPanel>
          </div>

          {/* TOP-RIGHT HUD: Region Compass & Aurum */}
          <div className="hidden sm:flex absolute top-4 right-4 md:top-6 md:right-6 z-10 flex-col items-end gap-2">
            <PixelPanel
              variant="royal"
              ornaments={false}
              veins={showVeins}
              veinsOpacity={0.08}
              veinsOffset={[96, 24]}
              className="px-3.5 py-2 bg-[#161310]/95"
            >
              <div className="flex items-center gap-3">
                <div className="w-9 h-9 bg-[#110F0D] shadow-[inset_0_0_0_2px_#7A5A32] flex items-center justify-center shrink-0">
                  <svg width="20" height="20" viewBox="0 0 12 12" shapeRendering="crispEdges" className="pixel-art">
                    <rect x="5" y="1" width="2" height="2" fill="#E8CD8A" />
                    <rect x="5" y="9" width="2" height="2" fill="#5E4B38" />
                    <rect x="1" y="5" width="2" height="2" fill="#7A5A32" />
                    <rect x="9" y="5" width="2" height="2" fill="#7A5A32" />
                    <rect x="4" y="4" width="4" height="4" fill="#26211B" />
                    <rect x="5" y="5" width="2" height="2" fill="#F4EFE4" />
                  </svg>
                </div>
                <div className="text-right">
                  <div className="font-pixel text-xs text-[#F4EFE4]">Santuário de Solis</div>
                  <div className="text-[11px] text-[#A89B82]">Setor Exterior · Nível II</div>
                </div>
              </div>
            </PixelPanel>

            <PixelPanel
              variant="simple"
              ornaments={false}
              veins={showVeins}
              veinsOpacity={0.07}
              veinsOffset={[44, 60]}
              className="px-3 py-1 bg-[#161310]/95"
            >
              <div className="flex items-center gap-2 font-mono tabular-nums text-xs">
                <PixelAurumCoin size={14} />
                <span className="text-[#E8CD8A] font-semibold">1.450</span>
                <span className="text-[#A89B82]">Aurum</span>
              </div>
            </PixelPanel>
          </div>

          {/* BOTTOM-LEFT HUD: Active Weapon, Shield & Quick Elixir */}
          <div className="hidden sm:block absolute bottom-4 left-4 md:bottom-6 md:left-6 z-10">
            <PixelPanel
              variant="royal"
              veins={showVeins}
              veinsOpacity={0.085}
              veinsOffset={[140, 40]}
              className="p-2.5 bg-[#161310]/95"
            >
              <div className="flex items-end gap-2.5">
                <div className="flex flex-col items-center gap-1">
                  <PixelSlot
                    rarity="Sagrado"
                    selected={activeWeapon === 'aurora'}
                    onClick={() => setActiveWeapon(activeWeapon === 'aurora' ? 'solsticio' : 'aurora')}
                    label="Alternar arma equipada"
                    sizeClass="w-12 h-12"
                  >
                    <PixelItemSprite
                      sprite={activeWeapon === 'aurora' ? 'sword_aurora' : 'sword_solstice'}
                      size={32}
                    />
                  </PixelSlot>
                  <span className="font-mono text-[10px] text-[#D6CCB8]">[1] Espada</span>
                </div>

                <div className="flex flex-col items-center gap-1">
                  <PixelSlot rarity="Sagrado" sizeClass="w-12 h-12">
                    <PixelItemSprite sprite="shield_aegis" size={32} />
                  </PixelSlot>
                  <span className="font-mono text-[10px] text-[#D6CCB8]">[2] Égide</span>
                </div>

                <div className="w-[2px] h-10 bg-[#5E4B38] self-center mx-0.5" />

                <div className="flex flex-col items-center gap-1">
                  <PixelSlot rarity="Nobre" quantity={currentPreset.elixirs} sizeClass="w-11 h-11">
                    <PixelItemSprite sprite="elixir_sap" size={26} />
                  </PixelSlot>
                  <span className="font-mono text-[10px] text-[#A89B82]">[Q] Seiva</span>
                </div>

                <div className="hidden md:flex flex-col justify-center pl-1.5 pr-1">
                  <span className="font-pixel text-xs text-[#F4EFE4]">
                    {activeWeapon === 'aurora' ? 'Lâmina da Aurora' : 'Espada do Solstício'}
                  </span>
                  <span className="text-[11px] text-[#A89B82]">Postura: {currentPreset.stance}</span>
                </div>
              </div>
            </PixelPanel>
          </div>

          {/* BOTTOM-CENTER HUD: Contextual Prompt */}
          <div className="hidden md:block absolute bottom-6 left-1/2 -translate-x-1/2 z-10">
            <div className="px-4 py-1.5 bg-[#161310]/95 shadow-[inset_0_2px_0_0_#C99E4C,inset_0_-2px_0_0_#5E4B38,0_0_0_2px_#0A0807]">
              <span className="font-pixel text-xs text-[#F4EFE4] tracking-wide">{currentPreset.prompt}</span>
            </div>
          </div>

          {/* BOTTOM-RIGHT HUD: Special Skill Trigger Pill-free Indicator */}
          <div className="hidden lg:block absolute bottom-6 right-6 z-10">
            <PixelPanel
              variant="simple"
              ornaments={false}
              veins={showVeins}
              veinsOpacity={0.075}
              veinsOffset={[200, 90]}
              className="px-3.5 py-2 bg-[#161310]/95"
            >
              <div className="flex items-center gap-3">
                <div className="text-right">
                  <div className="font-pixel text-xs text-[#E8CD8A]">Luz da Guardiã</div>
                  <div className="text-[11px] font-mono text-[#D6CCB8]">
                    {isSpecialReady ? 'DISPONÍVEL · [R]' : `Carga: ${defeats}/${requiredDefeats} derrotas`}
                  </div>
                </div>
                <div
                  className={`w-10 h-10 bg-[#110F0D] flex items-center justify-center ${
                    isSpecialReady
                      ? 'shadow-[inset_0_0_0_2px_#F4EFE4]'
                      : 'shadow-[inset_0_0_0_2px_#7A5A32]'
                  }`}
                >
                  <PixelSpecialCrest size={22} ready={isSpecialReady} />
                </div>
              </div>
            </PixelPanel>
          </div>
        </div>
      </PixelPanel>

      {/* Interactive Simulation Controls Panel */}
      <PixelPanel variant="royal" veins={showVeins} veinsOpacity={0.07} veinsOffset={[60, 20]} className="p-5 bg-[#161310]">
        <div className="flex flex-wrap items-center justify-between gap-3 pb-4 border-b-2 border-[#26211B]">
          <div>
            <h4 className="font-pixel text-base text-[#E8CD8A]">Controlos Interativos de Demonstração do HUD</h4>
            <p className="text-xs text-[#A89B82] mt-0.5">{actionFeedback}</p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {(['16:9', '16:10', '21:9'] as AspectPreview[]).map((ratio) => (
              <button
                key={ratio}
                type="button"
                onClick={() => setAspect(ratio)}
                className={`font-mono px-2.5 py-1 text-xs cursor-pointer ${
                  aspect === ratio
                    ? 'bg-[#C99E4C] text-[#110F0D] font-bold'
                    : 'bg-[#26211B] text-[#D6CCB8] shadow-[inset_0_0_0_1px_#5E4B38]'
                }`}
              >
                {ratio === '16:9' ? '1920×1080 (16:9)' : ratio}
              </button>
            ))}
            <button
              type="button"
              onClick={() => setShowSafeMargins((s) => !s)}
              className={`font-pixel px-2.5 py-1 text-xs cursor-pointer ${
                showSafeMargins
                  ? 'bg-[#26211B] text-[#E8CD8A] shadow-[inset_0_0_0_1px_#C99E4C]'
                  : 'bg-[#1A1714] text-[#A89B82] shadow-[inset_0_0_0_1px_#5E4B38]'
              }`}
            >
              {showSafeMargins ? 'Margens: Visíveis' : 'Margens: Ocultas'}
            </button>
          </div>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 pt-4">
          {/* Combat / Vitality / Stamina actions */}
          <div className="lg:col-span-5 space-y-2.5">
            <div className="font-pixel text-xs text-[#D6CCB8]">Vida &amp; Stamina</div>
            <div className="flex flex-wrap gap-2">
              <PixelButton size="sm" variant="danger" onClick={handleSimulateDamage}>
                Simular Dano (-15)
              </PixelButton>
              <PixelButton size="sm" variant="secondary" onClick={handleHeal}>
                Recuperar Vida (+20)
              </PixelButton>
              <PixelButton size="sm" variant="secondary" onClick={handleConsumeStamina}>
                Consumir Stamina (-25)
              </PixelButton>
              <PixelButton size="sm" variant="secondary" onClick={handleRecoverStamina}>
                Recuperar Stamina (+30)
              </PixelButton>
            </div>
            <div className="flex flex-wrap items-center gap-4 pt-1 text-xs text-[#A89B82]">
              <label className="inline-flex items-center gap-2 cursor-pointer">
                <input
                  type="checkbox"
                  checked={autoRecoverStamina}
                  onChange={(e) => setAutoRecoverStamina(e.target.checked)}
                  className="accent-[#7B9456]"
                />
                <span>Recuperação progressiva da Stamina</span>
              </label>
              <label className="inline-flex items-center gap-2 cursor-pointer">
                <input
                  type="checkbox"
                  checked={showNumbers}
                  onChange={(e) => setShowNumbers(e.target.checked)}
                  className="accent-[#C99E4C]"
                />
                <span>Indicadores numéricos</span>
              </label>
            </div>
          </div>

          {/* Special Charge Rule Controls */}
          <div className="lg:col-span-7 space-y-2.5 lg:border-l-2 lg:border-[#26211B] lg:pl-5">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <span className="font-pixel text-xs text-[#E8CD8A]">
                Carga da Habilidade Especial (Regra: apenas derrotas confirmadas)
              </span>
              <span className="font-mono text-xs text-[#D6CCB8]">
                Limiar Crítico Vida: {criticalThreshold}% · Limite Derrotas: {requiredDefeats}
              </span>
            </div>

            <div className="flex flex-wrap gap-2">
              <PixelButton size="sm" variant="primary" onClick={handleEnemyDefeated}>
                Simular Derrota de Inimigo (+1)
              </PixelButton>
              <PixelButton size="sm" variant="secondary" onClick={handleCompleteCharge}>
                Completar Carga Especial
              </PixelButton>
              <PixelButton
                size="sm"
                variant={isSpecialReady ? 'primary' : 'secondary'}
                disabled={!isSpecialReady}
                onClick={handleUseSpecialSkill}
              >
                Usar Habilidade Especial
              </PixelButton>
            </div>

            <div className="flex flex-wrap items-center gap-5 pt-1 text-xs text-[#A89B82]">
              <div className="flex items-center gap-2">
                <span>Limite de inimigos:</span>
                <button
                  type="button"
                  onClick={() => handleLimitChange(requiredDefeats - 1)}
                  className="w-6 h-6 bg-[#26211B] text-[#F4EFE4] font-mono shadow-[inset_0_0_0_1px_#5E4B38] cursor-pointer"
                >
                  -
                </button>
                <span className="font-mono text-[#E8CD8A] font-semibold w-5 text-center">
                  {requiredDefeats}
                </span>
                <button
                  type="button"
                  onClick={() => handleLimitChange(requiredDefeats + 1)}
                  className="w-6 h-6 bg-[#26211B] text-[#F4EFE4] font-mono shadow-[inset_0_0_0_1px_#5E4B38] cursor-pointer"
                >
                  +
                </button>
              </div>

              <div className="flex items-center gap-2">
                <span>Limiar crítico:</span>
                {[20, 25, 35].map((pct) => (
                  <button
                    key={pct}
                    type="button"
                    onClick={() => setCriticalThreshold(pct)}
                    className={`font-mono px-2 py-0.5 cursor-pointer ${
                      criticalThreshold === pct
                        ? 'bg-[#7C2424] text-[#F4EFE4] border border-[#A83B3B]'
                        : 'bg-[#26211B] text-[#D6CCB8] border border-[#5E4B38]'
                    }`}
                  >
                    {pct}%
                  </button>
                ))}
              </div>
            </div>
          </div>
        </div>
      </PixelPanel>

      {/* Deliverables & Technical Breakdown Tabs */}
      <PixelPanel variant="ancestral" veins={showVeins} veinsOpacity={0.065} veinsOffset={[18, 42]} className="p-5 md:p-6">
        <div className="flex flex-wrap items-center justify-between gap-4 pb-4">
          <div>
            <h4 className="font-pixel text-lg text-[#F4EFE4]">Entregáveis Técnicos do Módulo HUD</h4>
            <p className="text-xs text-[#A89B82]">
              Componentes gráficos isolados, paleta cromática oficial, dimensões 1×/4× (1920×1080) e integração Unity 6.5.
            </p>
          </div>
          <div className="flex flex-wrap gap-1.5">
            {(
              [
                { id: 'componentes', label: 'Componentes Separados' },
                { id: 'paleta', label: 'Paleta do HUD' },
                { id: 'dimensoes', label: 'Dimensões (px)' },
                { id: 'unity', label: 'Assets & Unity 6.5' },
              ] as { id: SpecTab; label: string }[]
            ).map((t) => (
              <button
                key={t.id}
                type="button"
                onClick={() => setSpecTab(t.id)}
                className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
                  specTab === t.id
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

        {specTab === 'componentes' && (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
            {/* Component 1: Kim Demo Portrait + Frame */}
            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3">
              <div className="font-pixel text-sm text-[#E8CD8A]">1. Retrato Demo &amp; Moldura</div>
              <div className="flex items-center gap-4">
                <div className="w-18 h-18 bg-[#110F0D] shadow-[inset_0_0_0_2px_#C99E4C] flex items-center justify-center">
                  <PixelKimDemoPortrait size={60} />
                </div>
                <div className="text-xs text-[#D6CCB8] space-y-1">
                  <div className="font-mono text-[#F4EFE4]">hud_kim_portrait_frame.png</div>
                  <div className="font-mono text-[#A89B82]">hud_kim_portrait_demo.png</div>
                  <p className="text-[11px] text-[#A89B82]">Preparado para substituição direta pelo retrato oficial de Kim.</p>
                </div>
              </div>
            </div>

            {/* Component 2: Health Bar */}
            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3">
              <div className="font-pixel text-sm text-[#E8CD8A]">2. Barra de Vida (Rubi Escuro)</div>
              <div className="p-[2px] bg-[#0A0807] shadow-[inset_0_0_0_2px_#C99E4C]">
                <div className="relative h-4 bg-[#1A1714]">
                  <div className="absolute inset-y-0 left-0 w-[90%] bg-[#4A1212]" />
                  <div className="relative z-10 grid h-full grid-cols-10 gap-[2px]">
                    {Array.from({ length: 10 }).map((_, i) => (
                      <div
                        key={i}
                        style={{
                          backgroundColor: i < 7 ? '#7C2424' : 'transparent',
                          boxShadow: i < 7 ? 'inset 0 2px 0 0 #A83B3B, inset 0 -2px 0 0 #4A1212' : undefined,
                        }}
                      />
                    ))}
                  </div>
                </div>
              </div>
              <div className="text-[11px] text-[#A89B82] font-mono">
                hud_health_fill_ruby.png + hud_health_damage_trail.png
              </div>
            </div>

            {/* Component 3: Stamina Bar */}
            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3">
              <div className="font-pixel text-sm text-[#E8CD8A]">3. Barra de Stamina (Oliva)</div>
              <div className="p-[2px] bg-[#0A0807] shadow-[inset_0_0_0_2px_#7A5A32]">
                <div className="grid h-2.5 grid-cols-8 gap-[2px]">
                  {Array.from({ length: 8 }).map((_, i) => (
                    <div
                      key={i}
                      style={{
                        backgroundColor: i < 6 ? '#5B6E43' : '#1E1A15',
                        boxShadow: i < 6 ? 'inset 0 2px 0 0 #7B9456' : undefined,
                      }}
                    />
                  ))}
                </div>
              </div>
              <div className="text-[11px] text-[#A89B82] font-mono">bar_fill_olive.png + bar_segment_bg.png</div>
            </div>

            {/* Component 4: Special Charge Bar */}
            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3">
              <div className="font-pixel text-sm text-[#E8CD8A]">4. Carga Especial (Champanhe/Marfim)</div>
              <div className="flex items-center gap-2">
                <PixelSpecialCrest size={18} ready />
                <div className="flex-1 p-[2px] bg-[#0A0807] shadow-[inset_0_0_0_2px_#F4EFE4]">
                  <div className="h-2.5 bg-[#E8CD8A] shadow-[inset_0_1px_0_0_#F4EFE4,inset_0_-1px_0_0_#7A5A32]" />
                </div>
              </div>
              <div className="text-[11px] text-[#A89B82] font-mono">
                hud_special_frame.png + hud_special_fill_champagne.png + hud_special_ready_crest.png
              </div>
            </div>

            {/* Component 5: Veins Background */}
            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3">
              <div className="font-pixel text-sm text-[#E8CD8A]">5. Fundo · As Veias do Reino</div>
              <div className="relative h-14 bg-[#14110E] shadow-[inset_0_0_0_2px_#5E4B38] overflow-hidden">
                <VeinsOverlay opacity={0.16} offsetX={10} offsetY={8} />
                <div className="relative z-10 h-full flex items-center justify-center font-mono text-[11px] text-[#D6CCB8]">
                  Opacidade padrão HUD: 8.5%
                </div>
              </div>
              <div className="text-[11px] text-[#A89B82] font-mono">veins_kingdom_tile.png (320×200 Repeat)</div>
            </div>

            {/* Component 6: Ornaments & Icons */}
            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3">
              <div className="font-pixel text-sm text-[#E8CD8A]">6. Ornamentos &amp; Ícones</div>
              <div className="flex items-center gap-4 py-1">
                <PixelCornerOrnament corner="tl" size={20} />
                <PixelSpecialCrest size={22} ready={false} />
                <PixelSpecialCrest size={22} ready />
                <PixelAurumCoin size={18} />
                <PixelItemSprite sprite="elixir_sap" size={24} />
              </div>
              <div className="text-[11px] text-[#A89B82] font-mono">
                ornament_corner_tl.png · hud_special_ready_crest.png
              </div>
            </div>
          </div>
        )}

        {specTab === 'paleta' && (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3">
            {HUD_PALETTE_SWATCHES.map((swatch) => (
              <div key={swatch.name} className="bg-[#14110E] p-3 shadow-[inset_0_0_0_2px_#3E3429] space-y-2">
                <div
                  className="h-10 w-full shadow-[inset_0_0_0_1px_rgba(244,239,228,0.2)]"
                  style={{ backgroundColor: swatch.hex }}
                />
                <div className="font-pixel text-xs text-[#F4EFE4]">{swatch.name}</div>
                <div className="font-mono text-[11px] text-[#E8CD8A]">{swatch.hex}</div>
                <div className="text-[11px] text-[#A89B82]">{swatch.role}</div>
              </div>
            ))}
          </div>
        )}

        {specTab === 'dimensoes' && (
          <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] overflow-x-auto">
            <table className="w-full text-left text-xs border-collapse">
              <thead>
                <tr className="border-b-2 border-[#26211B] text-[#E8CD8A] font-pixel">
                  <th className="py-2 pr-4">Elemento do HUD</th>
                  <th className="py-2 pr-4">Sprite Nativo (1×)</th>
                  <th className="py-2 pr-4">Canvas 1920×1080 (4×)</th>
                  <th className="py-2">Asset PNG</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#26211B] text-[#D6CCB8]">
                {HUD_DIMENSIONS.map((row) => (
                  <tr key={row.element}>
                    <td className="py-2 pr-4 text-[#F4EFE4]">{row.element}</td>
                    <td className="py-2 pr-4 font-mono tabular-nums">{row.nativePx}</td>
                    <td className="py-2 pr-4 font-mono tabular-nums text-[#E8CD8A]">{row.scaledPx}</td>
                    <td className="py-2 font-mono text-[#A89B82]">{row.asset}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {specTab === 'unity' && (
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 text-xs text-[#D6CCB8]">
            <div className="lg:col-span-7 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5">
              <div className="font-pixel text-sm text-[#E8CD8A]">Organização de Assets &amp; Scripts (Unity 6.5)</div>
              <pre className="font-mono text-[11px] text-[#F4EFE4] bg-[#110F0D] p-3 overflow-x-auto leading-relaxed">
{`Assets/MolimoByLulucaGameDev/
├── Art/UI/HUD/
│   ├── hud_kim_portrait_frame.png  (28x28 · 9-slice 6,6,6,6)
│   ├── hud_kim_portrait_demo.png   (24x24 · Substituível)
│   ├── hud_health_fill_ruby.png    (8x8 · Rubi #7C2424)
│   ├── hud_health_damage_trail.png (8x8 · Rasto #4A1212)
│   ├── hud_special_frame.png       (32x12 · 9-slice 6,3,6,3)
│   ├── hud_special_fill_champagne.png (8x6 · #E8CD8A)
│   └── hud_special_ready_crest.png (16x16 · Emblema)
└── Scripts/HUD/
    ├── MolimoHudController.cs
    ├── MolimoSegmentedBar.cs
    ├── MolimoSpecialChargeBar.cs
    └── MolimoQuickSlotView.cs`}
              </pre>
            </div>

            <div className="lg:col-span-5 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5 leading-relaxed">
              <div className="font-pixel text-sm text-[#E8CD8A]">Notas de Integração (MolimoByLulucaGameDev)</div>
              <ul className="list-disc pl-4 space-y-1.5">
                <li>
                  <strong>Retrato Oficial:</strong> chame <code className="font-mono text-[#F4EFE4]">hudController.SetPortraitSprite(spriteKim)</code> para substituir a silhueta demo sem alterar o layout.
                </li>
                <li>
                  <strong>Regra da Carga Especial:</strong> ligue o evento de morte confirmada de inimigos exclusivamente a{' '}
                  <code className="font-mono text-[#F4EFE4]">hudController.RegisterEnemyDefeated()</code>.
                </li>
                <li>
                  <strong>Construção no Editor:</strong> os prefabs e a cena <code className="font-mono text-[#F4EFE4]">Molimo_UI_Demo</code> são gerados no Unity Editor via menu{' '}
                  <code className="font-mono text-[#E8CD8A]">Molimo &gt; 2. Construir Prefabs e Cena Molimo_UI_Demo</code> (não executados fora do Unity Editor).
                </li>
              </ul>
            </div>
          </div>
        )}
      </PixelPanel>
    </div>
  );
};
