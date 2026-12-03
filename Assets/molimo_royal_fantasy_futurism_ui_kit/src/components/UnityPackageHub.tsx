import React, { useState } from 'react';
import { PixelButton, PixelDivider, PixelPanel } from './PixelFrame';
import { PixelAurumCoin, PixelCrestEmblem } from './PixelSprites';

type HubTab = 'assets' | 'scripts' | 'setup';

const EXPORTED_ASSETS = [
  { name: 'panel_simple_bg.png', category: 'Panels', dims: '24×24', border: '6, 6, 6, 6', usage: 'Image (Sliced) · Nível 1' },
  { name: 'panel_royal_bg.png', category: 'Panels', dims: '32×32', border: '8, 8, 8, 8', usage: 'Image (Sliced) · Moldura Real' },
  { name: 'panel_ancestral_bg.png', category: 'Panels', dims: '40×40', border: '10, 10, 10, 10', usage: 'Image (Sliced) · Janelas Principais' },
  { name: 'panel_chamber_dark.png', category: 'Panels', dims: '24×24', border: '6, 6, 6, 6', usage: 'Image (Sliced) · Grelhas e Listas' },
  { name: 'panel_inspector_inset.png', category: 'Panels', dims: '24×24', border: '6, 6, 6, 6', usage: 'Image (Sliced) · Inspetor Lateral' },
  { name: 'window_confirm_bg.png', category: 'Windows', dims: '40×40', border: '10, 10, 10, 10', usage: 'Image (Sliced) · Modal Confirmação' },
  { name: 'tooltip_bg.png', category: 'Tooltips', dims: '24×24', border: '6, 6, 6, 6', usage: 'Image (Sliced) · Tooltip Flutuante' },
  { name: 'border_royal_frame.png', category: 'Borders', dims: '32×32', border: '6, 6, 6, 6', usage: 'Image (Sliced) · Aro Transparente' },
  { name: 'btn_primary_normal/hover/pressed/disabled.png', category: 'Buttons', dims: '24×16', border: '5, 5, 5, 5', usage: 'Button SpriteSwap (4 estados)' },
  { name: 'btn_secondary_normal/hover/pressed.png', category: 'Buttons', dims: '24×16', border: '5, 5, 5, 5', usage: 'Button SpriteSwap (3 estados)' },
  { name: 'btn_danger_normal/hover/pressed.png', category: 'Buttons', dims: '24×16', border: '5, 5, 5, 5', usage: 'Button SpriteSwap (3 estados)' },
  { name: 'tab_active.png / tab_inactive.png', category: 'Buttons', dims: '20×14', border: '4, 4, 4, 4', usage: 'Abas de Filtro & Loja' },
  { name: 'slot_common / slot_noble / slot_sacred.png', category: 'Inventory', dims: '20×20', border: '4, 4, 4, 4', usage: 'Image (Sliced) · Raridades' },
  { name: 'slot_selected_overlay.png', category: 'Inventory', dims: '20×20', border: '4, 4, 4, 4', usage: 'Anel de Seleção Transparente' },
  { name: 'bar_frame.png & bar_fill_olive/amber/clay.png', category: 'Bars', dims: '24×10 / 8×6', border: '3,3,3,3 / 2,2,2,2', usage: 'Barras Segmentadas HUD' },
  { name: 'veins_kingdom_tile.png', category: 'Veins Pattern', dims: '320×200', border: 'Wrap: Repeat', usage: 'RawImage via VeinsPatternController' },
  { name: 'hud_kim_portrait_frame.png & hud_kim_portrait_demo.png', category: 'HUD', dims: '28×28 / 24×24', border: '6,6,6,6 / Simple', usage: 'Retrato Demo de Kim + Moldura Real' },
  { name: 'hud_health_fill_ruby.png & hud_health_damage_trail.png', category: 'HUD', dims: '8×8 / 8×8', border: '2, 2, 2, 2', usage: 'Barra Vida Rubi Escuro + Rasto' },
  { name: 'hud_special_frame / fill_champagne / ready_crest.png', category: 'HUD', dims: '32×12 / 8×6 / 16×16', border: '6,3,6,3 / 2,2,2,2', usage: 'Carga Especial Champanhe & Marfim' },
  { name: 'hud_guardian_crest.png & hud_compass_icon.png', category: 'HUD', dims: '20×20 / 12×12', border: 'Sem 9-slice', usage: 'Image (Simple, PPU 16)' },
  { name: 'equip_guardian_diagram.png', category: 'Equipment', dims: '32×44', border: 'Sem 9-slice', usage: 'Diagrama Simbólico da Guardiã' },
  { name: 'shop_row_normal.png / shop_row_selected.png', category: 'Shop', dims: '24×16', border: '4, 4, 4, 4', usage: 'Linhas do Balcão da Loja' },
  { name: 'menu_logo_crest.png & menu_title_divider.png', category: 'Main Menu', dims: '48×32 / 96×10', border: 'Simple / 24,0,24,0', usage: 'Logótipo MOLIMO — A Luz Eterna' },
  { name: 'menu_btn_normal / hover / pressed / disabled.png', category: 'Main Menu', dims: '48×18', border: '6, 4, 6, 4', usage: 'Botões Verticais (4 estados)' },
  { name: 'menu_panel_bg / slider_* / toggle_*.png', category: 'Main Menu', dims: '40×40 / 24×8 / 14×14', border: '10.. / 3..', usage: 'Submenus Settings, Credits & Quit' },
  { name: 'loading_bar_frame.png & loading_tip_bg.png', category: 'Loading Screen', dims: '48×14 / 32×18', border: '8,4,8,4 / 6,4,6,4', usage: 'Moldura da Barra & Caixa Gameplay Tip' },
  { name: 'loading_bar_fill_champagne / segment_bg.png', category: 'Loading Screen', dims: '8×6 / 8×6', border: '2, 2, 2, 2', usage: 'Segmentos Champanhe & Basalto' },
  { name: 'map_main_frame.png & map_canvas_placeholder_bg.png', category: 'World Map', dims: '40×40 / 64×64', border: '10.. / Repeat', usage: 'Moldura do Mapa & Base Substituível' },
  { name: 'map_compass_rose_base.png & map_dir_btn_*.png', category: 'World Map', dims: '40×40 / 20×20', border: 'Simple / 4,4,4,4', usage: 'Rosa dos Ventos & Controlos N/S/E/O' },
  { name: 'map_marker_kim / objective / poi / important / locked.png', category: 'World Map', dims: '16×16', border: 'Sem 9-slice', usage: 'Marcador Kim & Marcadores Configuráveis' },
  { name: 'map_region_* & map_info_panel_bg / map_legend_bg.png', category: 'World Map', dims: '24×24 / 32×32', border: '5.. / 8.. / 6..', usage: 'Estados Explorada/Descoberta/Desconhecida & Painéis' },
  { name: 'icon_aurum_coin.png + 15 Ícones de Itens', category: 'Icons', dims: '12×12 / 16×16', border: 'Sem 9-slice', usage: 'Sprites RGBA Individuais (PPU 16)' },
];

const SCRIPT_MODULES = [
  { folder: 'Scripts/Core', files: 'MolimoEnums.cs · MolimoPalette.cs · MolimoItemSO.cs · MolimoDemoDatabaseSO.cs · MolimoUIManager.cs' },
  { folder: 'Scripts/Session', files: 'GameSessionManager.cs (DontDestroyOnLoad, PlayerPrefs + JSON save, fluxo MainMenu -> Registration -> Loading -> Gameplay)' },
  { folder: 'Scripts/PlayerRegistration', files: 'PlayerRegistrationController.cs · VirtualKeyboardController.cs (Teclado virtual A–Z/0–9 + teclado físico + SFX)' },
  { folder: 'Scripts/MainMenu', files: 'MolimoMainMenuController.cs · MolimoSettingsPanel.cs · MolimoCreditsPanel.cs · MolimoQuitConfirmModal.cs' },
  { folder: 'Scripts/LoadingScreen', files: 'MolimoLoadingScreenController.cs (SceneManager.LoadSceneAsync, barra segmentada e Gameplay Tip)' },
  { folder: 'Scripts/Gameplay', files: 'MolimoPauseMenuController.cs (Painel de pausa unificado em GameplayUI com nome do jogador ativo)' },
  { folder: 'Scripts/HUD', files: 'MolimoHudController.cs · MolimoSegmentedBar.cs · MolimoSpecialChargeBar.cs · MolimoQuickSlotView.cs' },
  { folder: 'Scripts/WorldMap', files: 'MolimoWorldMapModels.cs · MolimoWorldMapController.cs · MolimoWorldMapInfoPanel.cs · MolimoWorldMapLegendView.cs' },
  { folder: 'Scripts/Transitions', files: 'MolimoTransitionEnums.cs · MolimoTransitionCanvasController.cs (Reutiliza veins_kingdom_tile.png)' },
  { folder: 'Scripts/Audio', files: 'UIAudioEnums.cs · UIAudioLibrary.cs · UIAudioSettings.cs · UIAudioManager.cs · UIAudioButtonBinder.cs' },
  { folder: 'Scripts/Inventory', files: 'MolimoInventoryController.cs · MolimoInventorySlotView.cs · MolimoItemInspectorView.cs' },
  { folder: 'Scripts/Equipment', files: 'MolimoEquipmentController.cs · MolimoEquipmentSlotView.cs · IKimStatsProvider.cs' },
  { folder: 'Scripts/Shop', files: 'MolimoShopController.cs · MolimoShopRowView.cs' },
  { folder: 'Scripts/Utilities', files: 'VeinsPatternController.cs · PixelButtonVisuals.cs · MolimoTooltipController.cs · MolimoConfirmationModal.cs · MolimoDemoControls.cs' },
  { folder: 'Scripts/Editor', files: 'MolimoGameFlowBuilder.cs · MolimoPackageBuilder.cs · MolimoAudioSetupWindow.cs (Build Profiles, 4 Scenes & 15 Prefabs)' },
];

export const UnityPackageHub: React.FC<{ showVeins?: boolean }> = ({ showVeins = true }) => {
  const [tab, setTab] = useState<HubTab>('assets');

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">Pacote de Produção · Unity 6.5 (MolimoByLulucaGameDev)</h3>
          <p className="text-sm text-[#A89B82]">
            Assets PNG individuais com transparência e metadados 9-slice, scripts C# modulares, ScriptableObjects e documentação técnica.
          </p>
        </div>

        <a
          href="/MolimoByLulucaGameDev_Unity6_UIKit.zip"
          download="MolimoByLulucaGameDev_Unity6_UIKit.zip"
          className="font-pixel inline-flex items-center justify-center gap-2 px-5 py-2.5 text-sm min-h-[42px] bg-[#C99E4C] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#F4EFE4,inset_2px_0_0_0_#E8CD8A,inset_-2px_-2px_0_0_#7A5A32,0_0_0_2px_#0A0807,0_3px_0_0_#0A0807] hover:bg-[#E8CD8A] whitespace-nowrap shrink-0"
        >
          Descarregar Pacote Unity (.ZIP)
        </a>
      </div>

      <PixelPanel variant="ancestral" veins={showVeins} veinsOpacity={0.075} veinsOffset={[42, 18]} className="p-5 md:p-6">
        {/* Top Metrics Summary */}
        <div className="grid grid-cols-2 md:grid-cols-4 gap-3 pb-5">
          <div className="bg-[#14110E] p-3.5 shadow-[inset_0_0_0_2px_#3E3429]">
            <div className="text-xs text-[#A89B82]">Sprites PNG + Áudio WAV</div>
            <div className="font-mono text-lg font-bold text-[#E8CD8A] tabular-nums">94 PNG + 46 WAV</div>
          </div>
          <div className="bg-[#14110E] p-3.5 shadow-[inset_0_0_0_2px_#3E3429]">
            <div className="text-xs text-[#A89B82]">Scripts C# (Namespace)</div>
            <div className="font-mono text-lg font-bold text-[#F4EFE4] tabular-nums">44 Ficheiros</div>
          </div>
          <div className="bg-[#14110E] p-3.5 shadow-[inset_0_0_0_2px_#3E3429]">
            <div className="text-xs text-[#A89B82]">Scenes &amp; Prefabs Unity 6.5</div>
            <div className="font-mono text-lg font-bold text-[#F4EFE4] tabular-nums">4 Scenes · 15 Prefabs</div>
          </div>
          <div className="bg-[#14110E] p-3.5 shadow-[inset_0_0_0_2px_#3E3429]">
            <div className="text-xs text-[#A89B82]">Integridade .meta GUIDs</div>
            <div className="font-mono text-lg font-bold text-[#E8CD8A] tabular-nums">288 .meta · 0 Erros</div>
          </div>
        </div>

        {/* Sub-navigation Tabs */}
        <div className="flex flex-wrap items-center gap-1.5 pb-5">
          {[
            { id: 'assets' as HubTab, label: 'Assets PNG & 9-Slice' },
            { id: 'scripts' as HubTab, label: 'Scripts C# & Estrutura' },
            { id: 'setup' as HubTab, label: 'Instalação Unity 6.5' },
          ].map((item) => {
            const active = tab === item.id;
            return (
              <button
                key={item.id}
                type="button"
                onClick={() => setTab(item.id)}
                className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
                  active
                    ? 'bg-[#C99E4C] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#F4EFE4,0_0_0_2px_#0A0807]'
                    : 'bg-[#26211B] text-[#D6CCB8] hover:text-[#F4EFE4] shadow-[inset_0_0_0_2px_#5E4B38]'
                }`}
              >
                {item.label}
              </button>
            );
          })}
        </div>

        {tab === 'assets' && (
          <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] overflow-x-auto">
            <table className="w-full text-left text-xs border-collapse">
              <thead>
                <tr className="border-b-2 border-[#26211B] text-[#E8CD8A] font-pixel">
                  <th className="py-2 pr-4">Recurso PNG</th>
                  <th className="py-2 pr-4">Categoria</th>
                  <th className="py-2 pr-4">Dimensões</th>
                  <th className="py-2 pr-4">9-Slice (L,B,R,T)</th>
                  <th className="py-2">Utilização Unity</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#26211B] text-[#D6CCB8]">
                {EXPORTED_ASSETS.map((row) => (
                  <tr key={row.name}>
                    <td className="py-2 pr-4 font-mono text-[#F4EFE4]">{row.name}</td>
                    <td className="py-2 pr-4 text-[#A89B82]">{row.category}</td>
                    <td className="py-2 pr-4 font-mono tabular-nums">{row.dims}</td>
                    <td className="py-2 pr-4 font-mono tabular-nums text-[#C99E4C]">{row.border}</td>
                    <td className="py-2">{row.usage}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {tab === 'scripts' && (
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-5">
            <div className="lg:col-span-7 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-3">
              <div className="font-pixel text-sm text-[#E8CD8A]">Módulos C# · Namespace `MolimoByLulucaGameDev`</div>
              {SCRIPT_MODULES.map((mod) => (
                <div key={mod.folder} className="p-3 bg-[#1A1714] shadow-[inset_0_0_0_2px_#26211B]">
                  <div className="font-mono text-xs text-[#C99E4C] font-semibold">{mod.folder}</div>
                  <div className="text-xs text-[#D6CCB8] mt-1 leading-relaxed">{mod.files}</div>
                </div>
              ))}
            </div>

            <div className="lg:col-span-5 bg-[#1D1915] p-5 shadow-[inset_0_2px_0_0_#7A5A32,inset_0_0_0_2px_#5E4B38] space-y-4">
              <div className="flex items-center gap-3">
                <PixelCrestEmblem size={32} />
                <div>
                  <div className="font-pixel text-base text-[#F4EFE4]">Arquitetura Desacoplada</div>
                  <div className="text-xs text-[#A89B82]">Unity UI (uGUI) + TextMeshPro</div>
                </div>
              </div>
              <PixelDivider />
              <ul className="text-xs text-[#D6CCB8] space-y-2 leading-relaxed list-disc pl-4">
                <li>Canvas Scaler em 1920×1080 (`Scale With Screen Size`, Match `0.5`, `Reference PPU = 64`).</li>
                <li>`MolimoItemSO` e `MolimoDemoDatabaseSO` permitem testar sem lógica fictícia de combate.</li>
                <li>`IKimStatsProvider` prepara o módulo de Equipamento para os atributos reais de Kim.</li>
                <li>`VeinsPatternController` gere opacidade, escala, tiling UV e ordenação atrás do conteúdo.</li>
              </ul>
            </div>
          </div>
        )}

        {tab === 'setup' && (
          <div className="bg-[#14110E] p-5 shadow-[inset_0_0_0_2px_#3E3429] space-y-4 text-sm text-[#D6CCB8]">
            <div className="flex items-center gap-2 font-pixel text-base text-[#E8CD8A]">
              <PixelAurumCoin size={16} />
              <span>Passos de Instalação na Unity 6.5</span>
            </div>
            <ol className="list-decimal pl-5 space-y-2.5 text-xs sm:text-sm leading-relaxed">
              <li>
                Extraia <code className="font-mono text-[#F4EFE4]">MolimoByLulucaGameDev_Unity6_UIKit.zip</code> e copie as pastas{' '}
                <code className="font-mono text-[#F4EFE4]">Assets/MolimoByLulucaGameDev</code> e{' '}
                <code className="font-mono text-[#F4EFE4]">ProjectSettings/EditorBuildSettings.asset</code> para a raiz do seu projeto Unity 6.5 (todos os 288 ficheiros <code className="font-mono text-[#E8CD8A]">.meta</code> preservam os GUIDs oficiais).
              </li>
              <li>
                Importe os recursos essenciais do TextMeshPro se solicitado e siga{' '}
                <code className="font-mono text-[#E8CD8A]">Art/Fonts/FONTS_SETUP.md</code> para gerar os font assets de <strong>Pixelify Sans</strong> e <strong>JetBrains Mono</strong>.
              </li>
              <li>
                No menu superior do Unity Editor, execute{' '}
                <code className="font-mono text-[#E8CD8A]">Molimo &gt; Build Flow &gt; 3. Construir Tudo (Validar + Prefabs + Scenes + Build Profiles)</code>{' '}
                para ligar fontes TMP, SpriteSwap e Build Profiles no Editor.
              </li>
              <li>
                Abra <code className="font-mono text-[#F4EFE4]">Scenes/MainMenu.unity</code> e prima <strong>Play</strong> para testar o fluxo completo: Main Menu → Player Registration (teclado virtual + físico) → Loading Assíncrono → GameplayUI (HUD, Mapa, Inventário, Equipamento, Loja e Pausa).
              </li>
            </ol>
            <div className="pt-2 text-xs text-[#A89B82]">
              Documentação completa incluída em <code className="font-mono">Documentation/</code>: SETUP_GUIDE.md, PLAYER_REGISTRATION_AND_SCENES.md, ASSET_IMPORT.md, SCRIPT_REFERENCE.md, UI_ARCHITECTURE.md, INTEGRATION_GUIDE.md e ASSET_CATALOG.md.
            </div>
          </div>
        )}
      </PixelPanel>
    </div>
  );
};
