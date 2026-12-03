import React, { useCallback, useEffect, useRef, useState } from 'react';
import { PixelButton, PixelDivider, PixelPanel } from './PixelFrame';
import { PixelCornerOrnament, PixelCrestEmblem, PixelMenuDivider } from './PixelSprites';
import { VeinsOverlay } from './VeinsOverlay';

type InspectorTab = 'flow' | 'integrity' | 'audio';

interface PlayerRegistrationProposalProps {
  showGrid?: boolean;
  showVeins?: boolean;
  sessionPlayerName: string;
  hasActiveSave: boolean;
  onBackToMainMenu: () => void;
  onConfirmNewGame: (playerName: string) => void;
  onContinueExisting: () => void;
  onOpenSceneTab: (view: 'main_menu' | 'loading' | 'hud' | 'world_map' | 'inventory' | 'equipment' | 'shop') => void;
}

const KEY_ROWS_NUM = ['1', '2', '3', '4', '5', '6', '7', '8', '9', '0'];
const KEY_ROWS_ALPHA = [
  ['Q', 'W', 'E', 'R', 'T', 'Y', 'U', 'I', 'O', 'P'],
  ['A', 'S', 'D', 'F', 'G', 'H', 'J', 'K', 'L'],
  ['Z', 'X', 'C', 'V', 'B', 'N', 'M'],
];

const SCENE_BUILD_PROFILES = [
  { index: '00', name: 'MainMenu.unity', controllers: 'MolimoMainMenuController · Settings · QuitConfirmModal', role: 'Ecrã inicial (NEW GAME -> Registration · CONTINUE -> Loading)' },
  { index: '01', name: 'PlayerRegistration.unity', controllers: 'PlayerRegistrationController · VirtualKeyboardController', role: 'Registo do nome (A–Z, 0–9, rato + teclado físico)' },
  { index: '02', name: 'Loading.unity', controllers: 'MolimoLoadingScreenController · VeinsPatternController', role: 'Carregamento assíncrono via SceneManager.LoadSceneAsync' },
  { index: '03', name: 'GameplayUI.unity', controllers: 'MolimoUIManager · HUD · WorldMap · Inv · Equip · Shop · PauseMenu', role: 'Interface unificada de gameplay sem carregamentos de Scene extras' },
];

const AUDIO_REUSE_MAP = [
  { event: 'Hover em Teclas & Botões', id: 'UI_Button_Hover', file: 'Audio/Buttons/UI_Button_Hover.wav' },
  { event: 'Pressão de Tecla (Virtual / Físico)', id: 'UI_Item_Select', file: 'Audio/Inventory/UI_Item_Select.wav' },
  { event: 'Espaço / Clique Geral', id: 'UI_Button_Click', file: 'Audio/Buttons/UI_Button_Click.wav' },
  { event: 'Backspace / Clear / Voltar', id: 'UI_Back', file: 'Audio/Navigation/UI_Back.wav' },
  { event: 'Enter / Confirmar / New Game', id: 'UI_Confirm', file: 'Audio/Navigation/UI_Confirm.wav' },
  { event: 'Nome Vazio / Caractere Inválido', id: 'UI_Item_Reject', file: 'Audio/Inventory/UI_Item_Reject.wav' },
  { event: 'Transição entre Scenes (The Veins)', id: 'UI_Transition_*', file: 'Audio/TransitionCanvas/UI_Transition_*.wav' },
];

export const PlayerRegistrationProposal: React.FC<PlayerRegistrationProposalProps> = ({
  showGrid = false,
  showVeins = true,
  sessionPlayerName,
  hasActiveSave,
  onBackToMainMenu,
  onConfirmNewGame,
  onContinueExisting,
  onOpenSceneTab,
}) => {
  const [nameValue, setNameValue] = useState<string>('');
  const [maxChars, setMaxChars] = useState<number>(16);
  const [includeNumbers, setIncludeNumbers] = useState<boolean>(true);
  const [soundEnabled, setSoundEnabled] = useState<boolean>(true);
  const [physicalKbActive, setPhysicalKbActive] = useState<boolean>(true);
  const [pressedKey, setPressedKey] = useState<string | null>(null);
  const [feedback, setFeedback] = useState<{ text: string; tone: 'neutral' | 'error' | 'valid' }>({
    text: 'Introduza o nome utilizando o teclado temático MOLIMO ou o teclado físico.',
    tone: 'neutral',
  });
  const [tab, setTab] = useState<InspectorTab>('flow');
  const [transitionBanner, setTransitionBanner] = useState<string | null>(null);

  const audioRef = useRef<HTMLAudioElement | null>(null);
  const pulseTimerRef = useRef<number | null>(null);

  useEffect(() => {
    return () => {
      if (audioRef.current) {
        audioRef.current.pause();
        audioRef.current = null;
      }
      if (pulseTimerRef.current) {
        window.clearTimeout(pulseTimerRef.current);
      }
    };
  }, []);

  const playSfx = useCallback(
    (relPath: string, vol = 0.72) => {
      if (!soundEnabled) return;
      try {
        if (audioRef.current) {
          audioRef.current.pause();
        }
        const a = new Audio(`/MOLIMO_UI_SoundKit/Audio/${relPath}`);
        a.volume = vol;
        audioRef.current = a;
        void a.play().catch(() => {});
      } catch {
        // Ignore audio autoplay blocks cleanly
      }
    },
    [soundEnabled]
  );

  const triggerKeyPulse = useCallback((keyId: string) => {
    setPressedKey(keyId);
    if (pulseTimerRef.current) window.clearTimeout(pulseTimerRef.current);
    pulseTimerRef.current = window.setTimeout(() => setPressedKey(null), 140);
  }, []);

  const validateCandidate = useCallback(
    (candidate: string): { valid: boolean; message: string } => {
      const trimmed = candidate.trim();
      if (!trimmed) {
        return { valid: false, message: 'O nome não pode ficar vazio.' };
      }
      if (trimmed.length < 2) {
        return { valid: false, message: 'Introduza pelo menos 2 caracteres.' };
      }
      if (trimmed.length > maxChars) {
        return { valid: false, message: `O limite máximo é de ${maxChars} caracteres.` };
      }
      if (!/^[A-Z0-9 ]+$/.test(trimmed)) {
        return { valid: false, message: 'Apenas letras A–Z, dígitos 0–9 e espaços simples.' };
      }
      return { valid: true, message: `Pronto para iniciar partida como ${trimmed}.` };
    },
    [maxChars]
  );

  const handleCharacterInput = useCallback(
    (rawChar: string) => {
      const upper = rawChar.toUpperCase();
      const isAlpha = /^[A-Z]$/.test(upper);
      const isNum = /^[0-9]$/.test(upper);

      if (!isAlpha && !(includeNumbers && isNum)) {
        playSfx('Inventory/UI_Item_Reject.wav', 0.7);
        setFeedback({
          text: includeNumbers
            ? 'Caractere inválido. Utilize letras A–Z ou números 0–9.'
            : 'Caractere inválido. Apenas letras A–Z estão ativas.',
          tone: 'error',
        });
        return;
      }

      triggerKeyPulse(upper);

      setNameValue((prev) => {
        if (prev.length >= maxChars) {
          playSfx('Inventory/UI_Item_Reject.wav', 0.7);
          setFeedback({ text: `Limite máximo de ${maxChars} caracteres atingido.`, tone: 'error' });
          return prev;
        }
        playSfx('Inventory/UI_Item_Select.wav', 0.68);
        const next = prev + upper;
        const check = validateCandidate(next);
        setFeedback({ text: check.message, tone: check.valid ? 'valid' : 'neutral' });
        return next;
      });
    },
    [includeNumbers, maxChars, playSfx, triggerKeyPulse, validateCandidate]
  );

  const handleSpaceInput = useCallback(() => {
    triggerKeyPulse('SPACE');
    setNameValue((prev) => {
      if (prev.length === 0) {
        playSfx('Inventory/UI_Item_Reject.wav', 0.7);
        setFeedback({ text: 'O nome não pode começar com espaço.', tone: 'error' });
        return prev;
      }
      if (prev.endsWith(' ')) {
        playSfx('Inventory/UI_Item_Reject.wav', 0.7);
        setFeedback({ text: 'Evite espaços consecutivos.', tone: 'error' });
        return prev;
      }
      if (prev.length >= maxChars) {
        playSfx('Inventory/UI_Item_Reject.wav', 0.7);
        setFeedback({ text: `Limite máximo de ${maxChars} caracteres atingido.`, tone: 'error' });
        return prev;
      }
      playSfx('Buttons/UI_Button_Click.wav', 0.65);
      const next = prev + ' ';
      const check = validateCandidate(next);
      setFeedback({ text: check.message, tone: check.valid ? 'valid' : 'neutral' });
      return next;
    });
  }, [maxChars, playSfx, triggerKeyPulse, validateCandidate]);

  const handleBackspaceInput = useCallback(() => {
    triggerKeyPulse('BACKSPACE');
    playSfx('Navigation/UI_Back.wav', 0.72);
    setNameValue((prev) => {
      if (prev.length === 0) return prev;
      const next = prev.slice(0, -1);
      if (!next) {
        setFeedback({
          text: 'Introduza o nome utilizando o teclado temático MOLIMO ou o teclado físico.',
          tone: 'neutral',
        });
      } else {
        const check = validateCandidate(next);
        setFeedback({ text: check.message, tone: check.valid ? 'valid' : 'neutral' });
      }
      return next;
    });
  }, [playSfx, triggerKeyPulse, validateCandidate]);

  const handleClear = useCallback(() => {
    triggerKeyPulse('CLEAR');
    playSfx('Navigation/UI_Back.wav', 0.72);
    setNameValue('');
    setFeedback({ text: 'Campo limpo. Introduza um novo nome.', tone: 'neutral' });
  }, [playSfx, triggerKeyPulse]);

  const handleConfirmNewGame = useCallback(() => {
    triggerKeyPulse('CONFIRM');
    const check = validateCandidate(nameValue);
    if (!check.valid) {
      playSfx('Inventory/UI_Item_Reject.wav', 0.75);
      setFeedback({ text: check.message, tone: 'error' });
      return;
    }

    const finalName = nameValue.trim();
    playSfx('Navigation/UI_Confirm.wav', 0.85);
    setTransitionBanner(`Sessão iniciada para "${finalName}" · A carregar Loading -> GameplayUI...`);
    window.setTimeout(() => {
      setTransitionBanner(null);
      onConfirmNewGame(finalName);
    }, 650);
  }, [nameValue, onConfirmNewGame, playSfx, triggerKeyPulse, validateCandidate]);

  // Physical Keyboard Integration (A-Z, 0-9, Space, Backspace, Enter)
  useEffect(() => {
    if (!physicalKbActive) return;
    const onKeyDown = (e: KeyboardEvent) => {
      const target = e.target as HTMLElement | null;
      if (target && (target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || target.tagName === 'SELECT')) {
        return;
      }
      if (e.ctrlKey || e.metaKey || e.altKey) return;

      if (e.key === 'Backspace') {
        e.preventDefault();
        handleBackspaceInput();
      } else if (e.key === 'Enter') {
        e.preventDefault();
        handleConfirmNewGame();
      } else if (e.key === ' ') {
        e.preventDefault();
        handleSpaceInput();
      } else if (e.key.length === 1) {
        e.preventDefault();
        handleCharacterInput(e.key);
      }
    };

    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [physicalKbActive, handleBackspaceInput, handleCharacterInput, handleConfirmNewGame, handleSpaceInput]);

  const validation = validateCandidate(nameValue);

  const keyClass = (keyId: string, isPrimary = false) => {
    const isPressed = pressedKey === keyId;
    if (isPrimary) {
      return `font-pixel px-4 h-10 text-xs font-bold tracking-wider whitespace-nowrap shrink-0 cursor-pointer transition-transform duration-100 ${
        isPressed
          ? 'translate-y-[2px] bg-[#E8CD8A] text-[#110F0D] shadow-[inset_0_2px_0_0_#7A5A32,0_0_0_2px_#0A0807]'
          : 'bg-[#C99E4C] text-[#110F0D] shadow-[inset_0_2px_0_0_#F4EFE4,inset_-2px_-2px_0_0_#7A5A32,0_0_0_2px_#0A0807,0_2px_0_0_#0A0807] hover:bg-[#E8CD8A]'
      }`;
    }
    return `font-pixel h-10 px-2.5 text-xs tracking-wider whitespace-nowrap shrink-0 cursor-pointer transition-transform duration-100 ${
      isPressed
        ? 'translate-y-[2px] bg-[#26211B] text-[#E8CD8A] shadow-[inset_0_0_0_2px_#E8CD8A,0_0_0_2px_#0A0807]'
        : 'bg-[#1D1915] text-[#F4EFE4] shadow-[inset_0_2px_0_0_#7A5A32,inset_0_0_0_2px_#5E4B38,0_0_0_2px_#0A0807,0_2px_0_0_#0A0807] hover:bg-[#26211B] hover:text-[#E8CD8A]'
    }`;
  };

  return (
    <div className="space-y-6">
      {/* Section Header & Controls */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">Player Registration — Teclado Temático & Fluxo de Sessão</h3>
          <p className="text-sm text-[#A89B82]">
            Protótipo funcional integrado com áudio real do Sound Kit, validação de nome e entrada simultânea por rato e teclado físico.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => setPhysicalKbActive((v) => !v)}
            className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
              physicalKbActive
                ? 'bg-[#5B6E43] text-[#F4EFE4] shadow-[inset_0_2px_0_0_#7B9456,0_0_0_2px_#0A0807]'
                : 'bg-[#26211B] text-[#A89B82] shadow-[inset_0_0_0_2px_#5E4B38]'
            }`}
          >
            {physicalKbActive ? 'Teclado Físico: Ativo' : 'Teclado Físico: Pausado'}
          </button>

          <button
            type="button"
            onClick={() => setIncludeNumbers((v) => !v)}
            className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
              includeNumbers
                ? 'bg-[#26211B] text-[#E8CD8A] shadow-[inset_0_0_0_2px_#C99E4C]'
                : 'bg-[#1A1714] text-[#A89B82] shadow-[inset_0_0_0_2px_#5E4B38]'
            }`}
          >
            {includeNumbers ? 'Números 0–9: Visíveis' : 'Números 0–9: Ocultos'}
          </button>

          <button
            type="button"
            onClick={() => setSoundEnabled((v) => !v)}
            className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
              soundEnabled
                ? 'bg-[#26211B] text-[#E8CD8A] shadow-[inset_0_0_0_2px_#C99E4C]'
                : 'bg-[#1A1714] text-[#A89B82] shadow-[inset_0_0_0_2px_#5E4B38]'
            }`}
          >
            {soundEnabled ? 'SFX Teclas: Ativo' : 'SFX Teclas: Silenciado'}
          </button>

          <div className="flex items-center gap-1 bg-[#161310] p-1 shadow-[inset_0_0_0_2px_#3E3429]">
            {[12, 16, 20].map((lim) => (
              <button
                key={lim}
                type="button"
                onClick={() => {
                  setMaxChars(lim);
                  setNameValue((prev) => prev.slice(0, lim));
                }}
                className={`font-mono px-2 py-1 text-xs cursor-pointer ${
                  maxChars === lim ? 'bg-[#C99E4C] text-[#110F0D] font-bold' : 'text-[#D6CCB8] hover:text-[#F4EFE4]'
                }`}
              >
                Max {lim}
              </button>
            ))}
          </div>
        </div>
      </div>

      {/* Main Interactive Unity Scene Viewport Mockup */}
      <PixelPanel variant="ancestral" className="overflow-hidden">
        <div className="relative w-full min-h-[560px] bg-[#110F0D] p-4 sm:p-8 flex items-center justify-center overflow-hidden">
          {showVeins && <VeinsOverlay opacity={0.095} offsetX={16} offsetY={24} className="z-0" />}
          {showGrid && <div className="absolute inset-0 pixel-grid-overlay pointer-events-none z-20" />}

          {/* Registration Royal Frame */}
          <div className="relative z-10 w-full max-w-[820px] bg-[#161310]/95 p-5 sm:p-7 shadow-[inset_0_2px_0_0_#C99E4C,inset_0_-2px_0_0_#7A5A32,inset_2px_0_0_0_#7A5A32,inset_-2px_0_0_0_#7A5A32,0_0_0_2px_#0A0807,0_6px_0_0_#0A0807]">
            {showVeins && <VeinsOverlay opacity={0.075} offsetX={36} offsetY={18} className="z-0" />}
            <span className="absolute top-1.5 left-1.5 opacity-80 pointer-events-none">
              <PixelCornerOrnament corner="tl" size={14} />
            </span>
            <span className="absolute top-1.5 right-1.5 opacity-80 pointer-events-none">
              <PixelCornerOrnament corner="tr" size={14} />
            </span>

            <div className="relative z-10 space-y-5">
              {/* Header */}
              <div className="text-center space-y-1.5">
                <h2 className="font-pixel text-2xl sm:text-3xl font-bold text-[#E8CD8A] tracking-[0.18em]">
                  PLAYER REGISTRATION
                </h2>
                <div className="flex justify-center">
                  <PixelMenuDivider width={240} />
                </div>
                <p className="font-pixel text-xs sm:text-sm text-[#D6CCB8] tracking-[0.22em]">
                  ENTER YOUR NAME
                </p>
              </div>

              {/* Input Box + Counter + Clear */}
              <div className="flex flex-col sm:flex-row items-stretch sm:items-center gap-3">
                <div className="flex-1 bg-[#110F0D] px-4 py-3 shadow-[inset_0_0_0_2px_#5E4B38,0_0_0_2px_#0A0807] flex items-center justify-between gap-4">
                  <div className="font-pixel text-xl sm:text-2xl tracking-[0.14em] text-[#F4EFE4] min-h-[32px] flex items-center overflow-x-auto">
                    {nameValue ? (
                      <span>{nameValue}</span>
                    ) : (
                      <span className="text-[#7A6E5B]">NOME DA GUARDIÃ</span>
                    )}
                    <span className="inline-block w-2.5 h-6 bg-[#E8CD8A] ml-1.5 animate-pulse" aria-hidden="true" />
                  </div>

                  <span
                    className={`font-mono text-xs sm:text-sm tabular-nums shrink-0 ${
                      nameValue.length >= maxChars ? 'text-[#C98A32]' : 'text-[#E8CD8A]'
                    }`}
                  >
                    {nameValue.length} / {maxChars}
                  </span>
                </div>

                <PixelButton
                  variant="secondary"
                  size="md"
                  onClick={handleClear}
                  className="sm:w-[120px]"
                >
                  CLEAR
                </PixelButton>
              </div>

              {/* Validation Feedback */}
              <div
                className={`text-center text-xs font-pixel tracking-wide ${
                  feedback.tone === 'error'
                    ? 'text-[#E07A68]'
                    : feedback.tone === 'valid'
                    ? 'text-[#7B9456]'
                    : 'text-[#D6CCB8]'
                }`}
              >
                {feedback.text}
              </div>

              {/* MOLIMO Virtual Keyboard */}
              <div className="relative bg-[#14110E] p-3 sm:p-4 shadow-[inset_0_0_0_2px_#3E3429,0_0_0_2px_#0A0807] space-y-2">
                {includeNumbers && (
                  <div className="flex flex-wrap justify-center gap-1.5">
                    {KEY_ROWS_NUM.map((k) => (
                      <button
                        key={k}
                        type="button"
                        onMouseEnter={() => playSfx('Buttons/UI_Button_Hover.wav', 0.35)}
                        onClick={() => handleCharacterInput(k)}
                        className={`${keyClass(k)} w-9 sm:w-11 font-mono`}
                      >
                        {k}
                      </button>
                    ))}
                  </div>
                )}

                {KEY_ROWS_ALPHA.map((row, idx) => (
                  <div key={idx} className="flex flex-wrap justify-center gap-1.5">
                    {row.map((k) => (
                      <button
                        key={k}
                        type="button"
                        onMouseEnter={() => playSfx('Buttons/UI_Button_Hover.wav', 0.35)}
                        onClick={() => handleCharacterInput(k)}
                        className={`${keyClass(k)} w-9 sm:w-11`}
                      >
                        {k}
                      </button>
                    ))}
                  </div>
                ))}

                {/* Action Keys Row */}
                <div className="flex flex-wrap justify-center gap-2 pt-1.5">
                  <button
                    type="button"
                    onMouseEnter={() => playSfx('Buttons/UI_Button_Hover.wav', 0.35)}
                    onClick={handleSpaceInput}
                    className={`${keyClass('SPACE')} min-w-[140px] sm:min-w-[200px]`}
                  >
                    SPACE
                  </button>
                  <button
                    type="button"
                    onMouseEnter={() => playSfx('Buttons/UI_Button_Hover.wav', 0.35)}
                    onClick={handleBackspaceInput}
                    className={`${keyClass('BACKSPACE')} min-w-[108px] text-[#E8CD8A]`}
                  >
                    BACKSPACE
                  </button>
                  <button
                    type="button"
                    onMouseEnter={() => playSfx('Buttons/UI_Button_Hover.wav', 0.35)}
                    onClick={handleConfirmNewGame}
                    className={`${keyClass('CONFIRM', true)} min-w-[136px]`}
                  >
                    ENTER / CONFIRM
                  </button>
                </div>
              </div>

              {/* Bottom Navigation Row: BACK + NEW GAME */}
              <div className="flex flex-wrap items-center justify-between gap-4 pt-1">
                <PixelButton
                  variant="secondary"
                  size="md"
                  onClick={() => {
                    playSfx('Navigation/UI_Back.wav', 0.72);
                    onBackToMainMenu();
                  }}
                >
                  BACK TO MAIN MENU
                </PixelButton>

                <PixelButton
                  variant="primary"
                  size="md"
                  disabled={!validation.valid}
                  onClick={handleConfirmNewGame}
                >
                  NEW GAME
                </PixelButton>
              </div>
            </div>
          </div>

          {/* Brief Transition Feedback Overlay */}
          {transitionBanner && (
            <div className="absolute inset-0 z-30 bg-[#110F0D]/90 flex flex-col items-center justify-center gap-3 p-6 text-center">
              <VeinsOverlay opacity={0.22} offsetX={12} offsetY={12} />
              <div className="relative z-10 space-y-2">
                <PixelCrestEmblem size={42} className="mx-auto" />
                <div className="font-pixel text-lg text-[#E8CD8A]">{transitionBanner}</div>
              </div>
            </div>
          )}
        </div>
      </PixelPanel>

      {/* Unity 6.5 Technical Flow, Meta Integrity & Audio Inspector */}
      <PixelPanel variant="royal" veins={showVeins} veinsOpacity={0.07} veinsOffset={[22, 14]} className="p-5 md:p-6">
        <div className="flex flex-wrap items-center justify-between gap-4 pb-4 border-b-2 border-[#26211B]">
          <div className="flex flex-wrap items-center gap-1.5">
            {[
              { id: 'flow' as InspectorTab, label: 'Fluxo das 4 Scenes & Sessão' },
              { id: 'integrity' as InspectorTab, label: 'Metas, GUIDs & Build Profiles' },
              { id: 'audio' as InspectorTab, label: 'Integração Sonora (Reutilizada)' },
            ].map((item) => (
              <button
                key={item.id}
                type="button"
                onClick={() => setTab(item.id)}
                className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
                  tab === item.id
                    ? 'bg-[#C99E4C] text-[#110F0D] font-bold'
                    : 'bg-[#26211B] text-[#D6CCB8] hover:text-[#F4EFE4]'
                }`}
              >
                {item.label}
              </button>
            ))}
          </div>

          <div className="text-xs font-mono text-[#E8CD8A] tabular-nums">
            Sessão Ativa: {hasActiveSave && sessionPlayerName ? `${sessionPlayerName} (Continue Ativo)` : 'Sem partida iniciada'}
          </div>
        </div>

        {tab === 'flow' && (
          <div className="pt-5 space-y-4">
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-3">
              {SCENE_BUILD_PROFILES.map((sc) => (
                <div key={sc.name} className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-1.5">
                  <div className="font-mono text-xs text-[#C99E4C]">Build Index {sc.index}</div>
                  <div className="font-pixel text-sm text-[#F4EFE4]">{sc.name}</div>
                  <div className="text-xs text-[#A89B82] leading-snug">{sc.role}</div>
                  <div className="text-[11px] font-mono text-[#D6CCB8]/85 pt-1">{sc.controllers}</div>
                </div>
              ))}
            </div>

            <PixelDivider />

            <div className="flex flex-wrap items-center justify-between gap-3">
              <div className="text-xs text-[#D6CCB8]">
                Teste a navegação entre módulos: <strong>NEW GAME</strong> abre o Registo; após confirmar, <strong>CONTINUE</strong> salta diretamente para Loading / Gameplay UI.
              </div>
              <div className="flex flex-wrap items-center gap-2">
                <PixelButton size="sm" variant="secondary" onClick={() => onOpenSceneTab('main_menu')}>
                  MainMenu
                </PixelButton>
                <PixelButton size="sm" variant="secondary" disabled={!hasActiveSave} onClick={onContinueExisting}>
                  Simular Continue
                </PixelButton>
                <PixelButton size="sm" variant="secondary" onClick={() => onOpenSceneTab('loading')}>
                  Loading
                </PixelButton>
                <PixelButton size="sm" variant="secondary" onClick={() => onOpenSceneTab('hud')}>
                  Gameplay UI (HUD)
                </PixelButton>
              </div>
            </div>
          </div>
        )}

        {tab === 'integrity' && (
          <div className="pt-5 space-y-4">
            <div className="grid grid-cols-2 md:grid-cols-4 gap-3">
              <div className="bg-[#14110E] p-3.5 shadow-[inset_0_0_0_2px_#3E3429]">
                <div className="text-xs text-[#A89B82]">Ficheiros .meta Únicos</div>
                <div className="font-mono text-lg font-bold text-[#E8CD8A] tabular-nums">288 GUIDs</div>
              </div>
              <div className="bg-[#14110E] p-3.5 shadow-[inset_0_0_0_2px_#3E3429]">
                <div className="text-xs text-[#A89B82]">Scenes & Prefabs</div>
                <div className="font-mono text-lg font-bold text-[#F4EFE4] tabular-nums">4 Scenes · 15 Prefabs</div>
              </div>
              <div className="bg-[#14110E] p-3.5 shadow-[inset_0_0_0_2px_#3E3429]">
                <div className="text-xs text-[#A89B82]">GUIDs Duplicados</div>
                <div className="font-mono text-lg font-bold text-[#7B9456] tabular-nums">0 Duplicados</div>
              </div>
              <div className="bg-[#14110E] p-3.5 shadow-[inset_0_0_0_2px_#3E3429]">
                <div className="text-xs text-[#A89B82]">Refs Quebradas</div>
                <div className="font-mono text-lg font-bold text-[#7B9456] tabular-nums">0 Quebradas</div>
              </div>
            </div>
            <p className="text-xs text-[#A89B82] leading-relaxed">
              Todos os GUIDs originais foram preservados, incluindo a reparação de <code className="font-mono text-[#E8CD8A]">MolimoItemSO.cs.meta</code> (<code className="font-mono">66a4522c22135416950bbfff9a8b56d3</code>) para resolver integralmente os 9 ScriptableObjects em <code className="font-mono">ScriptableObjects/Items/</code>. As 4 Scenes encontram-se registadas em <code className="font-mono text-[#E8CD8A]">ProjectSettings/EditorBuildSettings.asset</code> e suportam reconstrução direta em Unity 6.5 via <code className="font-mono text-[#E8CD8A]">Molimo &gt; Build Flow</code>.
            </p>
          </div>
        )}

        {tab === 'audio' && (
          <div className="pt-5 overflow-x-auto">
            <table className="w-full text-left text-xs border-collapse">
              <thead>
                <tr className="border-b-2 border-[#26211B] text-[#E8CD8A] font-pixel">
                  <th className="py-2 pr-4">Interação</th>
                  <th className="py-2 pr-4">UISoundId</th>
                  <th className="py-2">Asset Reutilizado (Zero Duplicados)</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#26211B] text-[#D6CCB8]">
                {AUDIO_REUSE_MAP.map((row) => (
                  <tr key={row.event}>
                    <td className="py-2 pr-4 text-[#F4EFE4]">{row.event}</td>
                    <td className="py-2 pr-4 font-mono text-[#C99E4C]">{row.id}</td>
                    <td className="py-2 font-mono text-[#A89B82]">{row.file}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </PixelPanel>
    </div>
  );
};
