import React, { useState } from 'react';
import { MOLIMO_PALETTE } from '../data/molimoData';
import { PixelButton, PixelDivider, PixelPanel, PixelProgressBar, PixelSlot } from './PixelFrame';
import { PixelCornerOrnament, PixelCrestEmblem, PixelItemSprite } from './PixelSprites';
import { VeinsOverlay } from './VeinsOverlay';

export const PaletteAndComponents: React.FC<{ showGrid?: boolean; showVeins?: boolean }> = ({
  showGrid = false,
  showVeins = true,
}) => {
  const [copiedHex, setCopiedHex] = useState<string | null>(null);
  const [tooltipVisible, setTooltipVisible] = useState(true);

  const copyHex = (hex: string) => {
    navigator.clipboard?.writeText(hex);
    setCopiedHex(hex);
    setTimeout(() => setCopiedHex(null), 1600);
  };

  const groups: Array<'60% Fundos & Pedra' | '30% Marfim, Bronze & Terra' | '10% Ouro Real & Acentos Naturais'> = [
    '60% Fundos & Pedra',
    '30% Marfim, Bronze & Terra',
    '10% Ouro Real & Acentos Naturais',
  ];

  return (
    <div className="space-y-12">
      {/* 5. Consolidated Color Palette */}
      <section className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div>
            <h3 className="font-pixel text-xl text-[#F4EFE4]">05. Paleta Cromática Consolidada</h3>
            <p className="text-sm text-[#A89B82]">
              Disciplina 60-30-10 inspirada em Kim: fundos escuros e terrosos para destacar marfim, ouro antigo e bronze, sem cores neon.
            </p>
          </div>
          {copiedHex && (
            <span className="font-mono text-xs text-[#E8CD8A] bg-[#26211B] px-3 py-1 shadow-[inset_0_0_0_2px_#C99E4C]">
              Copiado: {copiedHex}
            </span>
          )}
        </div>

        <div className="space-y-6">
          {groups.map((groupName) => {
            const swatches = MOLIMO_PALETTE.filter((s) => s.group === groupName);
            return (
              <div key={groupName} className="space-y-3">
                <div className="flex items-center justify-between border-b-2 border-[#26211B] pb-2">
                  <h4 className="font-pixel text-base text-[#E8CD8A]">{groupName}</h4>
                  <span className="font-mono text-xs text-[#A89B82] tabular-nums">{swatches.length} tons</span>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-5 gap-4">
                  {swatches.map((swatch) => (
                    <button
                      key={swatch.hex}
                      type="button"
                      onClick={() => copyHex(swatch.hex)}
                      className="text-left bg-[#1A1714] p-3 shadow-[inset_0_0_0_2px_#3E3429,0_3px_0_0_#0A0807] hover:shadow-[inset_0_0_0_2px_#C99E4C,0_3px_0_0_#0A0807] transition-shadow cursor-pointer group"
                    >
                      <div
                        className="w-full h-14 mb-3 shadow-[inset_0_0_0_2px_rgba(0,0,0,0.45)]"
                        style={{ backgroundColor: swatch.hex }}
                      />
                      <div className="flex items-baseline justify-between gap-2">
                        <span className="font-pixel text-sm text-[#F4EFE4] group-hover:text-[#E8CD8A]">
                          {swatch.name}
                        </span>
                        <span className="font-mono text-xs text-[#D6CCB8] tabular-nums">{swatch.hex}</span>
                      </div>
                      <p className="text-xs text-[#A89B82] mt-1 leading-snug">{swatch.role}</p>
                      <p className="text-[11px] text-[#7A6E5B] mt-1">{swatch.contrastNote}</p>
                    </button>
                  ))}
                </div>
              </div>
            );
          })}
        </div>
      </section>

      {/* 6. Borders, Panels, Buttons, Bars, Tooltips & Decorative Ornaments */}
      <section className="space-y-6 relative">
        {showGrid && <div className="absolute inset-0 pixel-grid-overlay pointer-events-none z-20" />}

        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">
            06. Bordas, Painéis, Botões &amp; Ornamentos em Pixel Art
          </h3>
          <p className="text-sm text-[#A89B82]">
            Linguagem geométrica consistente com chanfros em degraus de pixel, sem arredondamentos genéricos nem excesso ornamental.
          </p>
        </div>

        {/* 6A. Panel Border Hierarchy */}
        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
          <PixelPanel variant="simple" veins={showVeins} veinsOpacity={0.075} veinsOffset={[10, 15]} className="p-5 space-y-2">
            <div className="font-pixel text-base text-[#F4EFE4]">Nível 1 · Borda Simples</div>
            <p className="text-xs text-[#A89B82] leading-relaxed">
              Contorno duplo de 2px em Terra Sombria e Obsidiana. Usada em contadores rápidos, listas secundárias e tooltips discretos.
            </p>
          </PixelPanel>

          <PixelPanel variant="royal" veins={showVeins} veinsOpacity={0.08} veinsOffset={[95, 40]} className="p-5 space-y-2">
            <div className="font-pixel text-base text-[#E8CD8A]">Nível 2 · Moldura Real</div>
            <p className="text-xs text-[#D6CCB8] leading-relaxed">
              Chanfro direcional em Ouro Champanhe (topo/esquerda) e Bronze Nobre (base/direita), com remates discretos nos quatro cantos.
            </p>
          </PixelPanel>

          <PixelPanel variant="ancestral" veins={showVeins} veinsOpacity={0.085} veinsOffset={[170, 80]} className="p-5 space-y-2">
            <div className="font-pixel text-base text-[#F4EFE4]">Nível 3 · Painel Ancestral</div>
            <p className="text-xs text-[#D6CCB8] leading-relaxed">
              Duplo anel dourado com filete de Marfim Real para janelas principais (Inventário, Equipamento, Loja e Diálogos).
            </p>
          </PixelPanel>
        </div>

        {/* 6B. Buttons, Bars & Tooltips */}
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-stretch">
          {/* Buttons & Indicators */}
          <PixelPanel variant="royal" veins={showVeins} veinsOpacity={0.07} veinsOffset={[30, 50]} className="lg:col-span-6 p-6 space-y-6">
            <div>
              <h4 className="font-pixel text-base text-[#E8CD8A] mb-3">Hierarquia de Botões</h4>
              <div className="flex flex-wrap items-center gap-3">
                <PixelButton variant="primary">Ação Principal</PixelButton>
                <PixelButton variant="secondary">Secundário</PixelButton>
                <PixelButton variant="danger">Descartar</PixelButton>
                <PixelButton variant="ghost">Voltar</PixelButton>
                <PixelButton disabled>Bloqueado</PixelButton>
              </div>
            </div>

            <PixelDivider />

            <div>
              <h4 className="font-pixel text-base text-[#E8CD8A] mb-3">Barras de Estado Segmentadas</h4>
              <div className="space-y-3">
                <PixelProgressBar label="VITALIDADE" current={160} max={200} tone="olive" segments={10} statusText="ESTÁVEL" />
                <PixelProgressBar label="ENERGIA ANCESTRAL" current={75} max={100} tone="amber" segments={8} statusText="CARREGADA" />
                <PixelProgressBar label="ALERTA DE DANO" current={30} max={200} tone="clay" segments={10} statusText="CRÍTICO" />
              </div>
            </div>
          </PixelPanel>

          {/* Tooltip, Slot Rarities & Ornamental Finials */}
          <PixelPanel variant="royal" veins={showVeins} veinsOpacity={0.07} veinsOffset={[140, 20]} className="lg:col-span-6 p-6 space-y-6">
            <div className="flex items-center justify-between gap-4">
              <h4 className="font-pixel text-base text-[#E8CD8A]">Tooltip Flutuante &amp; Raridade de Slots</h4>
              <button
                type="button"
                onClick={() => setTooltipVisible((v) => !v)}
                className="font-pixel text-xs text-[#D6CCB8] underline underline-offset-4 hover:text-[#F4EFE4] cursor-pointer"
              >
                {tooltipVisible ? 'Ocultar Tooltip' : 'Mostrar Tooltip'}
              </button>
            </div>

            <div className="flex flex-wrap items-center gap-5">
              <div className="flex flex-col items-center gap-1.5">
                <PixelSlot rarity="Comum" sizeClass="w-16 h-16">
                  <PixelItemSprite sprite="shield_bronze" size={36} />
                </PixelSlot>
                <span className="text-[11px] text-[#A89B82]">Comum</span>
              </div>

              <div className="flex flex-col items-center gap-1.5">
                <PixelSlot rarity="Nobre" sizeClass="w-16 h-16">
                  <PixelItemSprite sprite="crown_filigree" size={36} />
                </PixelSlot>
                <span className="text-[11px] text-[#C99E4C]">Nobre</span>
              </div>

              <div className="flex flex-col items-center gap-1.5">
                <PixelSlot rarity="Sagrado" selected sizeClass="w-16 h-16">
                  <PixelItemSprite sprite="sword_aurora" size={36} />
                </PixelSlot>
                <span className="text-[11px] text-[#E8CD8A]">Sagrado</span>
              </div>

              {tooltipVisible && (
                <div className="flex-1 min-w-[220px] bg-[#110F0D] p-3.5 shadow-[inset_0_2px_0_0_#E8CD8A,inset_0_0_0_2px_#7A5A32,0_4px_0_0_#0A0807]">
                  <div className="font-pixel text-sm text-[#F4EFE4]">Lâmina da Aurora</div>
                  <div className="text-[11px] text-[#C99E4C]">Arma Sagrada · +48 Corte · +14 Cinético</div>
                  <p className="text-xs text-[#A89B82] mt-1.5 leading-snug">
                    Conduz energia ancestral pela lâmina de marfim sem gerar feixes artificiais.
                  </p>
                </div>
              )}
            </div>

            <PixelDivider />

            <div>
              <h4 className="font-pixel text-base text-[#E8CD8A] mb-3">
                Ornamentos Geométricos, Veias do Reino &amp; Brasão
              </h4>
              <div className="flex flex-wrap items-center gap-5 bg-[#14110E] p-4 shadow-[inset_0_0_0_2px_#3E3429]">
                <div className="flex items-center gap-2">
                  <PixelCornerOrnament corner="tl" size={24} />
                  <PixelCornerOrnament corner="tr" size={24} />
                  <PixelCornerOrnament corner="bl" size={24} />
                  <PixelCornerOrnament corner="br" size={24} />
                  <span className="text-xs text-[#A89B82] ml-1">Cantoneiras 8×8px</span>
                </div>

                <div className="flex items-center gap-3">
                  <PixelCrestEmblem size={40} />
                  <span className="text-xs text-[#A89B82]">Selo Solar da Linhagem</span>
                </div>

                <div className="flex items-center gap-3">
                  <div className="relative w-24 h-12 bg-[#110F0D] shadow-[inset_0_0_0_2px_#7A5A32] overflow-hidden shrink-0">
                    <VeinsOverlay opacity={0.28} offsetX={18} offsetY={12} />
                  </div>
                  <div className="text-xs text-[#A89B82] leading-snug">
                    <div className="text-[#E8CD8A] font-pixel">Veias do Reino</div>
                    <span>Aplicado em 5%–10% nos fundos</span>
                  </div>
                </div>
              </div>
            </div>
          </PixelPanel>
        </div>
      </section>
    </div>
  );
};
