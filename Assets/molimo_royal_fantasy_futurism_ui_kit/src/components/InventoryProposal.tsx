import React, { useState } from 'react';
import { INVENTORY_ITEMS, ItemCategory, MolimoItem } from '../data/molimoData';
import { PixelButton, PixelDivider, PixelPanel, PixelSlot } from './PixelFrame';
import { PixelAurumCoin, PixelItemSprite } from './PixelSprites';
import { VeinsOverlay } from './VeinsOverlay';

const CATEGORIES: ItemCategory[] = ['Todos', 'Armas', 'Escudos', 'Armaduras', 'Relíquias', 'Consumíveis'];
const TOTAL_SLOTS = 20;

export const InventoryProposal: React.FC<{ showGrid?: boolean; showVeins?: boolean }> = ({
  showGrid = false,
  showVeins = true,
}) => {
  const [category, setCategory] = useState<ItemCategory>('Todos');
  const [selectedId, setSelectedId] = useState<string>(INVENTORY_ITEMS[0].id);
  const [feedback, setFeedback] = useState<string | null>(null);

  const filteredItems =
    category === 'Todos'
      ? INVENTORY_ITEMS
      : INVENTORY_ITEMS.filter((item) => item.category === category);

  const selectedItem: MolimoItem =
    filteredItems.find((i) => i.id === selectedId) || filteredItems[0] || INVENTORY_ITEMS[0];

  const handleAction = (verb: string) => {
    setFeedback(`${verb}: ${selectedItem.name}`);
    setTimeout(() => setFeedback(null), 2200);
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">02. Proposta de Inventário</h3>
          <p className="text-sm text-[#A89B82]">
            Grelha modular com hierarquia de raridade por moldura metálica, separadores limpos e inspetor tático à direita.
          </p>
        </div>
        <div className="font-mono text-xs text-[#D6CCB8] tabular-nums">
          Capacidade: {INVENTORY_ITEMS.length} / {TOTAL_SLOTS} espaços
        </div>
      </div>

      <PixelPanel
        variant="ancestral"
        veins={showVeins}
        veinsOpacity={0.075}
        veinsOffset={[24, 16]}
        className="p-5 md:p-6 relative"
      >
        {showGrid && <div className="absolute inset-0 pixel-grid-overlay pointer-events-none z-20" />}

        {/* Header Strip */}
        <div className="flex flex-wrap items-center justify-between gap-4 pb-4">
          <div className="flex items-center gap-3">
            <div className="w-3 h-3 bg-[#E8CD8A] shadow-[0_0_0_2px_#7A5A32]" aria-hidden="true" />
            <h4 className="font-pixel text-lg text-[#F4EFE4] tracking-wide">Mochila Real da Guardiã</h4>
          </div>

          <div className="flex items-center gap-2 font-mono text-xs text-[#E8CD8A] tabular-nums bg-[#110F0D] px-3 py-1.5 shadow-[inset_0_0_0_2px_#5E4B38]">
            <PixelAurumCoin size={14} />
            <span>1.450 Aurum</span>
          </div>
        </div>

        {/* Category Filter Tabs */}
        <div className="flex flex-wrap items-center gap-1.5 pb-5">
          {CATEGORIES.map((cat) => {
            const active = category === cat;
            return (
              <button
                key={cat}
                type="button"
                onClick={() => {
                  setCategory(cat);
                  const firstMatch =
                    cat === 'Todos' ? INVENTORY_ITEMS[0] : INVENTORY_ITEMS.find((i) => i.category === cat);
                  if (firstMatch) setSelectedId(firstMatch.id);
                }}
                className={`font-pixel px-3 py-1.5 text-xs whitespace-nowrap shrink-0 transition-colors cursor-pointer ${
                  active
                    ? 'bg-[#C99E4C] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#F4EFE4,0_0_0_2px_#0A0807]'
                    : 'bg-[#26211B] text-[#D6CCB8] hover:text-[#F4EFE4] shadow-[inset_0_0_0_2px_#5E4B38]'
                }`}
              >
                {cat}
              </button>
            );
          })}
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
          {/* Left: 5x4 Pixel Slot Grid */}
          <div className="lg:col-span-7 relative overflow-hidden bg-[#14110E] p-4 shadow-[inset_2px_2px_0_0_#0A0807,inset_0_0_0_2px_#5E4B38]">
            {showVeins && <VeinsOverlay opacity={0.08} offsetX={88} offsetY={44} className="z-0" />}
            <div className="relative z-10 grid grid-cols-4 sm:grid-cols-5 gap-3 justify-items-center">
              {Array.from({ length: TOTAL_SLOTS }).map((_, index) => {
                const item = filteredItems[index];
                if (!item) {
                  return (
                    <PixelSlot key={`empty-${index}`} sizeClass="w-16 h-16">
                      <div className="w-2 h-2 bg-[#26211B]" aria-hidden="true" />
                    </PixelSlot>
                  );
                }

                return (
                  <PixelSlot
                    key={item.id}
                    rarity={item.rarity}
                    quantity={item.quantity}
                    selected={selectedItem.id === item.id}
                    onClick={() => setSelectedId(item.id)}
                    label={item.name}
                    sizeClass="w-16 h-16"
                  >
                    <PixelItemSprite sprite={item.sprite} size={38} />
                  </PixelSlot>
                );
              })}
            </div>
          </div>

          {/* Right: Selected Item Inspector */}
          <div className="lg:col-span-5 relative overflow-hidden bg-[#1D1915] p-5 shadow-[inset_0_2px_0_0_#7A5A32,inset_0_0_0_2px_#5E4B38]">
            {showVeins && <VeinsOverlay opacity={0.055} offsetX={180} offsetY={70} className="z-0" />}
            <div className="relative z-10">
            <div className="flex items-start gap-4">
              {/* Magnified Pedestal */}
              <div className="w-20 h-20 bg-[#110F0D] shadow-[inset_2px_2px_0_0_#0A0807,0_0_0_2px_#C99E4C] flex items-center justify-center shrink-0">
                <PixelItemSprite sprite={selectedItem.sprite} size={52} />
              </div>

              <div className="min-w-0 flex-1 space-y-1">
                <div className="font-pixel text-lg text-[#F4EFE4] leading-snug">{selectedItem.name}</div>
                <div className="flex items-center gap-2 text-xs text-[#A89B82]">
                  <span>{selectedItem.category}</span>
                  <span aria-hidden="true">·</span>
                  <span
                    className={
                      selectedItem.rarity === 'Sagrado'
                        ? 'text-[#E8CD8A] font-medium'
                        : selectedItem.rarity === 'Nobre'
                        ? 'text-[#C99E4C]'
                        : 'text-[#D6CCB8]'
                    }
                  >
                    {selectedItem.rarity}
                  </span>
                </div>
                <div className="flex items-center gap-1.5 font-mono text-xs text-[#D6CCB8] pt-1 tabular-nums">
                  <PixelAurumCoin size={12} />
                  <span>Valor: {selectedItem.price}</span>
                </div>
              </div>
            </div>

            <PixelDivider className="my-4" />

            <p className="text-sm text-[#D6CCB8] leading-relaxed">{selectedItem.description}</p>

            {/* Attributes Table */}
            <div className="mt-4 bg-[#14110E] p-3 shadow-[inset_0_0_0_2px_#3E3429] space-y-2">
              {selectedItem.stats.map((stat) => (
                <div key={stat.label} className="flex items-center justify-between text-xs">
                  <span className="text-[#A89B82]">{stat.label}</span>
                  <span className="font-mono font-semibold text-[#F4EFE4] tabular-nums">{stat.value}</span>
                </div>
              ))}
            </div>

            {/* Action Buttons */}
            <div className="mt-5 flex flex-wrap items-center gap-2.5">
              <PixelButton
                variant="primary"
                size="sm"
                onClick={() => handleAction(selectedItem.category === 'Consumíveis' ? 'Consumido' : 'Equipado')}
              >
                {selectedItem.category === 'Consumíveis' ? 'Usar Item' : 'Equipar'}
              </PixelButton>
              <PixelButton variant="secondary" size="sm" onClick={() => handleAction('Inspecionado')}>
                Detalhes
              </PixelButton>
              <PixelButton variant="danger" size="sm" onClick={() => handleAction('Marcado para descarte')}>
                Descartar
              </PixelButton>
            </div>

            {feedback && (
              <div className="mt-3 px-3 py-1.5 bg-[#26211B] border border-[#C99E4C] text-xs font-pixel text-[#E8CD8A]">
                {feedback}
              </div>
            )}
            </div>
          </div>
        </div>
      </PixelPanel>
    </div>
  );
};
