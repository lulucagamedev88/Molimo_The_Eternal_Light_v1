import React, { useEffect, useRef, useState } from 'react';
import { PixelButton, PixelDivider, PixelPanel } from './PixelFrame';
import { PixelCrestEmblem } from './PixelSprites';

type SoundCategory =
  | 'Todos'
  | 'Buttons'
  | 'Navigation'
  | 'Menus'
  | 'HUD'
  | 'Inventory'
  | 'Equipment'
  | 'Shop'
  | 'WorldMap'
  | 'LoadingScreen'
  | 'TransitionCanvas';

type SoundTab = 'audition' | 'mapping' | 'unity';

interface SoundItem {
  id: string;
  category: Exclude<SoundCategory, 'Todos'>;
  channels: 'Mono' | 'Estéreo';
  durationMs: number;
  uiComponent: string;
  trigger: string;
  recVolume: number;
  notes: string;
}

const SOUND_LIBRARY: SoundItem[] = [
  { id: 'UI_Button_Hover', category: 'Buttons', channels: 'Mono', durationMs: 70, uiComponent: 'Botões gerais e slots', trigger: 'OnPointerEnter', recVolume: 0.55, notes: 'Curto; protegido por throttle de 65ms.' },
  { id: 'UI_Button_Click', category: 'Buttons', channels: 'Mono', durationMs: 110, uiComponent: 'Botões gerais', trigger: 'OnClick', recVolume: 0.85, notes: 'Clique definido em bronze e pedra.' },
  { id: 'UI_Button_Selected', category: 'Buttons', channels: 'Mono', durationMs: 160, uiComponent: 'Navegação teclado/gamepad', trigger: 'OnSelect', recVolume: 0.70, notes: 'Confirmação discreta de foco.' },
  { id: 'UI_Button_Disabled', category: 'Buttons', channels: 'Mono', durationMs: 130, uiComponent: 'Botões bloqueados', trigger: 'Clique em desativado', recVolume: 0.75, notes: 'Impacto seco em basalto.' },
  { id: 'UI_Back', category: 'Navigation', channels: 'Mono', durationMs: 180, uiComponent: 'Botão Voltar / ESC', trigger: 'Regressar ecrã', recVolume: 0.80, notes: 'Descida tonal suave.' },
  { id: 'UI_Confirm', category: 'Navigation', channels: 'Estéreo', durationMs: 340, uiComponent: 'Modais / Aplicar Settings', trigger: 'Confirmação', recVolume: 0.85, notes: 'Acorde dourado ascendente.' },
  { id: 'UI_Cancel', category: 'Navigation', channels: 'Mono', durationMs: 200, uiComponent: 'Modais de confirmação', trigger: 'Cancelar ação', recVolume: 0.75, notes: 'Fecho discreto em madeira/pedra.' },
  { id: 'UI_Menu_Open', category: 'Menus', channels: 'Estéreo', durationMs: 480, uiComponent: 'Main Menu / Pause Menu', trigger: 'Abertura do menu', recVolume: 0.85, notes: 'Ressonância ancestral ampla.' },
  { id: 'UI_Menu_Close', category: 'Menus', channels: 'Estéreo', durationMs: 380, uiComponent: 'Main Menu / Pause Menu', trigger: 'Fecho do menu', recVolume: 0.80, notes: 'Retração suave de pedra e bronze.' },
  { id: 'UI_Tab_Switch', category: 'Menus', channels: 'Mono', durationMs: 140, uiComponent: 'Abas de filtro e submenus', trigger: 'Mudança de aba', recVolume: 0.70, notes: 'Deslize rápido e limpo.' },
  { id: 'UI_Panel_Open', category: 'Menus', channels: 'Estéreo', durationMs: 280, uiComponent: 'Painéis secundários', trigger: 'Abertura de painel', recVolume: 0.78, notes: 'Abertura contida.' },
  { id: 'UI_Panel_Close', category: 'Menus', channels: 'Estéreo', durationMs: 240, uiComponent: 'Painéis secundários', trigger: 'Fecho de painel', recVolume: 0.75, notes: 'Fecho curto.' },
  { id: 'UI_Notification', category: 'Menus', channels: 'Estéreo', durationMs: 550, uiComponent: 'Banner de notificação UI', trigger: 'Exibição de aviso', recVolume: 0.80, notes: 'Sinos cristalinos não intrusivos.' },
  { id: 'UI_Health_Low', category: 'HUD', channels: 'Mono', durationMs: 450, uiComponent: 'Barra de Vida (Rubi Escuro)', trigger: 'Entrada em Crítico (<=25%)', recVolume: 0.65, notes: 'Disparo único; nunca contínuo.' },
  { id: 'UI_Health_Restored', category: 'HUD', channels: 'Estéreo', durationMs: 420, uiComponent: 'Barra de Vida / Elixir', trigger: 'Recuperação significativa', recVolume: 0.75, notes: 'Harmónico orgânico cálido.' },
  { id: 'UI_Stamina_Low', category: 'HUD', channels: 'Mono', durationMs: 300, uiComponent: 'Barra de Stamina', trigger: 'Entrada em StaminaBaixa', recVolume: 0.60, notes: 'Pulso seco discreto.' },
  { id: 'UI_Stamina_Restored', category: 'HUD', channels: 'Mono', durationMs: 260, uiComponent: 'Barra de Stamina', trigger: 'Recuperação total', recVolume: 0.65, notes: 'Brilho leve em verde-oliva/bronze.' },
  { id: 'UI_Special_Charge_Increment', category: 'HUD', channels: 'Mono', durationMs: 220, uiComponent: 'Barra Carga Especial', trigger: '+1 derrota confirmada', recVolume: 0.75, notes: 'Incremento em ouro champanhe.' },
  { id: 'UI_Special_Ready', category: 'HUD', channels: 'Estéreo', durationMs: 620, uiComponent: 'Barra Carga Especial', trigger: 'Carga atinge 100%', recVolume: 0.85, notes: 'Acorde real ressonante.' },
  { id: 'UI_Inventory_Open', category: 'Inventory', channels: 'Estéreo', durationMs: 380, uiComponent: 'Painel do Inventário', trigger: 'Abrir mochila', recVolume: 0.82, notes: 'Câmara de pedra e metal.' },
  { id: 'UI_Inventory_Close', category: 'Inventory', channels: 'Estéreo', durationMs: 320, uiComponent: 'Painel do Inventário', trigger: 'Fechar mochila', recVolume: 0.78, notes: 'Encerramento sólido.' },
  { id: 'UI_Item_Select', category: 'Inventory', channels: 'Mono', durationMs: 120, uiComponent: 'Células da grelha', trigger: 'Selecionar slot', recVolume: 0.72, notes: 'Toque curto de inspeção.' },
  { id: 'UI_Item_Pickup', category: 'Inventory', channels: 'Mono', durationMs: 240, uiComponent: 'Entrada na mochila', trigger: 'Recolha de item', recVolume: 0.80, notes: 'Duas notas de marfim/ouro.' },
  { id: 'UI_Item_Use', category: 'Inventory', channels: 'Estéreo', durationMs: 380, uiComponent: 'Botão Usar Item', trigger: 'Consumo de item', recVolume: 0.82, notes: 'Ressonância orgânica dourada.' },
  { id: 'UI_Item_Reject', category: 'Inventory', channels: 'Mono', durationMs: 190, uiComponent: 'Ações inválidas', trigger: 'Mochila cheia / inválido', recVolume: 0.75, notes: 'Duplo toque abafado.' },
  { id: 'UI_Item_Equip', category: 'Equipment', channels: 'Estéreo', durationMs: 320, uiComponent: 'Botão Equipar / Encaixe', trigger: 'Equipar peça', recVolume: 0.85, notes: 'Encaixe firme em bronze e pedra.' },
  { id: 'UI_Item_Unequip', category: 'Equipment', channels: 'Mono', durationMs: 240, uiComponent: 'Encaixe de equipamento', trigger: 'Desequipar peça', recVolume: 0.78, notes: 'Desencaixe metálico suave.' },
  { id: 'UI_Equipment_Change', category: 'Equipment', channels: 'Estéreo', durationMs: 360, uiComponent: 'Painel de Equipamento', trigger: 'Alteração confirmada', recVolume: 0.80, notes: 'Ressonância cerimonial.' },
  { id: 'UI_Shop_Open', category: 'Shop', channels: 'Estéreo', durationMs: 420, uiComponent: 'Balcão da Loja', trigger: 'Abrir loja', recVolume: 0.82, notes: 'Madeira e sino quente.' },
  { id: 'UI_Shop_Close', category: 'Shop', channels: 'Estéreo', durationMs: 320, uiComponent: 'Balcão da Loja', trigger: 'Fechar loja', recVolume: 0.78, notes: 'Fecho do balcão.' },
  { id: 'UI_Purchase', category: 'Shop', channels: 'Estéreo', durationMs: 440, uiComponent: 'Confirmação Compra', trigger: 'Compra concluída', recVolume: 0.85, notes: 'Moedas Aurum + acorde real.' },
  { id: 'UI_Purchase_Failed', category: 'Shop', channels: 'Mono', durationMs: 240, uiComponent: 'Loja', trigger: 'Saldo insuficiente', recVolume: 0.75, notes: 'Recusa grave discreta.' },
  { id: 'UI_Sell', category: 'Shop', channels: 'Estéreo', durationMs: 380, uiComponent: 'Confirmação Venda', trigger: 'Venda concluída', recVolume: 0.82, notes: 'Retorno metálico suave.' },
  { id: 'UI_Currency_Update', category: 'Shop', channels: 'Mono', durationMs: 200, uiComponent: 'Contador Aurum', trigger: 'Alteração de saldo', recVolume: 0.65, notes: 'Tique metálico curto.' },
  { id: 'UI_Map_Open', category: 'WorldMap', channels: 'Estéreo', durationMs: 460, uiComponent: 'Ecrã World Map', trigger: 'Abrir mapa', recVolume: 0.82, notes: 'Abertura de artefacto antigo.' },
  { id: 'UI_Map_Close', category: 'WorldMap', channels: 'Estéreo', durationMs: 340, uiComponent: 'Ecrã World Map', trigger: 'Fechar mapa', recVolume: 0.78, notes: 'Fecho contido.' },
  { id: 'UI_Map_Move', category: 'WorldMap', channels: 'Mono', durationMs: 140, uiComponent: 'Rosa dos Ventos (N/S/E/O)', trigger: 'Pan direcional', recVolume: 0.65, notes: 'Deslize tátil curto.' },
  { id: 'UI_Map_Region_Select', category: 'WorldMap', channels: 'Estéreo', durationMs: 260, uiComponent: 'Regiões do mapa', trigger: 'Selecionar região', recVolume: 0.75, notes: 'Ressonância de pedra/bronze.' },
  { id: 'UI_Map_Marker_Select', category: 'WorldMap', channels: 'Mono', durationMs: 180, uiComponent: 'Marcadores & Kim', trigger: 'Selecionar marcador', recVolume: 0.75, notes: 'Sino cristalino preciso.' },
  { id: 'UI_Map_Objective_Update', category: 'WorldMap', channels: 'Estéreo', durationMs: 580, uiComponent: 'Objetivo Principal', trigger: 'Atualização de objetivo', recVolume: 0.85, notes: 'Farol sonoro solene.' },
  { id: 'UI_Loading_Start', category: 'LoadingScreen', channels: 'Estéreo', durationMs: 550, uiComponent: 'Loading Screen', trigger: 'Início carregamento', recVolume: 0.60, notes: 'Subtil; não compete com música.' },
  { id: 'UI_Loading_Complete', category: 'LoadingScreen', channels: 'Estéreo', durationMs: 500, uiComponent: 'Loading Screen', trigger: 'Progresso 100%', recVolume: 0.65, notes: 'Resolução suave.' },
  { id: 'UI_Transition_Close_Start', category: 'TransitionCanvas', channels: 'Estéreo', durationMs: 1250, uiComponent: 'Transition Canvas', trigger: 'CloseTransition()', recVolume: 0.80, notes: 'Propagação das veias douradas.' },
  { id: 'UI_Transition_Close_Complete', category: 'TransitionCanvas', channels: 'Estéreo', durationMs: 520, uiComponent: 'Transition Canvas', trigger: 'Entrada em ClosedHold', recVolume: 0.75, notes: 'Selo de cobertura completa.' },
  { id: 'UI_Transition_Open_Start', category: 'TransitionCanvas', channels: 'Estéreo', durationMs: 1150, uiComponent: 'Transition Canvas', trigger: 'OpenTransition()', recVolume: 0.78, notes: 'Retração inversa das veias.' },
  { id: 'UI_Transition_Open_Complete', category: 'TransitionCanvas', channels: 'Estéreo', durationMs: 420, uiComponent: 'Transition Canvas', trigger: 'Fim de OpenTransition', recVolume: 0.70, notes: 'Dissipação cristalina leve.' },
];

const CATEGORIES: SoundCategory[] = [
  'Todos',
  'Buttons',
  'Navigation',
  'Menus',
  'HUD',
  'Inventory',
  'Equipment',
  'Shop',
  'WorldMap',
  'LoadingScreen',
  'TransitionCanvas',
];

export const SoundKitProposal: React.FC<{ showVeins?: boolean }> = ({ showVeins = true }) => {
  const [category, setCategory] = useState<SoundCategory>('Todos');
  const [tab, setTab] = useState<SoundTab>('audition');
  const [playingId, setPlayingId] = useState<string | null>(null);
  const [masterVol, setMasterVol] = useState<number>(1.0);
  const [uiVol, setUiVol] = useState<number>(0.85);
  const [muted, setMuted] = useState<boolean>(false);
  const audioRef = useRef<HTMLAudioElement | null>(null);

  useEffect(() => {
    return () => {
      if (audioRef.current) {
        audioRef.current.pause();
        audioRef.current = null;
      }
    };
  }, []);

  const playRealWav = (item: SoundItem) => {
    if (muted) return;
    if (audioRef.current) {
      audioRef.current.pause();
    }
    const url = `/MOLIMO_UI_SoundKit/Audio/${item.category}/${item.id}.wav`;
    const audio = new Audio(url);
    audio.volume = Math.max(0, Math.min(1, item.recVolume * masterVol * uiVol));
    setPlayingId(item.id);
    audio.onended = () => setPlayingId((curr) => (curr === item.id ? null : curr));
    audio.onerror = () => setPlayingId((curr) => (curr === item.id ? null : curr));
    audioRef.current = audio;
    void audio.play();
  };

  const filtered =
    category === 'Todos'
      ? SOUND_LIBRARY
      : SOUND_LIBRARY.filter((item) => item.category === category);

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">
            06. UI Sound Kit — Biblioteca Oficial (46 WAVs · Unity 6.5)
          </h3>
          <p className="text-sm text-[#A89B82]">
            Ficheiros WAV reais em 48 kHz / 24-bit PCM com estética Royal Fantasy Futurism, scripts C# modulares (`MolimoByLulucaGameDev`) e guia completo.
          </p>
        </div>

        <a
          href="/MOLIMO_UI_SoundKit_Unity6.zip"
          download="MOLIMO_UI_SoundKit_Unity6.zip"
          className="font-pixel inline-flex items-center justify-center gap-2 px-5 py-2.5 text-sm min-h-[42px] bg-[#C99E4C] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#F4EFE4,inset_2px_0_0_0_#E8CD8A,inset_-2px_-2px_0_0_#7A5A32,0_0_0_2px_#0A0807,0_3px_0_0_#0A0807] hover:bg-[#E8CD8A] whitespace-nowrap shrink-0"
        >
          Descarregar Sound Kit (.ZIP)
        </a>
      </div>

      {/* Metrics + Audio Settings Bar */}
      <PixelPanel
        variant="royal"
        veins={showVeins}
        veinsOpacity={0.07}
        veinsOffset={[18, 26]}
        className="p-5 bg-[#161310]"
      >
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-center">
          <div className="lg:col-span-6 grid grid-cols-2 sm:grid-cols-4 gap-3">
            <div className="bg-[#14110E] p-3 shadow-[inset_0_0_0_2px_#3E3429]">
              <div className="text-[11px] text-[#A89B82]">Ficheiros WAV</div>
              <div className="font-mono text-base font-bold text-[#E8CD8A] tabular-nums">46 Reais</div>
            </div>
            <div className="bg-[#14110E] p-3 shadow-[inset_0_0_0_2px_#3E3429]">
              <div className="text-[11px] text-[#A89B82]">Formato Áudio</div>
              <div className="font-mono text-base font-bold text-[#F4EFE4] tabular-nums">48kHz · 24bit</div>
            </div>
            <div className="bg-[#14110E] p-3 shadow-[inset_0_0_0_2px_#3E3429]">
              <div className="text-[11px] text-[#A89B82]">Scripts C#</div>
              <div className="font-mono text-base font-bold text-[#F4EFE4] tabular-nums">6 Ficheiros</div>
            </div>
            <div className="bg-[#14110E] p-3 shadow-[inset_0_0_0_2px_#3E3429]">
              <div className="text-[11px] text-[#A89B82]">AudioMixer</div>
              <div className="font-mono text-base font-bold text-[#E8CD8A]">Grupo UI</div>
            </div>
          </div>

          <div className="lg:col-span-6 grid grid-cols-1 sm:grid-cols-3 gap-4 items-center lg:border-l-2 lg:border-[#26211B] lg:pl-5">
            <div className="space-y-1">
              <div className="flex justify-between text-xs">
                <label htmlFor="snd-master" className="font-pixel text-[#E8CD8A]">Master UI</label>
                <span className="font-mono tabular-nums text-[#F4EFE4]">{Math.round(masterVol * 100)}%</span>
              </div>
              <input
                id="snd-master"
                type="range"
                min={0}
                max={1}
                step={0.05}
                value={masterVol}
                onChange={(e) => setMasterVol(Number(e.target.value))}
                className="w-full accent-[#C99E4C]"
              />
            </div>

            <div className="space-y-1">
              <div className="flex justify-between text-xs">
                <label htmlFor="snd-ui" className="font-pixel text-[#E8CD8A]">UI SFX</label>
                <span className="font-mono tabular-nums text-[#F4EFE4]">{Math.round(uiVol * 100)}%</span>
              </div>
              <input
                id="snd-ui"
                type="range"
                min={0}
                max={1}
                step={0.05}
                value={uiVol}
                onChange={(e) => setUiVol(Number(e.target.value))}
                className="w-full accent-[#C99E4C]"
              />
            </div>

            <div className="flex justify-end">
              <PixelButton
                size="sm"
                variant={muted ? 'danger' : 'secondary'}
                onClick={() => setMuted((m) => !m)}
              >
                {muted ? 'Áudio UI: Silenciado' : 'Áudio UI: Ativo'}
              </PixelButton>
            </div>
          </div>
        </div>
      </PixelPanel>

      {/* Main Hub Panel */}
      <PixelPanel
        variant="ancestral"
        veins={showVeins}
        veinsOpacity={0.065}
        veinsOffset={[36, 12]}
        className="p-5 md:p-6"
      >
        <div className="flex flex-wrap items-center justify-between gap-4 pb-4">
          <div className="flex items-center gap-3">
            <PixelCrestEmblem size={28} />
            <div>
              <h4 className="font-pixel text-lg text-[#F4EFE4]">MOLIMO_UI_SoundKit</h4>
              <p className="text-xs text-[#A89B82]">
                Audição direta dos 46 ficheiros WAV exportados, mapeamento completo e estrutura de integração em Unity 6.5.
              </p>
            </div>
          </div>

          <div className="flex flex-wrap gap-1.5">
            {(
              [
                { id: 'audition', label: 'Audition WAVs (46)' },
                { id: 'mapping', label: 'Mapeamento (AUDIO_MAPPING)' },
                { id: 'unity', label: 'Integração Unity 6.5' },
              ] as { id: SoundTab; label: string }[]
            ).map((t) => (
              <button
                key={t.id}
                type="button"
                onClick={() => setTab(t.id)}
                className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 cursor-pointer ${
                  tab === t.id
                    ? 'bg-[#C99E4C] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#F4EFE4,0_0_0_2px_#0A0807]'
                    : 'bg-[#26211B] text-[#D6CCB8] hover:text-[#F4EFE4] shadow-[inset_0_0_0_2px_#5E4B38]'
                }`}
              >
                {t.label}
              </button>
            ))}
          </div>
        </div>

        <PixelDivider className="mb-4" />

        {/* Category filter for Audition & Mapping */}
        {tab !== 'unity' && (
          <div className="flex flex-wrap gap-1.5 pb-4">
            {CATEGORIES.map((cat) => (
              <button
                key={cat}
                type="button"
                onClick={() => setCategory(cat)}
                className={`font-pixel px-2.5 py-1 text-[11px] whitespace-nowrap shrink-0 cursor-pointer ${
                  category === cat
                    ? 'bg-[#E8CD8A] text-[#110F0D] font-bold'
                    : 'bg-[#14110E] text-[#D6CCB8] hover:text-[#F4EFE4] shadow-[inset_0_0_0_1px_#3E3429]'
                }`}
              >
                {cat}
              </button>
            ))}
          </div>
        )}

        {tab === 'audition' && (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-3">
            {filtered.map((item) => {
              const isPlaying = playingId === item.id;
              const wavUrl = `/MOLIMO_UI_SoundKit/Audio/${item.category}/${item.id}.wav`;
              return (
                <div
                  key={item.id}
                  className={`p-3.5 bg-[#14110E] flex flex-col justify-between gap-2.5 transition-colors ${
                    isPlaying
                      ? 'shadow-[inset_0_0_0_2px_#E8CD8A]'
                      : 'shadow-[inset_0_0_0_2px_#3E3429]'
                  }`}
                >
                  <div className="flex items-start justify-between gap-2">
                    <div className="min-w-0">
                      <div className="font-mono text-xs font-semibold text-[#F4EFE4] truncate">
                        {item.id}.wav
                      </div>
                      <div className="text-[11px] text-[#A89B82] mt-0.5">
                        {item.category} · {item.channels} · <span className="tabular-nums">{item.durationMs}ms</span>
                      </div>
                    </div>
                    <a
                      href={wavUrl}
                      download={`${item.id}.wav`}
                      className="font-mono text-[10px] text-[#C99E4C] hover:text-[#E8CD8A] underline shrink-0"
                    >
                      WAV
                    </a>
                  </div>

                  <p className="text-[11px] text-[#D6CCB8] leading-snug">{item.notes}</p>

                  <div className="flex items-center justify-between gap-2 pt-1">
                    <span className="font-mono text-[10px] text-[#7A6E5B] tabular-nums">
                      Vol. Rec: {Math.round(item.recVolume * 100)}%
                    </span>
                    <button
                      type="button"
                      disabled={muted}
                      onClick={() => playRealWav(item)}
                      className={`font-pixel px-3 py-1 text-[11px] whitespace-nowrap cursor-pointer ${
                        muted
                          ? 'bg-[#26211B] text-[#7A6E5B] cursor-not-allowed'
                          : isPlaying
                          ? 'bg-[#E8CD8A] text-[#110F0D] font-bold'
                          : 'bg-[#26211B] text-[#E8CD8A] hover:bg-[#332C24] shadow-[inset_0_0_0_1px_#C99E4C]'
                      }`}
                    >
                      {isPlaying ? 'A Reproduzir...' : 'Ouvir WAV'}
                    </button>
                  </div>
                </div>
              );
            })}
          </div>
        )}

        {tab === 'mapping' && (
          <div className="bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] overflow-x-auto">
            <table className="w-full text-left text-xs border-collapse">
              <thead>
                <tr className="border-b-2 border-[#26211B] text-[#E8CD8A] font-pixel">
                  <th className="py-2 pr-4">Ficheiro WAV</th>
                  <th className="py-2 pr-4">Categoria</th>
                  <th className="py-2 pr-4">Componente UI</th>
                  <th className="py-2 pr-4">Evento</th>
                  <th className="py-2 pr-4">Vol.</th>
                  <th className="py-2">Observações</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#26211B] text-[#D6CCB8]">
                {filtered.map((row) => (
                  <tr key={row.id}>
                    <td className="py-1.5 pr-4 font-mono text-[#F4EFE4]">{row.id}.wav</td>
                    <td className="py-1.5 pr-4 text-[#A89B82]">{row.category}</td>
                    <td className="py-1.5 pr-4">{row.uiComponent}</td>
                    <td className="py-1.5 pr-4 text-[#E8CD8A]">{row.trigger}</td>
                    <td className="py-1.5 pr-4 font-mono tabular-nums">{row.recVolume.toFixed(2)}</td>
                    <td className="py-1.5">{row.notes}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {tab === 'unity' && (
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 text-xs text-[#D6CCB8]">
            <div className="lg:col-span-7 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5">
              <div className="font-pixel text-sm text-[#E8CD8A]">Estrutura `MOLIMO_UI_SoundKit/`</div>
              <pre className="font-mono text-[11px] text-[#F4EFE4] bg-[#110F0D] p-3 overflow-x-auto leading-relaxed">
{`MOLIMO_UI_SoundKit/
├── Audio/                  (46 ficheiros WAV reais · 48kHz · 24-bit)
│   ├── Buttons/ · Navigation/ · Menus/ · HUD/
│   ├── Inventory/ · Equipment/ · Shop/ · WorldMap/
│   └── LoadingScreen/ · TransitionCanvas/
├── Unity/
│   ├── Scripts/            (UIAudioEnums, UIAudioLibrary, UIAudioManager,
│   │                        UIAudioSettings, UIAudioButtonBinder)
│   ├── Scripts/Editor/     (MolimoAudioSetupWindow — cria .asset & .prefab)
│   ├── AudioMixer/         (Guia criação Master / Music / SFX / UI)
│   ├── ScriptableObjects/  (Destino de UIAudioLibrary.asset)
│   └── Prefabs/            (Destino de UIAudioManager.prefab)
└── Documentation/          (SETUP_GUIDE, AUDIO_MAPPING, AUDIO_REFERENCE, TROUBLESHOOTING)`}
              </pre>
            </div>

            <div className="lg:col-span-5 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429] space-y-2.5 leading-relaxed">
              <div className="font-pixel text-sm text-[#E8CD8A]">Transparência & Limitações do Ambiente</div>
              <ul className="list-disc pl-4 space-y-1.5">
                <li>
                  <strong>46 WAVs Reais + 6 Scripts C#:</strong> todos os ficheiros de áudio e scripts em <code className="font-mono text-[#F4EFE4]">MolimoByLulucaGameDev</code> foram efetivamente criados e validados no pacote ZIP.
                </li>
                <li>
                  <strong>Recursos Binários do Unity Editor:</strong> ficheiros <code className="font-mono text-[#E8CD8A]">.mixer</code>, <code className="font-mono text-[#E8CD8A]">.asset</code> e <code className="font-mono text-[#E8CD8A]">.prefab</code> dependem do motor Unity Editor (não foram criados ficheiros vazios).
                </li>
                <li>
                  <strong>Automação Incluída:</strong> na Unity 6.5, execute <code className="font-mono text-[#F4EFE4]">Molimo &gt; Audio</code> para configurar importações e gerar <code className="font-mono text-[#F4EFE4]">UIAudioLibrary.asset</code> e <code className="font-mono text-[#F4EFE4]">UIAudioManager.prefab</code> em segundos.
                </li>
              </ul>
            </div>
          </div>
        )}
      </PixelPanel>
    </div>
  );
};
