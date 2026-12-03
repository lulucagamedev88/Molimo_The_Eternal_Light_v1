/**
 * @license
 * SPDX-License-Identifier: Apache-2.0
 */

import React, { useState } from 'react';
import { HudProposal } from './components/HudProposal';
import { MainMenuProposal } from './components/MainMenuProposal';
import { PlayerRegistrationProposal } from './components/PlayerRegistrationProposal';
import { LoadingScreenProposal } from './components/LoadingScreenProposal';
import { WorldMapProposal } from './components/WorldMapProposal';
import { TransitionCanvasProposal } from './components/TransitionCanvasProposal';
import { SoundKitProposal } from './components/SoundKitProposal';
import { InventoryProposal } from './components/InventoryProposal';
import { EquipmentProposal } from './components/EquipmentProposal';
import { ShopProposal } from './components/ShopProposal';
import { PaletteAndComponents } from './components/PaletteAndComponents';
import { UnityPackageHub } from './components/UnityPackageHub';
import { PixelButton, PixelDivider, PixelPanel } from './components/PixelFrame';
import { PixelCrestEmblem } from './components/PixelSprites';
import { VeinsOverlay } from './components/VeinsOverlay';

type SectionView =
  | 'all'
  | 'main_menu'
  | 'registration'
  | 'loading'
  | 'world_map'
  | 'transitions'
  | 'sound_kit'
  | 'unity'
  | 'hud'
  | 'inventory'
  | 'equipment'
  | 'shop'
  | 'system';

const SECTION_TABS: { id: SectionView; label: string }[] = [
  { id: 'all', label: 'Visão Completa' },
  { id: 'main_menu', label: 'Main Menu' },
  { id: 'registration', label: 'Player Registration' },
  { id: 'loading', label: 'Loading Screen' },
  { id: 'world_map', label: 'World Map' },
  { id: 'transitions', label: 'Transition Canvas' },
  { id: 'sound_kit', label: 'Sound Kit (SFX)' },
  { id: 'hud', label: 'HUD' },
  { id: 'inventory', label: 'Inventário' },
  { id: 'equipment', label: 'Equipamento' },
  { id: 'shop', label: 'Loja' },
  { id: 'system', label: 'Paleta & Bordas' },
  { id: 'unity', label: 'Pacote Unity 6.5' },
];

export default function App() {
  const [activeView, setActiveView] = useState<SectionView>('registration');
  const [sessionPlayerName, setSessionPlayerName] = useState<string>('');
  const [sessionHasSave, setSessionHasSave] = useState<boolean>(false);
  const [showGrid, setShowGrid] = useState(false);
  const [showVeins, setShowVeins] = useState(true);
  const [reviewModalOpen, setReviewModalOpen] = useState(false);
  const [approvedPillars, setApprovedPillars] = useState<Record<string, boolean>>({
    hud: true,
    inventory: true,
    equipment: true,
    shop: true,
    palette: true,
    borders: true,
  });

  const togglePillar = (key: string) => {
    setApprovedPillars((prev) => ({ ...prev, [key]: !prev[key] }));
  };

  const scrollToSection = (view: SectionView, anchorId?: string) => {
    setActiveView(view);
    if (view === 'all' && anchorId) {
      requestAnimationFrame(() => {
        document.getElementById(anchorId)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
      });
    }
  };

  return (
    <div className="min-h-screen bg-[#110F0D] text-[#F4EFE4] flex flex-col relative">
      {showVeins && (
        <div className="fixed inset-0 pointer-events-none z-0">
          <VeinsOverlay opacity={0.04} offsetX={16} offsetY={28} />
        </div>
      )}
      {/* Top Bar: Strict 3-Zone Contract */}
      <header className="sticky top-0 z-40 bg-[#110F0D]/95 backdrop-blur-xs border-b-2 border-[#26211B]">
        <div className="max-w-[1280px] mx-auto px-4 sm:px-6 h-16 flex items-center justify-between gap-8">
          {/* Zone 1: Single Brand Wordmark */}
          <a
            href="#top"
            onClick={(e) => {
              e.preventDefault();
              setActiveView('all');
              window.scrollTo({ top: 0, behavior: 'smooth' });
            }}
            className="font-pixel text-xl font-bold tracking-wider text-[#E8CD8A] whitespace-nowrap shrink-0"
          >
            MOLIMO
          </a>

          {/* Zone 2: 5 Concise Single-Line Nav Links */}
          <nav className="hidden md:flex items-center gap-6 text-sm text-[#D6CCB8]" aria-label="Navegação principal">
            <button
              type="button"
              onClick={() => scrollToSection('main_menu')}
              className={`hover:text-[#F4EFE4] hover:underline underline-offset-4 whitespace-nowrap shrink-0 cursor-pointer ${
                activeView === 'main_menu' ? 'text-[#E8CD8A] underline' : ''
              }`}
            >
              Main Menu
            </button>
            <button
              type="button"
              onClick={() => scrollToSection('registration')}
              className={`hover:text-[#F4EFE4] hover:underline underline-offset-4 whitespace-nowrap shrink-0 cursor-pointer ${
                activeView === 'registration' ? 'text-[#E8CD8A] underline' : ''
              }`}
            >
              Registration
            </button>
            <button
              type="button"
              onClick={() => scrollToSection('world_map')}
              className={`hover:text-[#F4EFE4] hover:underline underline-offset-4 whitespace-nowrap shrink-0 cursor-pointer ${
                activeView === 'world_map' ? 'text-[#E8CD8A] underline' : ''
              }`}
            >
              World Map
            </button>
            <button
              type="button"
              onClick={() => scrollToSection('sound_kit')}
              className={`hover:text-[#F4EFE4] hover:underline underline-offset-4 whitespace-nowrap shrink-0 cursor-pointer ${
                activeView === 'sound_kit' ? 'text-[#E8CD8A] underline' : ''
              }`}
            >
              Sound Kit
            </button>
            <button
              type="button"
              onClick={() => scrollToSection('hud')}
              className={`hover:text-[#F4EFE4] hover:underline underline-offset-4 whitespace-nowrap shrink-0 cursor-pointer ${
                activeView === 'hud' ? 'text-[#E8CD8A] underline' : ''
              }`}
            >
              HUD
            </button>
          </nav>

          {/* Zone 3: 1 Primary Action */}
          <div className="shrink-0">
            <PixelButton size="sm" variant="primary" onClick={() => setReviewModalOpen(true)}>
              Validar Pacote
            </PixelButton>
          </div>
        </div>
      </header>

      <main id="top" className="flex-1 max-w-[1280px] w-full mx-auto px-4 sm:px-6 py-10 md:py-14 space-y-12">
        {/* Hero Art Direction Header */}
        <section className="space-y-6">
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-8 items-center">
            <div className="lg:col-span-8 space-y-4">
              <div className="text-xs font-mono text-[#C99E4C] tracking-wide">
                Pacote Unity 6.5 · Namespace MolimoByLulucaGameDev · Pixel Art UI Kit
              </div>
              <h1 className="font-pixel text-3xl sm:text-4xl lg:text-5xl font-bold text-[#F4EFE4] leading-tight text-balance">
                MOLIMO — A Luz Eterna
              </h1>
              <p className="text-base text-[#D6CCB8] max-w-2xl leading-relaxed">
                Pacote nativo completo para Unity 6.5 (uGUI + TextMeshPro) com 94 sprites PNG individuais, 46 efeitos sonoros WAV, 4 Scenes oficiais, 15 Prefabs, registo do jogador com teclado virtual e físico, 288 ficheiros .meta preservados e Build Profiles prontos.
              </p>
            </div>

            {/* Right: Royal Identity Pillar Card */}
            <div className="lg:col-span-4">
              <PixelPanel
                variant="royal"
                veins={showVeins}
                veinsOpacity={0.09}
                veinsOffset={[35, 18]}
                className="p-5 bg-[#161310]"
              >
                <div className="flex items-center gap-4">
                  <div className="w-14 h-14 bg-[#110F0D] shadow-[inset_0_0_0_2px_#C99E4C] flex items-center justify-center shrink-0">
                    <PixelCrestEmblem size={38} />
                  </div>
                  <div className="space-y-1">
                    <div className="font-pixel text-sm text-[#E8CD8A]">Identidade da Guardiã</div>
                    <div className="text-xs text-[#A89B82] leading-snug">
                      Nobreza, herança espiritual e aço cerimonial em proporção cromática 60-30-10.
                    </div>
                  </div>
                </div>
              </PixelPanel>
            </div>
          </div>

          {/* Workspace Toolbar: Section Filter + Pixel Grid & Veins Inspector Toggles */}
          <div className="flex flex-wrap items-center justify-between gap-4 pt-4 border-t-2 border-[#26211B]">
            <div className="flex flex-wrap items-center gap-1.5 bg-[#161310] p-1.5 shadow-[inset_0_0_0_2px_#3E3429]">
              {SECTION_TABS.map((tab) => {
                const active = activeView === tab.id;
                return (
                  <button
                    key={tab.id}
                    type="button"
                    onClick={() => setActiveView(tab.id)}
                    className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 transition-colors cursor-pointer ${
                      active
                        ? 'bg-[#C99E4C] text-[#110F0D] font-bold'
                        : 'text-[#D6CCB8] hover:text-[#F4EFE4] hover:bg-[#26211B]'
                    }`}
                  >
                    {tab.label}
                  </button>
                );
              })}
            </div>

            <div className="flex flex-wrap items-center gap-2">
              <button
                type="button"
                onClick={() => setShowVeins((v) => !v)}
                aria-pressed={showVeins}
                className={`font-pixel px-3.5 py-2 text-xs whitespace-nowrap shrink-0 cursor-pointer transition-colors ${
                  showVeins
                    ? 'bg-[#26211B] text-[#E8CD8A] shadow-[inset_0_0_0_2px_#C99E4C]'
                    : 'bg-[#1A1714] text-[#A89B82] hover:text-[#F4EFE4] shadow-[inset_0_0_0_2px_#5E4B38]'
                }`}
              >
                {showVeins ? 'Veias do Reino: Ativas' : 'Veias do Reino: Ocultas'}
              </button>

              <button
                type="button"
                onClick={() => setShowGrid((g) => !g)}
                aria-pressed={showGrid}
                className={`font-pixel px-3.5 py-2 text-xs whitespace-nowrap shrink-0 cursor-pointer transition-colors ${
                  showGrid
                    ? 'bg-[#26211B] text-[#E8CD8A] shadow-[inset_0_0_0_2px_#E8CD8A]'
                    : 'bg-[#1A1714] text-[#A89B82] hover:text-[#F4EFE4] shadow-[inset_0_0_0_2px_#5E4B38]'
                }`}
              >
                {showGrid ? 'Ocultar Grade 4px' : 'Inspecionar Grade 4px'}
              </button>
            </div>
          </div>
        </section>

        {/* Active Art Direction & Unity Package Modules */}
        <div className="space-y-16 relative z-10">
          {(activeView === 'all' || activeView === 'main_menu') && (
            <section id="sec-main-menu">
              <MainMenuProposal
                showGrid={showGrid}
                showVeins={showVeins}
                onOpenHud={() => setActiveView('hud')}
                onOpenLoading={() => setActiveView('loading')}
                externalHasSave={sessionHasSave}
                externalPlayerName={sessionPlayerName}
                onStartNewGame={() => setActiveView('registration')}
                onContinueGame={() => setActiveView('loading')}
                onToggleExternalSave={() => {
                  setSessionHasSave((prev) => {
                    const next = !prev;
                    if (next && !sessionPlayerName) {
                      setSessionPlayerName('Kim');
                    } else if (!next) {
                      setSessionPlayerName('');
                    }
                    return next;
                  });
                }}
              />
            </section>
          )}

          {(activeView === 'all' || activeView === 'registration') && (
            <section id="sec-registration">
              <PlayerRegistrationProposal
                showGrid={showGrid}
                showVeins={showVeins}
                sessionPlayerName={sessionPlayerName}
                hasActiveSave={sessionHasSave}
                onBackToMainMenu={() => setActiveView('main_menu')}
                onConfirmNewGame={(playerName) => {
                  setSessionPlayerName(playerName);
                  setSessionHasSave(true);
                  setActiveView('loading');
                }}
                onContinueExisting={() => setActiveView('loading')}
                onOpenSceneTab={(view) => setActiveView(view)}
              />
            </section>
          )}

          {(activeView === 'all' || activeView === 'loading') && (
            <section id="sec-loading">
              <LoadingScreenProposal showGrid={showGrid} showVeins={showVeins} />
            </section>
          )}

          {(activeView === 'all' || activeView === 'world_map') && (
            <section id="sec-world-map">
              <WorldMapProposal showGrid={showGrid} showVeins={showVeins} />
            </section>
          )}

          {(activeView === 'all' || activeView === 'transitions') && (
            <section id="sec-transitions">
              <TransitionCanvasProposal showGrid={showGrid} showVeins={showVeins} />
            </section>
          )}

          {(activeView === 'all' || activeView === 'sound_kit') && (
            <section id="sec-sound-kit">
              <SoundKitProposal showVeins={showVeins} />
            </section>
          )}

          {(activeView === 'all' || activeView === 'unity') && (
            <section id="sec-unity">
              <UnityPackageHub showVeins={showVeins} />
            </section>
          )}

          {(activeView === 'all' || activeView === 'hud') && (
            <section id="sec-hud">
              <HudProposal showGrid={showGrid} showVeins={showVeins} />
            </section>
          )}

          {(activeView === 'all' || activeView === 'inventory') && (
            <section id="sec-inventory">
              <InventoryProposal showGrid={showGrid} showVeins={showVeins} />
            </section>
          )}

          {(activeView === 'all' || activeView === 'equipment') && (
            <section id="sec-equipment">
              <EquipmentProposal showGrid={showGrid} showVeins={showVeins} />
            </section>
          )}

          {(activeView === 'all' || activeView === 'shop') && (
            <section id="sec-shop">
              <ShopProposal showGrid={showGrid} showVeins={showVeins} />
            </section>
          )}

          {(activeView === 'all' || activeView === 'system') && (
            <section id="sec-system">
              <PaletteAndComponents showGrid={showGrid} showVeins={showVeins} />
            </section>
          )}
        </div>
      </main>

      {/* Clean Quiet Footer */}
      <footer className="border-t-2 border-[#26211B] bg-[#110F0D] mt-16">
        <div className="max-w-[1280px] mx-auto px-4 sm:px-6 py-6 flex flex-wrap items-center justify-between gap-4 text-xs text-[#A89B82]">
          <span className="font-pixel text-[#D6CCB8]">MOLIMO — A Luz Eterna · Unity 6.5 UI Kit (MolimoByLulucaGameDev)</span>
          <span>Assets PNG individuais · Scripts C# · ScriptableObjects · Prefab &amp; Scene Builder</span>
        </div>
      </footer>

      {/* Art Direction Sign-Off Checklist Modal */}
      {reviewModalOpen && (
        <div
          className="fixed inset-0 z-50 bg-[#0A0807]/85 flex items-center justify-center p-4"
          role="dialog"
          aria-modal="true"
          aria-labelledby="review-title"
        >
          <PixelPanel
            variant="ancestral"
            veins={showVeins}
            veinsOpacity={0.08}
            veinsOffset={[45, 22]}
            className="w-full max-w-lg p-6 bg-[#1A1714]"
          >
            <div className="flex items-center justify-between gap-4">
              <h2 id="review-title" className="font-pixel text-xl text-[#E8CD8A]">
                Checklist de Direção Artística
              </h2>
              <button
                type="button"
                onClick={() => setReviewModalOpen(false)}
                className="font-pixel text-xs text-[#A89B82] hover:text-[#F4EFE4] cursor-pointer"
              >
                Fechar [X]
              </button>
            </div>

            <PixelDivider className="my-4" />

            <p className="text-sm text-[#D6CCB8] mb-4 leading-relaxed">
              Valide os seis pilares visuais antes de avançarmos para a implementação completa do UI Kit exportável:
            </p>

            <div className="space-y-2.5">
              {[
                { key: 'hud', label: '01. Composição do HUD sobre o cenário 2D Top-down' },
                { key: 'inventory', label: '02. Grelha do Inventário e inspetor de itens' },
                { key: 'equipment', label: '03. Diagrama simbólico de Equipamento e relíquias' },
                { key: 'shop', label: '04. Balcão da Loja e janela de confirmação' },
                { key: 'palette', label: '05. Paleta cromática (Marfim, Ouro Antigo, Bronze, Basalto)' },
                { key: 'borders', label: '06. Bordas chanfradas, botões e ornamentos Pixel Art' },
              ].map((item) => {
                const checked = approvedPillars[item.key];
                return (
                  <button
                    key={item.key}
                    type="button"
                    onClick={() => togglePillar(item.key)}
                    className="w-full flex items-center justify-between gap-3 px-3.5 py-2.5 bg-[#14110E] shadow-[inset_0_0_0_2px_#3E3429] hover:shadow-[inset_0_0_0_2px_#C99E4C] text-left cursor-pointer"
                  >
                    <span className="text-xs text-[#F4EFE4]">{item.label}</span>
                    <span
                      className={`font-pixel text-xs px-2 py-0.5 ${
                        checked ? 'bg-[#5B6E43] text-[#F4EFE4]' : 'bg-[#26211B] text-[#A89B82]'
                      }`}
                    >
                      {checked ? 'Aprovado' : 'Rever'}
                    </span>
                  </button>
                );
              })}
            </div>

            <div className="mt-6 flex items-center justify-end gap-3">
              <PixelButton variant="secondary" size="sm" onClick={() => setReviewModalOpen(false)}>
                Continuar Análise
              </PixelButton>
              <PixelButton variant="primary" size="sm" onClick={() => setReviewModalOpen(false)}>
                Concluir Revisão
              </PixelButton>
            </div>
          </PixelPanel>
        </div>
      )}
    </div>
  );
}
