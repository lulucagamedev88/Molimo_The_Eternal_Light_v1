import React, { useState } from 'react';
import { PixelButton, PixelDivider, PixelPanel } from './PixelFrame';
import { PixelCornerOrnament, PixelMenuCrest, PixelMenuDivider } from './PixelSprites';
import { VeinsOverlay } from './VeinsOverlay';

type MenuSubView = 'main' | 'settings' | 'credits';
type MenuResolution = '1920x1080' | '2560x1080' | '3440x1440';
type MenuButtonId = 'new_game' | 'continue' | 'settings' | 'credits' | 'quit';
type DeliverableTab = 'estados' | 'responsividade' | 'recursos' | 'unity';

interface SettingsState {
  resolution: MenuResolution;
  displayMode: 'Fullscreen' | 'Windowed';
  vsync: boolean;
  masterVolume: number;
  musicVolume: number;
  sfxVolume: number;
  language: 'Português' | 'English';
}

interface CreditsFields {
  programming: string;
  artDirection: string;
  musicAndSound: string;
  specialThanks: string;
}

const MENU_ASSETS = [
  { name: 'menu_logo_crest.png', dims: '48×32 px', slice: 'Sem 9-slice', usage: 'Brasão acima do título MOLIMO' },
  { name: 'menu_title_divider.png', dims: '96×10 px', slice: '24, 0, 24, 0', usage: 'Divisor ornamental do logótipo' },
  { name: 'menu_btn_normal.png', dims: '48×18 px', slice: '6, 4, 6, 4', usage: 'Botão vertical estado Normal' },
  { name: 'menu_btn_hover.png', dims: '48×18 px', slice: '6, 4, 6, 4', usage: 'Botão estado Hover / Selecionado' },
  { name: 'menu_btn_pressed.png', dims: '48×18 px', slice: '6, 4, 6, 4', usage: 'Botão estado Pressionado' },
  { name: 'menu_btn_disabled.png', dims: '48×18 px', slice: '6, 4, 6, 4', usage: 'CONTINUE desativado sem save' },
  { name: 'menu_panel_bg.png', dims: '40×40 px', slice: '10, 10, 10, 10', usage: 'Painel Settings, Credits e Modal Quit' },
  { name: 'menu_slider_track.png', dims: '24×8 px', slice: '3, 2, 3, 2', usage: 'Calha dos sliders de Áudio' },
  { name: 'menu_slider_fill.png', dims: '8×6 px', slice: '2, 2, 2, 2', usage: 'Preenchimento dourado dos sliders' },
  { name: 'menu_toggle_off.png', dims: '14×14 px', slice: '3, 3, 3, 3', usage: 'Toggle desativado (Video)' },
  { name: 'menu_toggle_on.png', dims: '14×14 px', slice: '3, 3, 3, 3', usage: 'Toggle ativo em champanhe/marfim' },
];

const MenuActionButton: React.FC<{
  label: string;
  disabled?: boolean;
  selected?: boolean;
  onSelect?: () => void;
  onClick?: () => void;
  forceState?: 'normal' | 'hover' | 'pressed' | 'disabled';
}> = ({ label, disabled = false, selected = false, onSelect, onClick, forceState }) => {
  const effectiveState = forceState ?? (disabled ? 'disabled' : selected ? 'hover' : 'normal');

  const baseStyles =
    effectiveState === 'disabled'
      ? 'bg-[#1A1714]/85 text-[#7A6E5B] shadow-[inset_0_0_0_2px_#3E3429,0_0_0_2px_#0A0807] cursor-not-allowed'
      : effectiveState === 'pressed'
      ? 'bg-[#110F0D] text-[#E8CD8A] translate-y-[2px] shadow-[inset_0_2px_0_0_#7A5A32,inset_0_-2px_0_0_#C99E4C,0_0_0_2px_#0A0807]'
      : effectiveState === 'hover'
      ? 'bg-[#26211B]/95 text-[#F4EFE4] shadow-[inset_0_2px_0_0_#F4EFE4,inset_0_-2px_0_0_#C99E4C,inset_2px_0_0_0_#E8CD8A,inset_-2px_0_0_0_#E8CD8A,0_0_0_2px_#0A0807,0_3px_0_0_#0A0807]'
      : 'bg-[#14110E]/92 text-[#F4EFE4] shadow-[inset_0_2px_0_0_#C99E4C,inset_0_-2px_0_0_#7A5A32,inset_0_0_0_2px_#5E4B38,0_0_0_2px_#0A0807,0_3px_0_0_#0A0807] hover:bg-[#26211B]/95 hover:shadow-[inset_0_2px_0_0_#F4EFE4,inset_0_-2px_0_0_#C99E4C,inset_2px_0_0_0_#E8CD8A,inset_-2px_0_0_0_#E8CD8A,0_0_0_2px_#0A0807,0_3px_0_0_#0A0807] active:translate-y-[2px] active:bg-[#110F0D]';

  const showPips = effectiveState === 'hover' || effectiveState === 'pressed';

  return (
    <button
      type="button"
      disabled={disabled || forceState === 'disabled'}
      onMouseEnter={onSelect}
      onFocus={onSelect}
      onClick={onClick}
      className={`font-pixel relative w-full max-w-[264px] h-[44px] px-5 flex items-center justify-center gap-3 text-sm tracking-[0.14em] whitespace-nowrap shrink-0 transition-transform duration-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#E8CD8A] ${
        disabled || forceState === 'disabled' ? '' : 'cursor-pointer'
      } ${baseStyles}`}
    >
      <span
        aria-hidden="true"
        className={`w-1.5 h-1.5 rotate-45 transition-opacity duration-100 ${
          showPips ? 'opacity-100 bg-[#F4EFE4]' : 'opacity-0'
        }`}
      />
      <span>{label}</span>
      <span
        aria-hidden="true"
        className={`w-1.5 h-1.5 rotate-45 transition-opacity duration-100 ${
          showPips ? 'opacity-100 bg-[#F4EFE4]' : 'opacity-0'
        }`}
      />
    </button>
  );
};

export const MainMenuProposal: React.FC<{
  showGrid?: boolean;
  showVeins?: boolean;
  onOpenHud?: () => void;
  onOpenLoading?: () => void;
  externalHasSave?: boolean;
  externalPlayerName?: string;
  onStartNewGame?: () => void;
  onContinueGame?: () => void;
  onToggleExternalSave?: () => void;
}> = ({
  showGrid = false,
  showVeins = true,
  onOpenHud,
  onOpenLoading,
  externalHasSave,
  externalPlayerName,
  onStartNewGame,
  onContinueGame,
  onToggleExternalSave,
}) => {
  const [subView, setSubView] = useState<MenuSubView>('main');
  const [selectedBtn, setSelectedBtn] = useState<MenuButtonId>('new_game');
  const [hasValidSave, setHasValidSave] = useState<boolean>(false);
  const effectiveHasSave = externalHasSave ?? hasValidSave;
  const [quitModalOpen, setQuitModalOpen] = useState<boolean>(false);
  const [simulatedScreen, setSimulatedScreen] = useState<'none' | 'new_game' | 'continue' | 'quit'>('none');
  const [viewportRes, setViewportRes] = useState<MenuResolution>('1920x1080');
  const [showSafeMargins, setShowSafeMargins] = useState<boolean>(true);
  const [deliverableTab, setDeliverableTab] = useState<DeliverableTab>('estados');

  const [appliedSettings, setAppliedSettings] = useState<SettingsState>({
    resolution: '1920x1080',
    displayMode: 'Fullscreen',
    vsync: true,
    masterVolume: 85,
    musicVolume: 75,
    sfxVolume: 85,
    language: 'Português',
  });
  const [draftSettings, setDraftSettings] = useState<SettingsState>(appliedSettings);
  const [settingsSavedNotice, setSettingsSavedNotice] = useState<string | null>(null);

  const [editingCredits, setEditingCredits] = useState<boolean>(false);
  const [credits, setCredits] = useState<CreditsFields>({
    programming: 'A preencher',
    artDirection: 'A preencher',
    musicAndSound: 'A preencher',
    specialThanks: 'A preencher',
  });

  const [interactionNote, setInteractionNote] = useState<string>(
    'Protótipo interativo: 5 opções oficiais · CONTINUE desativado sem gravação válida.'
  );

  const openSettings = () => {
    setDraftSettings(appliedSettings);
    setSettingsSavedNotice(null);
    setQuitModalOpen(false);
    setSubView('settings');
    setInteractionNote('Submenu SETTINGS aberto (Video, Audio, Gameplay).');
  };

  const openCredits = () => {
    setQuitModalOpen(false);
    setSubView('credits');
    setInteractionNote('Submenu CREDITS aberto (campos editáveis para atualização futura).');
  };

  const handleApplySettings = () => {
    setAppliedSettings(draftSettings);
    setViewportRes(draftSettings.resolution);
    setSettingsSavedNotice('Configurações aplicadas (simulação Web).');
    setInteractionNote(
      `Settings aplicadas: ${draftSettings.resolution} · ${draftSettings.displayMode} · VSync ${
        draftSettings.vsync ? 'ON' : 'OFF'
      }.`
    );
  };

  const handleToggleSave = () => {
    if (onToggleExternalSave) {
      onToggleExternalSave();
      const next = !effectiveHasSave;
      if (!next && selectedBtn === 'continue') {
        setSelectedBtn('new_game');
      }
      setInteractionNote(
        next
          ? 'Ficheiro de gravação ativo na sessão: botão CONTINUE ativado.'
          : 'Sem ficheiro de gravação válido: botão CONTINUE desativado.'
      );
      return;
    }

    setHasValidSave((prev) => {
      const next = !prev;
      if (!next && selectedBtn === 'continue') {
        setSelectedBtn('new_game');
      }
      setInteractionNote(
        next
          ? 'Ficheiro de gravação válido simulado: botão CONTINUE ativado.'
          : 'Sem ficheiro de gravação válido: botão CONTINUE desativado.'
      );
      return next;
    });
  };

  const triggerNewGame = () => {
    setSelectedBtn('new_game');
    if (onStartNewGame) {
      setInteractionNote('NEW GAME selecionado: a abrir PlayerRegistration.unity.');
      onStartNewGame();
      return;
    }
    setSimulatedScreen('new_game');
    setInteractionNote('NEW GAME selecionado: fluxo inicial simulado.');
  };

  const triggerContinue = () => {
    if (!effectiveHasSave) return;
    setSelectedBtn('continue');
    if (onContinueGame) {
      setInteractionNote(
        `CONTINUE selecionado${externalPlayerName ? ` (${externalPlayerName})` : ''}: a carregar Loading.unity diretamente.`
      );
      onContinueGame();
      return;
    }
    setSimulatedScreen('continue');
    setInteractionNote('CONTINUE selecionado: carregamento de gravação simulado.');
  };

  const handleMenuKeyDown = (e: React.KeyboardEvent<HTMLDivElement>) => {
    if (subView !== 'main' || quitModalOpen || simulatedScreen !== 'none') return;
    const order: MenuButtonId[] = effectiveHasSave
      ? ['new_game', 'continue', 'settings', 'credits', 'quit']
      : ['new_game', 'settings', 'credits', 'quit'];
    const idx = order.indexOf(selectedBtn);
    if (e.key === 'ArrowDown') {
      e.preventDefault();
      setSelectedBtn(order[(idx + 1) % order.length]);
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      setSelectedBtn(order[(idx - 1 + order.length) % order.length]);
    } else if (e.key === 'Enter') {
      e.preventDefault();
      if (selectedBtn === 'new_game') triggerNewGame();
      else if (selectedBtn === 'continue' && effectiveHasSave) triggerContinue();
      else if (selectedBtn === 'settings') openSettings();
      else if (selectedBtn === 'credits') openCredits();
      else if (selectedBtn === 'quit') setQuitModalOpen(true);
    }
  };

  const isUltrawide = viewportRes === '2560x1080' || viewportRes === '3440x1440';

  return (
    <div className="space-y-6">
      {/* Workbench Header & Controls */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">02. Main Menu — MOLIMO: A Luz Eterna</h3>
          <p className="text-sm text-[#A89B82]">{interactionNote}</p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={handleToggleSave}
            aria-pressed={effectiveHasSave}
            className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
              effectiveHasSave
                ? 'bg-[#5B6E43] text-[#F4EFE4] shadow-[inset_0_2px_0_0_#7B9456,0_0_0_2px_#0A0807]'
                : 'bg-[#26211B] text-[#D6CCB8] shadow-[inset_0_0_0_2px_#5E4B38]'
            }`}
          >
            {effectiveHasSave
              ? `Save Válido${externalPlayerName ? ` (${externalPlayerName})` : ''}: Continue Ativo`
              : 'Save Válido: Não (Continue Desativado)'}
          </button>

          {(['1920x1080', '2560x1080', '3440x1440'] as MenuResolution[]).map((res) => {
            const active = viewportRes === res;
            const label =
              res === '1920x1080' ? '1920×1080 (16:9)' : res === '2560x1080' ? '2560×1080 (21:9)' : '3440×1440 (21:9)';
            return (
              <button
                key={res}
                type="button"
                onClick={() => setViewportRes(res)}
                className={`font-mono px-2.5 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
                  active
                    ? 'bg-[#C99E4C] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#F4EFE4,0_0_0_2px_#0A0807]'
                    : 'bg-[#26211B] text-[#D6CCB8] hover:text-[#F4EFE4] shadow-[inset_0_0_0_2px_#5E4B38]'
                }`}
              >
                {label}
              </button>
            );
          })}

          <button
            type="button"
            onClick={() => setShowSafeMargins((v) => !v)}
            className={`font-pixel px-2.5 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
              showSafeMargins
                ? 'bg-[#26211B] text-[#E8CD8A] shadow-[inset_0_0_0_2px_#C99E4C]'
                : 'bg-[#1A1714] text-[#A89B82] shadow-[inset_0_0_0_2px_#5E4B38]'
            }`}
          >
            {showSafeMargins ? 'Margens: Visíveis' : 'Margens: Ocultas'}
          </button>
        </div>
      </div>

      {/* Main Menu Interactive Viewport */}
      <PixelPanel variant="ancestral" className="overflow-hidden">
        <div
          tabIndex={0}
          onKeyDown={handleMenuKeyDown}
          aria-label="Área interativa do Main Menu de Molimo"
          className={`relative w-full ${
            isUltrawide ? 'aspect-[21/9]' : 'aspect-[16/9]'
          } min-h-[460px] bg-[#110F0D] overflow-hidden select-none focus:outline-none`}
        >
          {/* Approved UI Kit Background: Obsidian/Basalt base + The Veins — As Veias do Reino */}
          <div
            className="absolute inset-0"
            style={{
              background:
                'radial-gradient(ellipse at 50% 42%, #1D1813 0%, #161310 52%, #110F0D 100%)',
            }}
          />

          {/* The Veins of the Kingdom: exact approved pattern in Antique/Champagne Gold at low opacity */}
          {showVeins && <VeinsOverlay opacity={0.1} offsetX={24} offsetY={16} className="z-[1]" />}

          {/* Subtle dark radial vignette to preserve crisp legibility behind logo & buttons */}
          <div
            className="absolute inset-0 pointer-events-none z-[2]"
            style={{
              background:
                'radial-gradient(ellipse at 50% 48%, rgba(17,15,13,0.48) 0%, rgba(17,15,13,0.22) 52%, rgba(10,8,7,0.74) 100%)',
            }}
          />

          {showGrid && <div className="absolute inset-0 pixel-grid-overlay pointer-events-none z-20" />}

          {/* Responsive Safe Margin Guide */}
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

          {/* Safe-width Centered Menu Container (prevents stretching on 21:9 ultrawide) */}
          <div className="relative z-10 h-full max-w-[960px] mx-auto px-6 py-8 sm:py-10 flex flex-col items-center justify-center">
            {/* A. LOGÓTIPO: MOLIMO / A LUZ ETERNA */}
            <div className="flex flex-col items-center text-center shrink-0 mb-6 sm:mb-8">
              <PixelMenuCrest width={120} className="mb-2" />
              <h1
                className="font-pixel text-4xl sm:text-5xl md:text-6xl font-bold text-[#F4EFE4] tracking-[0.22em] leading-none"
                style={{ textShadow: '0 3px 0 #0A0807, 0 0 18px rgba(17,15,13,0.9)' }}
              >
                MOLIMO
              </h1>
              <div
                className="font-pixel text-xs sm:text-sm text-[#E8CD8A] tracking-[0.38em] mt-2"
                style={{ textShadow: '0 2px 0 #0A0807' }}
              >
                A LUZ ETERNA
              </div>
              <PixelMenuDivider width={264} className="mt-3" />
            </div>

            {/* B. MAIN VERTICAL BUTTONS (EXACTLY 5) OR SUBMENUS */}
            {subView === 'main' && (
              <div className="relative w-full max-w-[308px] flex flex-col items-center gap-2.5 p-4 bg-[#110F0D]/70 shadow-[inset_0_0_0_2px_#3E3429,0_4px_0_0_#0A0807]">
                {showVeins && <VeinsOverlay opacity={0.075} offsetX={14} offsetY={20} className="z-0" />}
                <div className="relative z-10 w-full flex flex-col items-center gap-2.5">
                  <MenuActionButton
                    label="NEW GAME"
                    selected={selectedBtn === 'new_game'}
                    onSelect={() => setSelectedBtn('new_game')}
                    onClick={triggerNewGame}
                  />
                  <MenuActionButton
                    label="CONTINUE"
                    disabled={!effectiveHasSave}
                    selected={effectiveHasSave && selectedBtn === 'continue'}
                    onSelect={() => effectiveHasSave && setSelectedBtn('continue')}
                    onClick={triggerContinue}
                  />
                  <MenuActionButton
                    label="SETTINGS"
                    selected={selectedBtn === 'settings'}
                    onSelect={() => setSelectedBtn('settings')}
                    onClick={openSettings}
                  />
                  <MenuActionButton
                    label="CREDITS"
                    selected={selectedBtn === 'credits'}
                    onSelect={() => setSelectedBtn('credits')}
                    onClick={openCredits}
                  />
                  <MenuActionButton
                    label="QUIT GAME"
                    selected={selectedBtn === 'quit'}
                    onSelect={() => setSelectedBtn('quit')}
                    onClick={() => {
                      setSelectedBtn('quit');
                      setQuitModalOpen(true);
                      setInteractionNote('QUIT GAME selecionado: confirmação exibida.');
                    }}
                  />
                </div>
              </div>
            )}

            {/* C. SUBMENU SETTINGS */}
            {subView === 'settings' && (
              <PixelPanel
                variant="royal"
                veins={showVeins}
                veinsOpacity={0.08}
                veinsOffset={[36, 14]}
                className="w-full max-w-[620px] p-5 bg-[#14110E]/96"
              >
                <div className="flex items-center justify-between gap-4 pb-3 border-b-2 border-[#26211B]">
                  <h2 className="font-pixel text-lg text-[#E8CD8A] tracking-wider">SETTINGS</h2>
                  {settingsSavedNotice && (
                    <span className="font-mono text-[11px] text-[#7B9456]">{settingsSavedNotice}</span>
                  )}
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-5 py-4 text-xs">
                  {/* VIDEO */}
                  <div className="space-y-3">
                    <div className="font-pixel text-xs text-[#C99E4C] tracking-wider border-b border-[#26211B] pb-1">
                      VIDEO
                    </div>

                    <div className="flex items-center justify-between gap-2">
                      <label htmlFor="molimo-res-select" className="text-[#D6CCB8]">
                        Resolução
                      </label>
                      <select
                        id="molimo-res-select"
                        value={draftSettings.resolution}
                        onChange={(e) =>
                          setDraftSettings((s) => ({ ...s, resolution: e.target.value as MenuResolution }))
                        }
                        className="bg-[#110F0D] text-[#F4EFE4] font-mono text-[11px] px-2 py-1.5 shadow-[inset_0_0_0_2px_#5E4B38] focus:outline-none"
                      >
                        <option value="1920x1080">1920 × 1080 (16:9)</option>
                        <option value="2560x1080">2560 × 1080 (21:9)</option>
                        <option value="3440x1440">3440 × 1440 (21:9)</option>
                      </select>
                    </div>

                    <div className="flex items-center justify-between gap-2">
                      <span className="text-[#D6CCB8]">Modo de Ecrã</span>
                      <button
                        type="button"
                        onClick={() =>
                          setDraftSettings((s) => ({
                            ...s,
                            displayMode: s.displayMode === 'Fullscreen' ? 'Windowed' : 'Fullscreen',
                          }))
                        }
                        className="font-mono text-[11px] px-2.5 py-1 bg-[#26211B] text-[#F4EFE4] shadow-[inset_0_0_0_2px_#7A5A32] cursor-pointer"
                      >
                        {draftSettings.displayMode}
                      </button>
                    </div>

                    <div className="flex items-center justify-between gap-2">
                      <span className="text-[#D6CCB8]">VSync</span>
                      <button
                        type="button"
                        onClick={() => setDraftSettings((s) => ({ ...s, vsync: !s.vsync }))}
                        aria-pressed={draftSettings.vsync}
                        className="flex items-center gap-2 cursor-pointer"
                      >
                        <span
                          className={`w-4 h-4 flex items-center justify-center shadow-[inset_0_0_0_2px_#7A5A32] ${
                            draftSettings.vsync ? 'bg-[#1A1714]' : 'bg-[#110F0D]'
                          }`}
                        >
                          {draftSettings.vsync && <span className="w-2 h-2 bg-[#E8CD8A]" />}
                        </span>
                        <span className="font-mono text-[11px] text-[#F4EFE4]">
                          {draftSettings.vsync ? 'Ativado' : 'Desativado'}
                        </span>
                      </button>
                    </div>

                    {/* GAMEPLAY */}
                    <div className="font-pixel text-xs text-[#C99E4C] tracking-wider border-b border-[#26211B] pb-1 pt-2">
                      GAMEPLAY
                    </div>

                    <div className="flex items-center justify-between gap-2">
                      <label htmlFor="molimo-lang-select" className="text-[#D6CCB8]">
                        Language
                      </label>
                      <select
                        id="molimo-lang-select"
                        value={draftSettings.language}
                        onChange={(e) =>
                          setDraftSettings((s) => ({
                            ...s,
                            language: e.target.value as 'Português' | 'English',
                          }))
                        }
                        className="bg-[#110F0D] text-[#F4EFE4] font-mono text-[11px] px-2 py-1.5 shadow-[inset_0_0_0_2px_#5E4B38] focus:outline-none"
                      >
                        <option value="Português">Português</option>
                        <option value="English">English</option>
                      </select>
                    </div>
                  </div>

                  {/* AUDIO */}
                  <div className="space-y-3">
                    <div className="font-pixel text-xs text-[#C99E4C] tracking-wider border-b border-[#26211B] pb-1">
                      AUDIO
                    </div>

                    {(
                      [
                        { key: 'masterVolume', label: 'Master Volume' },
                        { key: 'musicVolume', label: 'Music Volume' },
                        { key: 'sfxVolume', label: 'SFX Volume' },
                      ] as const
                    ).map((item) => (
                      <div key={item.key} className="space-y-1">
                        <div className="flex items-center justify-between text-[#D6CCB8]">
                          <span>{item.label}</span>
                          <span className="font-mono tabular-nums text-[#E8CD8A]">{draftSettings[item.key]}%</span>
                        </div>
                        <input
                          type="range"
                          min={0}
                          max={100}
                          value={draftSettings[item.key]}
                          onChange={(e) =>
                            setDraftSettings((s) => ({ ...s, [item.key]: Number(e.target.value) }))
                          }
                          aria-label={item.label}
                          className="w-full accent-[#C99E4C] cursor-pointer"
                        />
                      </div>
                    ))}
                  </div>
                </div>

                <div className="flex items-center justify-end gap-3 pt-3 border-t-2 border-[#26211B]">
                  <PixelButton
                    size="sm"
                    variant="secondary"
                    onClick={() => {
                      setSubView('main');
                      setInteractionNote('Regresso ao Menu Principal.');
                    }}
                  >
                    BACK
                  </PixelButton>
                  <PixelButton size="sm" variant="primary" onClick={handleApplySettings}>
                    APPLY
                  </PixelButton>
                </div>
              </PixelPanel>
            )}

            {/* D. SUBMENU CREDITS */}
            {subView === 'credits' && (
              <PixelPanel
                variant="royal"
                veins={showVeins}
                veinsOpacity={0.08}
                veinsOffset={[52, 24]}
                className="w-full max-w-[540px] p-5 bg-[#14110E]/96"
              >
                <div className="flex items-center justify-between gap-4 pb-3 border-b-2 border-[#26211B]">
                  <h2 className="font-pixel text-lg text-[#E8CD8A] tracking-wider">CREDITS</h2>
                  <button
                    type="button"
                    onClick={() => setEditingCredits((v) => !v)}
                    className="font-pixel text-xs text-[#D6CCB8] hover:text-[#F4EFE4] underline underline-offset-4 cursor-pointer"
                  >
                    {editingCredits ? 'Concluir Edição' : 'Editar Campos'}
                  </button>
                </div>

                <div className="py-4 space-y-2.5 text-xs">
                  <div className="flex items-center justify-between gap-4 py-1 border-b border-[#26211B]">
                    <span className="text-[#A89B82]">Game Title</span>
                    <span className="font-pixel text-sm text-[#F4EFE4]">MOLIMO — A Luz Eterna</span>
                  </div>
                  <div className="flex items-center justify-between gap-4 py-1 border-b border-[#26211B]">
                    <span className="text-[#A89B82]">Game Developer</span>
                    <span className="font-pixel text-sm text-[#E8CD8A]">Luluca GameDev</span>
                  </div>

                  {(
                    [
                      { key: 'programming', label: 'Programming' },
                      { key: 'artDirection', label: 'Art Direction' },
                      { key: 'musicAndSound', label: 'Music & Sound' },
                      { key: 'specialThanks', label: 'Special Thanks' },
                    ] as const
                  ).map((field) => (
                    <div key={field.key} className="flex items-center justify-between gap-4 py-1 border-b border-[#26211B]">
                      <span className="text-[#A89B82] shrink-0">{field.label}</span>
                      {editingCredits ? (
                        <input
                          type="text"
                          value={credits[field.key]}
                          onChange={(e) => setCredits((c) => ({ ...c, [field.key]: e.target.value }))}
                          aria-label={field.label}
                          className="w-56 bg-[#110F0D] text-[#F4EFE4] px-2 py-1 text-right font-sans text-xs shadow-[inset_0_0_0_1px_#C99E4C] focus:outline-none"
                        />
                      ) : (
                        <span className="text-[#D6CCB8] italic">{credits[field.key] || 'A preencher'}</span>
                      )}
                    </div>
                  ))}
                </div>

                <div className="flex items-center justify-end pt-2">
                  <PixelButton
                    size="sm"
                    variant="secondary"
                    onClick={() => {
                      setEditingCredits(false);
                      setSubView('main');
                      setInteractionNote('Regresso ao Menu Principal.');
                    }}
                  >
                    BACK
                  </PixelButton>
                </div>
              </PixelPanel>
            )}

            {/* Quiet developer attribution in bottom corner */}
            <div className="absolute bottom-3 left-5 font-pixel text-[11px] text-[#A89B82] tracking-wide pointer-events-none">
              Luluca GameDev
            </div>
          </div>

          {/* E. QUIT CONFIRMATION MODAL ("Are you sure you want to quit?" · YES / NO) */}
          {quitModalOpen && (
            <div
              className="absolute inset-0 z-30 bg-[#0A0807]/82 flex items-center justify-center p-4"
              role="dialog"
              aria-modal="true"
              aria-labelledby="quit-dialog-title"
            >
              <PixelPanel
                variant="ancestral"
                veins={showVeins}
                veinsOpacity={0.08}
                veinsOffset={[12, 12]}
                className="w-full max-w-sm p-6 bg-[#161310] text-center space-y-5"
              >
                <div id="quit-dialog-title" className="font-pixel text-base text-[#F4EFE4]">
                  Are you sure you want to quit?
                </div>
                <div className="flex items-center justify-center gap-4">
                  <PixelButton
                    size="sm"
                    variant="danger"
                    onClick={() => {
                      setQuitModalOpen(false);
                      setSimulatedScreen('quit');
                      setInteractionNote('Confirmação YES executada (em Unity chama Application.Quit()).');
                    }}
                  >
                    YES
                  </PixelButton>
                  <PixelButton
                    size="sm"
                    variant="secondary"
                    onClick={() => {
                      setQuitModalOpen(false);
                      setInteractionNote('Saída cancelada (NO). Regresso ao Menu Principal.');
                    }}
                  >
                    NO
                  </PixelButton>
                </div>
              </PixelPanel>
            </div>
          )}

          {/* F. SIMULATED NEW GAME / CONTINUE / QUIT SCREEN OVERLAY */}
          {simulatedScreen !== 'none' && (
            <div className="absolute inset-0 z-30 bg-[#0A0807]/90 flex items-center justify-center p-4">
              <PixelPanel
                variant="ancestral"
                veins={showVeins}
                veinsOpacity={0.08}
                veinsOffset={[28, 18]}
                className="w-full max-w-md p-6 bg-[#14110E] text-center space-y-4"
              >
                <div className="font-pixel text-lg text-[#E8CD8A]">
                  {simulatedScreen === 'new_game'
                    ? 'NEW GAME — Simulação'
                    : simulatedScreen === 'continue'
                    ? 'CONTINUE — Simulação'
                    : 'QUIT GAME — Simulação'}
                </div>
                <p className="text-xs text-[#D6CCB8] leading-relaxed">
                  {simulatedScreen === 'new_game' &&
                    'Fluxo de nova partida iniciado. No protótipo Web esta transição é simulada visualmente; em Unity 6.5 liga-se ao carregamento da cena inicial.'}
                  {simulatedScreen === 'continue' &&
                    'Ficheiro de gravação detetado (Santuário de Solis). No protótipo Web esta ação é simulada; em Unity liga-se ao sistema de Save/Load.'}
                  {simulatedScreen === 'quit' &&
                    'O navegador não permite encerrar o processo do sistema operativo. Em Unity 6.5, o botão YES invoca Application.Quit().'}
                </p>
                <div className="flex flex-wrap items-center justify-center gap-3 pt-2">
                  {(simulatedScreen === 'new_game' || simulatedScreen === 'continue') && onOpenLoading && (
                    <PixelButton
                      size="sm"
                      variant="primary"
                      onClick={() => {
                        setSimulatedScreen('none');
                        onOpenLoading();
                      }}
                    >
                      Ver Loading Screen
                    </PixelButton>
                  )}
                  {(simulatedScreen === 'new_game' || simulatedScreen === 'continue') && onOpenHud && (
                    <PixelButton
                      size="sm"
                      variant="secondary"
                      onClick={() => {
                        setSimulatedScreen('none');
                        onOpenHud();
                      }}
                    >
                      Pré-visualizar HUD
                    </PixelButton>
                  )}
                  <PixelButton size="sm" variant="secondary" onClick={() => setSimulatedScreen('none')}>
                    Voltar ao Main Menu
                  </PixelButton>
                </div>
              </PixelPanel>
            </div>
          )}
        </div>
      </PixelPanel>

      {/* Deliverables & Documentation Breakdown */}
      <PixelPanel variant="ancestral" veins={showVeins} veinsOpacity={0.065} veinsOffset={[16, 30]} className="p-5 md:p-6">
        <div className="flex flex-wrap items-center justify-between gap-4 pb-4">
          <div>
            <h4 className="font-pixel text-lg text-[#F4EFE4]">Entregáveis do Módulo Main Menu</h4>
            <p className="text-xs text-[#A89B82]">
              Estados dos botões, adaptação responsiva 16:9 / 21:9, recursos PNG individuais e organização para Unity 6.5.
            </p>
          </div>
          <div className="flex flex-wrap gap-1.5">
            {(
              [
                { id: 'estados', label: 'Estados dos Botões' },
                { id: 'responsividade', label: '16:9 & 21:9' },
                { id: 'recursos', label: 'Recursos PNG' },
                { id: 'unity', label: 'Integração Unity 6.5' },
              ] as { id: DeliverableTab; label: string }[]
            ).map((t) => (
              <button
                key={t.id}
                type="button"
                onClick={() => setDeliverableTab(t.id)}
                className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
                  deliverableTab === t.id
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

        {deliverableTab === 'estados' && (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3 flex flex-col items-center">
              <div className="font-pixel text-xs text-[#E8CD8A]">Estado Normal</div>
              <MenuActionButton label="NEW GAME" forceState="normal" />
              <span className="text-[11px] text-[#A89B82] text-center">
                Fundo escuro `#14110E`, moldura ouro antigo discreta e texto em marfim.
              </span>
            </div>

            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3 flex flex-col items-center">
              <div className="font-pixel text-xs text-[#E8CD8A]">Hover / Selecionado</div>
              <MenuActionButton label="SETTINGS" forceState="hover" />
              <span className="text-[11px] text-[#A89B82] text-center">
                Realce superior em marfim, pontas losangulares laterais e contorno champanhe.
              </span>
            </div>

            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3 flex flex-col items-center">
              <div className="font-pixel text-xs text-[#E8CD8A]">Estado Pressionado</div>
              <MenuActionButton label="CREDITS" forceState="pressed" />
              <span className="text-[11px] text-[#A89B82] text-center">
                Deslocamento vertical de 2px em obsidiana `#110F0D` com chanfro em bronze.
              </span>
            </div>

            <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3 flex flex-col items-center">
              <div className="font-pixel text-xs text-[#E8CD8A]">Desativado (Sem Save)</div>
              <MenuActionButton label="CONTINUE" forceState="disabled" />
              <span className="text-[11px] text-[#A89B82] text-center">
                Aplicado a CONTINUE quando não existe ficheiro de gravação válido.
              </span>
            </div>
          </div>
        )}

        {deliverableTab === 'responsividade' && (
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
            {[
              {
                title: '1920 × 1080 (16:9 Padrão)',
                aspectClass: 'aspect-[16/9]',
                note: 'Enquadramento clássico: logótipo centralizado e pilha de 5 botões com margens laterais equilibradas.',
              },
              {
                title: '2560 × 1080 & 3440 × 1440 (21:9 Ultrawide)',
                aspectClass: 'aspect-[21/9]',
                note: 'O fundo expande lateralmente (object-cover / EnvelopeParent) sem esticar o logótipo nem os botões.',
              },
            ].map((item) => (
              <div key={item.title} className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3">
                <div className="font-pixel text-sm text-[#E8CD8A]">{item.title}</div>
                <div className={`relative w-full ${item.aspectClass} bg-[#110F0D] overflow-hidden border border-[#5E4B38]`}>
                  <div
                    className="absolute inset-0"
                    style={{
                      background:
                        'radial-gradient(ellipse at 50% 42%, #1D1813 0%, #14110E 55%, #110F0D 100%)',
                    }}
                  />
                  {showVeins && <VeinsOverlay opacity={0.11} offsetX={8} offsetY={8} />}
                  <div className="absolute inset-2 border border-dashed border-[#E8CD8A]/30 flex flex-col items-center justify-center gap-1.5">
                    <div className="font-pixel text-xs text-[#F4EFE4] tracking-[0.2em]">MOLIMO</div>
                    <div className="font-pixel text-[8px] text-[#E8CD8A] tracking-[0.25em]">A LUZ ETERNA</div>
                    <div className="w-24 space-y-1 mt-1">
                      {['NEW GAME', 'CONTINUE', 'SETTINGS', 'CREDITS', 'QUIT GAME'].map((lbl, idx) => (
                        <div
                          key={lbl}
                          className={`h-2.5 flex items-center justify-center font-pixel text-[6px] ${
                            idx === 1
                              ? 'bg-[#1A1714] text-[#7A6E5B] border border-[#3E3429]'
                              : 'bg-[#14110E] text-[#F4EFE4] border border-[#C99E4C]'
                          }`}
                        >
                          {lbl}
                        </div>
                      ))}
                    </div>
                  </div>
                </div>
                <p className="text-xs text-[#A89B82]">{item.note}</p>
              </div>
            ))}
          </div>
        )}

        {deliverableTab === 'recursos' && (
          <div className="space-y-4">
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
              <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] flex flex-col items-center gap-2">
                <span className="font-pixel text-xs text-[#E8CD8A]">Brasão &amp; Divisor</span>
                <PixelMenuCrest width={96} />
                <PixelMenuDivider width={160} />
                <span className="font-mono text-[10px] text-[#A89B82]">menu_logo_crest · menu_title_divider</span>
              </div>

              <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] flex flex-col items-center justify-center gap-2">
                <span className="font-pixel text-xs text-[#E8CD8A]">Painel Secundário</span>
                <div className="relative w-28 h-20 bg-[#14110E] shadow-[inset_0_2px_0_0_#E8CD8A,inset_0_0_0_2px_#7A5A32]">
                  <VeinsOverlay opacity={0.12} offsetX={12} offsetY={6} />
                  <span className="absolute top-0 left-0">
                    <PixelCornerOrnament corner="tl" size={12} />
                  </span>
                  <span className="absolute top-0 right-0">
                    <PixelCornerOrnament corner="tr" size={12} />
                  </span>
                </div>
                <span className="font-mono text-[10px] text-[#A89B82]">menu_panel_bg.png (40×40)</span>
              </div>

              <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] flex flex-col items-center justify-center gap-2">
                <span className="font-pixel text-xs text-[#E8CD8A]">Controlos Settings</span>
                <div className="w-36 h-3 bg-[#110F0D] p-0.5 shadow-[inset_0_0_0_1px_#5E4B38]">
                  <div className="w-3/4 h-full bg-[#C99E4C] shadow-[inset_0_1px_0_0_#E8CD8A]" />
                </div>
                <div className="flex items-center gap-3 pt-1">
                  <div className="w-5 h-5 bg-[#110F0D] shadow-[inset_0_0_0_2px_#5E4B38]" />
                  <div className="w-5 h-5 bg-[#1A1714] shadow-[inset_0_0_0_2px_#C99E4C] flex items-center justify-center">
                    <div className="w-2.5 h-2.5 bg-[#E8CD8A]" />
                  </div>
                </div>
                <span className="font-mono text-[10px] text-[#A89B82]">menu_slider_* · menu_toggle_*</span>
              </div>

              <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] flex flex-col items-center justify-center gap-2">
                <span className="font-pixel text-xs text-[#E8CD8A]">Fundo Escuro &amp; Veias</span>
                <div className="relative w-32 h-16 bg-[#110F0D] shadow-[inset_0_0_0_2px_#5E4B38] overflow-hidden">
                  <VeinsOverlay opacity={0.16} offsetX={18} offsetY={12} />
                </div>
                <span className="font-mono text-[10px] text-[#A89B82]">Basalto #110F0D · veins_kingdom_tile.png</span>
              </div>
            </div>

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
                  {MENU_ASSETS.map((row) => (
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

        {deliverableTab === 'unity' && (
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 text-xs text-[#D6CCB8]">
            <div className="lg:col-span-7 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5">
              <div className="font-pixel text-sm text-[#E8CD8A]">Organização de Ficheiros (Unity 6.5)</div>
              <pre className="font-mono text-[11px] text-[#F4EFE4] bg-[#110F0D] p-3 overflow-x-auto leading-relaxed">
{`Assets/MolimoByLulucaGameDev/
├── Art/UI/MainMenu/
│   ├── menu_logo_crest.png        (48×32 · Simple)
│   ├── menu_title_divider.png     (96×10 · 9-slice 24,0,24,0)
│   ├── menu_btn_normal.png        (48×18 · 9-slice 6,4,6,4)
│   ├── menu_btn_hover.png         (48×18 · 9-slice 6,4,6,4)
│   ├── menu_btn_pressed.png       (48×18 · 9-slice 6,4,6,4)
│   ├── menu_btn_disabled.png      (48×18 · 9-slice 6,4,6,4)
│   ├── menu_panel_bg.png          (40×40 · 9-slice 10,10,10,10)
│   ├── menu_slider_track.png      (24×8  · 9-slice 3,2,3,2)
│   ├── menu_slider_fill.png       (8×6   · 9-slice 2,2,2,2)
│   ├── menu_toggle_off.png        (14×14 · 9-slice 3,3,3,3)
│   └── menu_toggle_on.png         (14×14 · 9-slice 3,3,3,3)
├── Scripts/MainMenu/
│   ├── MolimoMainMenuController.cs
│   ├── MolimoSettingsPanel.cs
│   ├── MolimoCreditsPanel.cs
│   └── MolimoQuitConfirmModal.cs
└── Documentation/MAIN_MENU_INTEGRATION.md`}
              </pre>
            </div>

            <div className="lg:col-span-5 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5 leading-relaxed">
              <div className="font-pixel text-sm text-[#E8CD8A]">Integração &amp; Limitações do Protótipo Web</div>
              <ul className="list-disc pl-4 space-y-1.5">
                <li>
                  <strong>Sem Prefabs Pré-compilados no Unity:</strong> os 11 sprites PNG (PPU 16, Point, sem compressão), os 4 scripts C# em <code className="font-mono text-[#F4EFE4]">MolimoByLulucaGameDev</code> e o guia <code className="font-mono text-[#E8CD8A]">MAIN_MENU_INTEGRATION.md</code> estão prontos para montagem manual em Unity uGUI + TextMeshPro.
                </li>
                <li>
                  <strong>Save / Continue:</strong> chame <code className="font-mono text-[#F4EFE4]">SetSaveAvailable(bool)</code> no arranque para controlar o estado desativado de <code className="font-mono text-[#F4EFE4]">CONTINUE</code>.
                </li>
                <li>
                  <strong>Simulação Web:</strong> neste protótipo em navegador, as ações de <code className="font-mono text-[#F4EFE4]">NEW GAME</code>, <code className="font-mono text-[#F4EFE4]">CONTINUE</code>, <code className="font-mono text-[#F4EFE4]">APPLY</code> e <code className="font-mono text-[#F4EFE4]">QUIT GAME</code> são simuladas visualmente sem alterar o sistema operativo ou gravar ficheiros locais reais.
                </li>
              </ul>
            </div>
          </div>
        )}
      </PixelPanel>
    </div>
  );
};
