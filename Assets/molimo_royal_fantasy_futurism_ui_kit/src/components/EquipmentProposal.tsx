import React, { useState } from 'react';
import { INITIAL_EQUIPMENT, INVENTORY_ITEMS, MolimoItem } from '../data/molimoData';
import { PixelButton, PixelDivider, PixelPanel, PixelSlot } from './PixelFrame';
import { PixelItemSprite } from './PixelSprites';
import { VeinsOverlay } from './VeinsOverlay';

export const EquipmentProposal: React.FC<{ showGrid?: boolean; showVeins?: boolean }> = ({
  showGrid = false,
  showVeins = true,
}) => {
  const [slots, setSlots] = useState(INITIAL_EQUIPMENT);
  const [selectedSlotId, setSelectedSlotId] = useState<string>('Arma Principal');

  const selectedSlot = slots.find((s) => s.id === selectedSlotId) || slots[0];
  const leftSlots = slots.filter((s) => s.position === 'left');
  const rightSlots = slots.filter((s) => s.position === 'right');

  // Alternative items available in inventory for the active slot
  const compatibleItems = INVENTORY_ITEMS.filter(
    (item) => item.equipSlot === selectedSlot.id && item.id !== selectedSlot.item?.id
  );

  const equipAlternative = (item: MolimoItem) => {
    setSlots((prev) =>
      prev.map((slot) => (slot.id === selectedSlot.id ? { ...slot, item } : slot))
    );
  };

  // Compute aggregate stats from equipped pieces
  const equippedWeapon = slots.find((s) => s.id === 'Arma Principal')?.item;
  const attackScore = equippedWeapon?.id === 'espada-solsticio' ? 56 : equippedWeapon?.id === 'adaga-obsidiana' ? 29 : 48;
  const defenseScore = 112;
  const resonanceScore = 40;
  const speedScore = equippedWeapon?.id === 'espada-solsticio' ? '95%' : equippedWeapon?.id === 'adaga-obsidiana' ? '135%' : '118%';

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">03. Proposta de Equipamento</h3>
          <p className="text-sm text-[#A89B82]">
            Diagrama cerimonial em pixel art representando a armadura da guardiã de forma simbólica, conectado aos encaixes reais.
          </p>
        </div>
        <div className="font-mono text-xs text-[#E8CD8A] tabular-nums">
          Conjunto: Herança de Marfim (5/8)
        </div>
      </div>

      <PixelPanel
        variant="ancestral"
        veins={showVeins}
        veinsOpacity={0.075}
        veinsOffset={[52, 30]}
        className="p-5 md:p-6 relative"
      >
        {showGrid && <div className="absolute inset-0 pixel-grid-overlay pointer-events-none z-20" />}

        <div className="flex flex-wrap items-center justify-between gap-4 pb-5">
          <div className="flex items-center gap-3">
            <div className="w-3 h-3 bg-[#C99E4C] shadow-[0_0_0_2px_#7A5A32]" aria-hidden="true" />
            <h4 className="font-pixel text-lg text-[#F4EFE4]">Arsenal Real &amp; Relíquias</h4>
          </div>
          <span className="text-xs text-[#A89B82]">Selecione qualquer encaixe para inspecionar ou trocar</span>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-stretch">
          {/* Paper-Doll Symbolic Crest & Connected Slots */}
          <div className="lg:col-span-8 relative overflow-hidden bg-[#14110E] p-5 shadow-[inset_2px_2px_0_0_#0A0807,inset_0_0_0_2px_#5E4B38] flex flex-col justify-between">
            {showVeins && <VeinsOverlay opacity={0.095} offsetX={110} offsetY={20} className="z-0" />}
            <div className="relative z-10 grid grid-cols-3 gap-4 items-center">
              {/* Left Column: Armor Slots */}
              <div className="space-y-3">
                {leftSlots.map((slot) => (
                  <div key={slot.id} className="flex items-center gap-3">
                    <PixelSlot
                      rarity={slot.item?.rarity}
                      selected={selectedSlotId === slot.id}
                      onClick={() => setSelectedSlotId(slot.id)}
                      label={slot.label}
                      sizeClass="w-14 h-14 shrink-0"
                    >
                      {slot.item && <PixelItemSprite sprite={slot.item.sprite} size={34} />}
                    </PixelSlot>
                    <div className="min-w-0 hidden sm:block">
                      <div className="font-pixel text-xs text-[#E8CD8A] truncate">{slot.label}</div>
                      <div className="text-[11px] text-[#A89B82] truncate">
                        {slot.item ? slot.item.name : 'Vazio'}
                      </div>
                    </div>
                  </div>
                ))}
              </div>

              {/* Center: Symbolic Royal Armor Silhouette in Crisp Pixel Art (No Character Face) */}
              <div className="flex flex-col items-center justify-center py-2">
                <div className="relative p-4 bg-[#1A1714] shadow-[inset_0_0_0_2px_#7A5A32,0_0_0_2px_#0A0807]">
                  <svg
                    width="128"
                    height="176"
                    viewBox="0 0 32 44"
                    shapeRendering="crispEdges"
                    className="pixel-art"
                    aria-label="Diagrama geométrico da armadura real"
                  >
                    {/* Subtle geometric background altar lines */}
                    <rect x="15" y="1" width="2" height="42" fill="#26211B" />
                    <rect x="4" y="18" width="24" height="2" fill="#26211B" />
                    <rect x="10" y="6" width="12" height="12" fill="none" stroke="#332C24" strokeWidth="1" />

                    {/* Royal Crown / Diadem Silhouette */}
                    <rect x="15" y="2" width="2" height="2" fill="#E8CD8A" />
                    <rect x="11" y="4" width="10" height="2" fill="#C99E4C" />
                    <rect x="12" y="6" width="8" height="3" fill="#26211B" />
                    <rect x="14" y="6" width="4" height="2" fill="#7A5A32" />

                    {/* Pauldrons & Ivory Cuirass */}
                    <rect x="6" y="10" width="5" height="4" fill="#C99E4C" />
                    <rect x="21" y="10" width="5" height="4" fill="#C99E4C" />
                    <rect x="7" y="10" width="3" height="1" fill="#F4EFE4" />
                    <rect x="22" y="10" width="3" height="1" fill="#F4EFE4" />
                    <rect x="10" y="11" width="12" height="11" fill="#F4EFE4" />
                    <rect x="11" y="12" width="10" height="9" fill="#D6CCB8" />
                    {/* Gold Vertical Spine & Solar Core */}
                    <rect x="15" y="11" width="2" height="14" fill="#C99E4C" />
                    <rect x="14" y="14" width="4" height="4" fill="#26211B" />
                    <rect x="15" y="15" width="2" height="2" fill="#C98A32" />

                    {/* Waist & Royal Tassels */}
                    <rect x="10" y="22" width="12" height="2" fill="#7A5A32" />
                    <rect x="9" y="24" width="4" height="7" fill="#5B6E43" />
                    <rect x="19" y="24" width="4" height="7" fill="#5B6E43" />
                    <rect x="13" y="24" width="6" height="6" fill="#F4EFE4" />
                    <rect x="14" y="25" width="4" height="5" fill="#C99E4C" />

                    {/* Greaves */}
                    <rect x="10" y="31" width="4" height="9" fill="#7A5A32" />
                    <rect x="18" y="31" width="4" height="9" fill="#7A5A32" />
                    <rect x="11" y="32" width="2" height="6" fill="#D6CCB8" />
                    <rect x="19" y="32" width="2" height="6" fill="#D6CCB8" />
                    <rect x="9" y="40" width="5" height="2" fill="#C99E4C" />
                    <rect x="18" y="40" width="5" height="2" fill="#C99E4C" />
                  </svg>
                </div>
                <span className="font-pixel text-[11px] text-[#A89B82] mt-2 text-center">
                  Diagrama da Guardiã
                </span>
              </div>

              {/* Right Column: Weapon, Shield & Relics */}
              <div className="space-y-3">
                {rightSlots.map((slot) => (
                  <div key={slot.id} className="flex items-center justify-end gap-3">
                    <div className="min-w-0 text-right hidden sm:block">
                      <div className="font-pixel text-xs text-[#E8CD8A] truncate">{slot.label}</div>
                      <div className="text-[11px] text-[#A89B82] truncate">
                        {slot.item ? slot.item.name : 'Vazio'}
                      </div>
                    </div>
                    <PixelSlot
                      rarity={slot.item?.rarity}
                      selected={selectedSlotId === slot.id}
                      onClick={() => setSelectedSlotId(slot.id)}
                      label={slot.label}
                      sizeClass="w-14 h-14 shrink-0"
                    >
                      {slot.item && <PixelItemSprite sprite={slot.item.sprite} size={34} />}
                    </PixelSlot>
                  </div>
                ))}
              </div>
            </div>

            {/* Aggregate Stats Strip */}
            <div className="relative z-10 mt-6 pt-4 border-t-2 border-[#26211B] grid grid-cols-2 sm:grid-cols-4 gap-3">
              {[
                { label: 'Ataque', value: String(attackScore) },
                { label: 'Defesa', value: String(defenseScore) },
                { label: 'Ressonância', value: String(resonanceScore) },
                { label: 'Agilidade', value: speedScore },
              ].map((st) => (
                <div key={st.label} className="bg-[#1A1714] px-3 py-2 shadow-[inset_0_0_0_2px_#3E3429]">
                  <div className="text-[11px] text-[#A89B82]">{st.label}</div>
                  <div className="font-mono text-base font-bold text-[#F4EFE4] tabular-nums">{st.value}</div>
                </div>
              ))}
            </div>
          </div>

          {/* Right Inspector & Quick Swap */}
          <div className="lg:col-span-4 relative overflow-hidden bg-[#1D1915] p-5 shadow-[inset_0_2px_0_0_#7A5A32,inset_0_0_0_2px_#5E4B38] flex flex-col justify-between">
            {showVeins && <VeinsOverlay opacity={0.055} offsetX={20} offsetY={120} className="z-0" />}
            <div className="relative z-10">
              <div className="text-xs text-[#A89B82]">Encaixe Selecionado</div>
              <div className="font-pixel text-lg text-[#E8CD8A]">{selectedSlot.label}</div>

              {selectedSlot.item ? (
                <div className="mt-4 space-y-4">
                  <div className="flex items-center gap-3">
                    <div className="w-16 h-16 bg-[#110F0D] shadow-[inset_0_0_0_2px_#C99E4C] flex items-center justify-center shrink-0">
                      <PixelItemSprite sprite={selectedSlot.item.sprite} size={42} />
                    </div>
                    <div>
                      <div className="font-pixel text-base text-[#F4EFE4]">{selectedSlot.item.name}</div>
                      <div className="text-xs text-[#C99E4C]">{selectedSlot.item.rarity}</div>
                    </div>
                  </div>

                  <p className="text-xs text-[#D6CCB8] leading-relaxed">{selectedSlot.item.description}</p>

                  <div className="bg-[#14110E] p-3 shadow-[inset_0_0_0_2px_#3E3429] space-y-1.5">
                    {selectedSlot.item.stats.map((s) => (
                      <div key={s.label} className="flex justify-between text-xs">
                        <span className="text-[#A89B82]">{s.label}</span>
                        <span className="font-mono text-[#F4EFE4] tabular-nums">{s.value}</span>
                      </div>
                    ))}
                  </div>
                </div>
              ) : (
                <p className="mt-4 text-sm text-[#A89B82]">Nenhum item equipado neste espaço.</p>
              )}

              {compatibleItems.length > 0 && (
                <>
                  <PixelDivider className="my-4" />
                  <div className="space-y-2">
                    <div className="text-xs text-[#A89B82]">Alternativas na Mochila:</div>
                    {compatibleItems.map((alt) => (
                      <div
                        key={alt.id}
                        className="flex items-center justify-between gap-2 p-2 bg-[#14110E] shadow-[inset_0_0_0_2px_#5E4B38]"
                      >
                        <div className="flex items-center gap-2.5 min-w-0">
                          <PixelItemSprite sprite={alt.sprite} size={26} />
                          <div className="min-w-0">
                            <div className="font-pixel text-xs text-[#F4EFE4] truncate">{alt.name}</div>
                            <div className="text-[10px] text-[#A89B82]">{alt.stats[0]?.label}: {alt.stats[0]?.value}</div>
                          </div>
                        </div>
                        <PixelButton size="sm" variant="secondary" onClick={() => equipAlternative(alt)}>
                          Trocar
                        </PixelButton>
                      </div>
                    ))}
                  </div>
                </>
              )}
            </div>
          </div>
        </div>
      </PixelPanel>
    </div>
  );
};
