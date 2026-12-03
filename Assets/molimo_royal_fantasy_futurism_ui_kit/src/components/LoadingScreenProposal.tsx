import React, { useEffect, useState } from 'react';
import { PixelButton, PixelDivider, PixelPanel } from './PixelFrame';
import { PixelCornerOrnament, PixelMenuCrest, PixelMenuDivider } from './PixelSprites';
import { VeinsOverlay } from './VeinsOverlay';

type LoadingResolution = '1920x1080' | '2560x1080' | '3440x1440';
type LoadingTab = 'estados' | 'responsividade' | 'recursos' | 'unity';

const LOADING_PRESETS = [
  { pct: 0, label: '0% · Início' },
  { pct: 45, label: '45% · Intermédio' },
  { pct: 85, label: '85% · Avançado' },
  { pct: 100, label: '100% · Concluído' },
];

const LOADING_ASSETS = [
  { name: 'loading_bar_frame.png', dims: '48×14 px', slice: '8, 4, 8, 4', usage: 'Moldura dourada da barra de carregamento' },
  { name: 'loading_bar_fill_champagne.png', dims: '8×6 px', slice: '2, 2, 2, 2', usage: 'Segmento preenchido em Ouro Champanhe' },
  { name: 'loading_bar_segment_bg.png', dims: '8×6 px', slice: '2, 2, 2, 2', usage: 'Segmento vazio em Basalto/Obsidiana' },
  { name: 'loading_tip_bg.png', dims: '32×18 px', slice: '6, 4, 6, 4', usage: 'Painel discreto de Gameplay Tip opcional' },
  { name: 'veins_kingdom_tile.png (Reutilizado)', dims: '320×200 px', slice: 'Repeat', usage: 'Fundo escuro com As Veias do Reino' },
  { name: 'menu_logo_crest / title_divider (Reutil.)', dims: '48×32 / 96×10', slice: 'Simple / 24,0,24,0', usage: 'Logótipo MOLIMO — A Luz Eterna' },
];

export const LoadingScreenProposal: React.FC<{
  showGrid?: boolean;
  showVeins?: boolean;
}> = ({ showGrid = false, showVeins = true }) => {
  const [progress, setProgress] = useState<number>(45);
  const [isSimulating, setIsSimulating] = useState<boolean>(false);
  const [dotCount, setDotCount] = useState<number>(3);
  const [driftX, setDriftX] = useState<number>(0);
  const [subtleDrift, setSubtleDrift] = useState<boolean>(true);
  const [showTip, setShowTip] = useState<boolean>(true);
  const [tipText, setTipText] = useState<string>('Explore o reino e descubra os segredos esquecidos.');
  const [viewportRes, setViewportRes] = useState<LoadingResolution>('1920x1080');
  const [showSafeMargins, setShowSafeMargins] = useState<boolean>(true);
  const [activeTab, setActiveTab] = useState<LoadingTab>('estados');

  const isCompleted = progress >= 100;
  const isUltrawide = viewportRes === '2560x1080' || viewportRes === '3440x1440';

  // Subtle LOADING... dots animation when < 100%
  useEffect(() => {
    if (isCompleted) return;
    const t = window.setInterval(() => {
      setDotCount((d) => (d + 1) % 4);
    }, 450);
    return () => window.clearInterval(t);
  }, [isCompleted]);

  // Subtle slow Veins drift if enabled
  useEffect(() => {
    if (!subtleDrift || !showVeins) return;
    const t = window.setInterval(() => {
      setDriftX((x) => (x + 1) % 320);
    }, 180);
    return () => window.clearInterval(t);
  }, [subtleDrift, showVeins]);

  // Smooth simulated loading 0% -> 100%
  useEffect(() => {
    if (!isSimulating) return;
    const t = window.setInterval(() => {
      setProgress((prev) => {
        if (prev >= 100) {
          setIsSimulating(false);
          return 100;
        }
        return Math.min(100, prev + 2);
      });
    }, 75);
    return () => window.clearInterval(t);
  }, [isSimulating]);

  const startSimulation = () => {
    setProgress(0);
    setIsSimulating(true);
  };

  const selectPreset = (pct: number) => {
    setIsSimulating(false);
    setProgress(pct);
  };

  const segments = 20;
  const filledSegments = Math.round((progress / 100) * segments);
  const dots = '.'.repeat(dotCount);

  return (
    <div className="space-y-6">
      {/* Toolbar */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">03. Loading Screen — MOLIMO: A Luz Eterna</h3>
          <p className="text-sm text-[#A89B82]">
            Ecrã oficial de carregamento inicial e transição entre áreas sobre fundo escuro com As Veias do Reino.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-1.5">
          {LOADING_PRESETS.map((preset) => {
            const active = !isSimulating && progress === preset.pct;
            return (
              <button
                key={preset.pct}
                type="button"
                onClick={() => selectPreset(preset.pct)}
                className={`font-pixel px-2.5 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
                  active
                    ? 'bg-[#C99E4C] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#F4EFE4,0_0_0_2px_#0A0807]'
                    : 'bg-[#26211B] text-[#D6CCB8] hover:text-[#F4EFE4] shadow-[inset_0_0_0_2px_#5E4B38]'
                }`}
              >
                {preset.label}
              </button>
            );
          })}

          <PixelButton size="sm" variant="primary" onClick={startSimulation}>
            {isSimulating ? 'A Simular...' : 'Simular (0% → 100%)'}
          </PixelButton>
        </div>
      </div>

      {/* Main Loading Screen Viewport */}
      <PixelPanel variant="ancestral" className="overflow-hidden">
        <div
          className={`relative w-full ${
            isUltrawide ? 'aspect-[21/9]' : 'aspect-[16/9]'
          } min-h-[440px] bg-[#110F0D] overflow-hidden select-none`}
        >
          {/* Obsidian & Basalt Base */}
          <div
            className="absolute inset-0"
            style={{
              background:
                'radial-gradient(ellipse at 50% 45%, #1D1813 0%, #15120F 54%, #110F0D 100%)',
            }}
          />

          {/* Approved The Veins Pattern (tiles at exact 1:1 pixel density without stretching) */}
          {showVeins && (
            <VeinsOverlay opacity={0.1} offsetX={18 + driftX} offsetY={14} className="z-[1]" />
          )}

          {/* Subtle golden warm center lighting (no neon) */}
          <div
            className="absolute inset-0 pointer-events-none z-[2]"
            style={{
              background:
                'radial-gradient(circle at 50% 42%, rgba(201,158,76,0.08) 0%, rgba(17,15,13,0.42) 55%, rgba(10,8,7,0.78) 100%)',
            }}
          />

          {showGrid && <div className="absolute inset-0 pixel-grid-overlay pointer-events-none z-20" />}

          {/* Safe Margin Overlay */}
          {showSafeMargins && (
            <div
              className="absolute inset-4 sm:inset-6 border border-dashed border-[#E8CD8A]/25 pointer-events-none z-20"
              aria-hidden="true"
            >
              <span className="absolute -top-0.5 right-2 bg-[#110F0D]/85 px-1.5 py-0.5 font-mono text-[10px] text-[#E8CD8A]/85">
                Área Segura · {viewportRes.replace('x', ' × ')} ({isUltrawide ? '21:9' : '16:9'})
              </span>
            </div>
          )}

          {/* Centered Safe Content Area */}
          <div className="relative z-10 h-full max-w-[920px] mx-auto px-6 py-8 sm:py-10 flex flex-col items-center justify-between">
            {/* A. LOGÓTIPO (Upper / Center-Top) */}
            <div className="flex flex-col items-center text-center shrink-0 pt-2 sm:pt-4">
              <PixelMenuCrest width={116} className="mb-2" />
              <h2
                className="font-pixel text-4xl sm:text-5xl font-bold text-[#F4EFE4] tracking-[0.22em] leading-none"
                style={{ textShadow: '0 3px 0 #0A0807' }}
              >
                MOLIMO
              </h2>
              <div
                className="font-pixel text-xs sm:text-sm text-[#E8CD8A] tracking-[0.38em] mt-2"
                style={{ textShadow: '0 2px 0 #0A0807' }}
              >
                A LUZ ETERNA
              </div>
              <PixelMenuDivider width={264} className="mt-3" />
            </div>

            {/* C & D. LOADING BAR + LOADING INDICATOR */}
            <div className="w-full max-w-[560px] space-y-2.5 my-auto">
              <div className="flex items-center justify-between gap-4 px-1">
                <span
                  className={`font-pixel text-xs sm:text-sm tracking-[0.18em] ${
                    isCompleted ? 'text-[#F4EFE4]' : 'text-[#E8CD8A]'
                  }`}
                >
                  {isCompleted ? 'CARREGAMENTO CONCLUÍDO' : `LOADING${dots}`}
                </span>
                <span
                  className={`font-mono text-xs sm:text-sm tabular-nums font-bold ${
                    isCompleted ? 'text-[#F4EFE4]' : 'text-[#E8CD8A]'
                  }`}
                >
                  {progress}%
                </span>
              </div>

              {/* Ornamental Gold Loading Bar Frame */}
              <div
                className={`relative p-[3px] bg-[#0A0807] transition-shadow duration-300 ${
                  isCompleted
                    ? 'shadow-[inset_0_2px_0_0_#F4EFE4,inset_0_-2px_0_0_#C99E4C,inset_2px_0_0_0_#E8CD8A,inset_-2px_0_0_0_#E8CD8A,0_0_0_2px_#0A0807]'
                    : 'shadow-[inset_0_2px_0_0_#E8CD8A,inset_0_-2px_0_0_#7A5A32,inset_2px_0_0_0_#C99E4C,inset_-2px_0_0_0_#C99E4C,0_0_0_2px_#0A0807]'
                }`}
                role="progressbar"
                aria-label="Progresso do Carregamento"
                aria-valuenow={progress}
                aria-valuemin={0}
                aria-valuemax={100}
              >
                {/* Corner pixel ornaments */}
                <span className="absolute -top-0.5 -left-0.5 pointer-events-none">
                  <PixelCornerOrnament corner="tl" size={10} />
                </span>
                <span className="absolute -top-0.5 -right-0.5 pointer-events-none">
                  <PixelCornerOrnament corner="tr" size={10} />
                </span>
                <span className="absolute -bottom-0.5 -left-0.5 pointer-events-none">
                  <PixelCornerOrnament corner="bl" size={10} />
                </span>
                <span className="absolute -bottom-0.5 -right-0.5 pointer-events-none">
                  <PixelCornerOrnament corner="br" size={10} />
                </span>

                {/* Dark Interior + Segmented Champagne Gold Fill */}
                <div className="bg-[#110F0D] p-[3px]">
                  <div
                    className="grid h-4 sm:h-4.5 gap-[3px]"
                    style={{ gridTemplateColumns: `repeat(${segments}, minmax(0, 1fr))` }}
                  >
                    {Array.from({ length: segments }).map((_, idx) => {
                      const active = idx < filledSegments;
                      return (
                        <div
                          key={idx}
                          className="h-full transition-colors duration-150"
                          style={{
                            backgroundColor: active
                              ? isCompleted
                                ? '#F4EFE4'
                                : '#E8CD8A'
                              : '#1A1714',
                            boxShadow: active
                              ? isCompleted
                                ? 'inset 0 2px 0 0 #FFFFFF, inset 0 -2px 0 0 #C99E4C'
                                : 'inset 0 2px 0 0 #F4EFE4, inset 0 -2px 0 0 #7A5A32'
                              : 'inset 0 1px 0 0 #0A0807',
                          }}
                        />
                      );
                    })}
                  </div>
                </div>
              </div>

              {/* Discreet completion transition cue */}
              <div className="h-5 flex items-center justify-center">
                {isCompleted ? (
                  <span className="font-pixel text-[11px] text-[#D6CCB8] tracking-[0.14em]">
                    Pronto para transição de cena (simulação visual)
                  </span>
                ) : (
                  <span className="font-mono text-[11px] text-[#7A6E5B]">
                    Transição de área · MOLIMO — A Luz Eterna
                  </span>
                )}
              </div>
            </div>

            {/* E. GAMEPLAY TIP — OPCIONAL */}
            <div className="w-full max-w-[540px] min-h-[54px] flex items-end justify-center pb-1">
              {showTip && (
                <div className="relative w-full px-5 py-2.5 bg-[#14110E]/90 shadow-[inset_0_2px_0_0_#7A5A32,inset_0_0_0_2px_#3E3429,0_3px_0_0_#0A0807] text-center overflow-hidden">
                  {showVeins && <VeinsOverlay opacity={0.07} offsetX={40} offsetY={12} className="z-0" />}
                  <div className="relative z-10 flex flex-col sm:flex-row items-center justify-center gap-1.5 sm:gap-2 text-xs">
                    <span className="font-pixel text-[#C99E4C] tracking-wider shrink-0">DICA:</span>
                    <span className="text-[#D6CCB8] leading-snug">{tipText}</span>
                  </div>
                </div>
              )}
            </div>
          </div>
        </div>
      </PixelPanel>

      {/* Interactive Configuration Bar */}
      <PixelPanel variant="royal" veins={showVeins} veinsOpacity={0.07} veinsOffset={[48, 22]} className="p-5 bg-[#161310]">
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-center">
          <div className="lg:col-span-6 space-y-2">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <label htmlFor="molimo-tip-input" className="font-pixel text-xs text-[#E8CD8A]">
                Gameplay Tip (Configurável · Opcional)
              </label>
              <label className="inline-flex items-center gap-2 text-xs text-[#D6CCB8] cursor-pointer">
                <input
                  type="checkbox"
                  checked={showTip}
                  onChange={(e) => setShowTip(e.target.checked)}
                  className="accent-[#C99E4C]"
                />
                <span>Exibir área de dica</span>
              </label>
            </div>
            <input
              id="molimo-tip-input"
              type="text"
              value={tipText}
              onChange={(e) => setTipText(e.target.value)}
              disabled={!showTip}
              className="w-full bg-[#110F0D] text-[#F4EFE4] px-3 py-2 text-xs shadow-[inset_0_0_0_2px_#5E4B38] focus:shadow-[inset_0_0_0_2px_#C99E4C] focus:outline-none disabled:opacity-50"
            />
          </div>

          <div className="lg:col-span-6 flex flex-wrap items-center justify-between gap-3 lg:border-l-2 lg:border-[#26211B] lg:pl-5">
            <div className="flex flex-wrap items-center gap-1.5">
              {(['1920x1080', '2560x1080', '3440x1440'] as LoadingResolution[]).map((res) => (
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
                  {res === '1920x1080' ? '1920×1080 (16:9)' : res === '2560x1080' ? '2560×1080 (21:9)' : '3440×1440 (21:9)'}
                </button>
              ))}
            </div>

            <div className="flex flex-wrap items-center gap-3 text-xs text-[#D6CCB8]">
              <label className="inline-flex items-center gap-1.5 cursor-pointer">
                <input
                  type="checkbox"
                  checked={subtleDrift}
                  onChange={(e) => setSubtleDrift(e.target.checked)}
                  className="accent-[#C99E4C]"
                />
                <span>Movimento subtil das Veias</span>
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
        </div>
      </PixelPanel>

      {/* Deliverables Breakdown */}
      <PixelPanel variant="ancestral" veins={showVeins} veinsOpacity={0.065} veinsOffset={[22, 34]} className="p-5 md:p-6">
        <div className="flex flex-wrap items-center justify-between gap-4 pb-4">
          <div>
            <h4 className="font-pixel text-lg text-[#F4EFE4]">Entregáveis da Loading Screen</h4>
            <p className="text-xs text-[#A89B82]">
              Estados de progresso (0%, 45%, 85%, 100%), adaptação 16:9 / 21:9, sprites PNG e integração Unity 6.5.
            </p>
          </div>
          <div className="flex flex-wrap gap-1.5">
            {(
              [
                { id: 'estados', label: 'Estados (0%–100%)' },
                { id: 'responsividade', label: '16:9 & 21:9' },
                { id: 'recursos', label: 'Recursos PNG' },
                { id: 'unity', label: 'Integração Unity 6.5' },
              ] as { id: LoadingTab; label: string }[]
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
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            {LOADING_PRESETS.map((state) => {
              const filled = Math.round((state.pct / 100) * 10);
              const done = state.pct === 100;
              return (
                <button
                  key={state.pct}
                  type="button"
                  onClick={() => selectPreset(state.pct)}
                  className="text-left bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] hover:shadow-[inset_0_0_0_2px_#C99E4C] space-y-3 cursor-pointer"
                >
                  <div className="flex items-center justify-between text-xs">
                    <span className="font-pixel text-[#E8CD8A]">{state.label}</span>
                    <span className="font-mono text-[#F4EFE4] tabular-nums">{state.pct}%</span>
                  </div>
                  <div className="p-[2px] bg-[#0A0807] shadow-[inset_0_0_0_2px_#C99E4C]">
                    <div className="grid h-3 grid-cols-10 gap-[2px] bg-[#110F0D] p-[1px]">
                      {Array.from({ length: 10 }).map((_, idx) => (
                        <div
                          key={idx}
                          style={{
                            backgroundColor: idx < filled ? (done ? '#F4EFE4' : '#E8CD8A') : '#1A1714',
                          }}
                        />
                      ))}
                    </div>
                  </div>
                  <div className="font-pixel text-[10px] text-[#A89B82]">
                    {done ? 'CARREGAMENTO CONCLUÍDO' : 'LOADING...'}
                  </div>
                </button>
              );
            })}
          </div>
        )}

        {activeTab === 'responsividade' && (
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
            {[
              {
                title: '1920 × 1080 (16:9)',
                aspectClass: 'aspect-[16/9]',
                note: 'Textura das Veias repetida a 1:1 com barra centrada de 560 px e tipografia legível.',
              },
              {
                title: '2560 × 1080 & 3440 × 1440 (21:9)',
                aspectClass: 'aspect-[21/9]',
                note: 'A textura As Veias do Reino expande sem esticar (UV Repeat) mantendo logótipo, barra e dica centrados.',
              },
            ].map((item) => (
              <div key={item.title} className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3">
                <div className="font-pixel text-sm text-[#E8CD8A]">{item.title}</div>
                <div className={`relative w-full ${item.aspectClass} bg-[#110F0D] overflow-hidden border border-[#5E4B38]`}>
                  {showVeins && <VeinsOverlay opacity={0.11} offsetX={12} offsetY={8} />}
                  <div className="absolute inset-2 border border-dashed border-[#E8CD8A]/30 flex flex-col items-center justify-between py-3 px-4">
                    <div className="text-center">
                      <div className="font-pixel text-xs text-[#F4EFE4] tracking-[0.2em]">MOLIMO</div>
                      <div className="font-pixel text-[8px] text-[#E8CD8A] tracking-[0.25em]">A LUZ ETERNA</div>
                    </div>
                    <div className="w-36 space-y-1">
                      <div className="flex justify-between font-mono text-[8px] text-[#E8CD8A]">
                        <span>LOADING...</span>
                        <span>45%</span>
                      </div>
                      <div className="h-2 bg-[#0A0807] border border-[#C99E4C] p-0.5">
                        <div className="h-full w-[45%] bg-[#E8CD8A]" />
                      </div>
                    </div>
                    <div className="font-sans text-[8px] text-[#A89B82] border border-[#3E3429] bg-[#14110E] px-2 py-0.5">
                      Explore o reino e descubra os segredos esquecidos.
                    </div>
                  </div>
                </div>
                <p className="text-xs text-[#A89B82]">{item.note}</p>
              </div>
            ))}
          </div>
        )}

        {activeTab === 'recursos' && (
          <div className="space-y-4">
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
                  {LOADING_ASSETS.map((row) => (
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
          </div>
        )}

        {activeTab === 'unity' && (
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 text-xs text-[#D6CCB8]">
            <div className="lg:col-span-7 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5">
              <div className="font-pixel text-sm text-[#E8CD8A]">Organização dos Novos Ficheiros</div>
              <pre className="font-mono text-[11px] text-[#F4EFE4] bg-[#110F0D] p-3 overflow-x-auto leading-relaxed">
{`Assets/MolimoByLulucaGameDev/
├── Art/UI/LoadingScreen/
│   ├── loading_bar_frame.png          (48×14 · 9-slice 8,4,8,4)
│   ├── loading_bar_fill_champagne.png (8×6  · 9-slice 2,2,2,2)
│   ├── loading_bar_segment_bg.png     (8×6  · 9-slice 2,2,2,2)
│   └── loading_tip_bg.png             (32×18 · 9-slice 6,4,6,4)
├── Scripts/LoadingScreen/
│   └── MolimoLoadingScreenController.cs
└── Documentation/LOADING_SCREEN_INTEGRATION.md`}
              </pre>
            </div>

            <div className="lg:col-span-5 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5 leading-relaxed">
              <div className="font-pixel text-sm text-[#E8CD8A]">Orientações para Unity 6.5</div>
              <ul className="list-disc pl-4 space-y-1.5">
                <li>
                  <strong>Comportamento Simulado na Web:</strong> o progresso 0%–100% neste protótipo é apenas uma demonstração visual, sem ligação ativa ao motor Unity.
                </li>
                <li>
                  <strong>Ligação Assíncrona Futura:</strong> em Unity 6.5, passe <code className="font-mono text-[#F4EFE4]">asyncOp.progress / 0.9f</code> para <code className="font-mono text-[#F4EFE4]">MolimoLoadingScreenController.SetProgress()</code>.
                </li>
                <li>
                  <strong>Fundo Consistente:</strong> use <code className="font-mono text-[#F4EFE4]">VeinsPatternController</code> com <code className="font-mono text-[#E8CD8A]">veins_kingdom_tile.png</code> (<code className="font-mono text-[#F4EFE4]">enableTiling = true</code>) sobre fundo escuro em obsidiana para manter escala pixel-perfect em 16:9 e 21:9.
                </li>
              </ul>
            </div>
          </div>
        )}
      </PixelPanel>
    </div>
  );
};
