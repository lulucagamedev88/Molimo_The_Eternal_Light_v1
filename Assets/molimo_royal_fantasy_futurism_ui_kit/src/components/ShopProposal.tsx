import React, { useState } from 'react';
import { INVENTORY_ITEMS, MolimoItem, SHOP_STOCK } from '../data/molimoData';
import { PixelButton, PixelDivider, PixelPanel, PixelSlot } from './PixelFrame';
import { PixelAurumCoin, PixelItemSprite } from './PixelSprites';
import { VeinsOverlay } from './VeinsOverlay';

export const ShopProposal: React.FC<{ showGrid?: boolean; showVeins?: boolean }> = ({
  showGrid = false,
  showVeins = true,
}) => {
  const [mode, setMode] = useState<'buy' | 'sell'>('buy');
  const [balance, setBalance] = useState(1450);
  const [stock, setStock] = useState<MolimoItem[]>(SHOP_STOCK);
  const [sellBag, setSellBag] = useState<MolimoItem[]>(INVENTORY_ITEMS.slice(8, 14));
  const [selectedId, setSelectedId] = useState<string>(SHOP_STOCK[0].id);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);

  const activeList = mode === 'buy' ? stock : sellBag;
  const selectedItem = activeList.find((i) => i.id === selectedId) || activeList[0] || null;

  const unitPrice = selectedItem
    ? mode === 'buy'
      ? selectedItem.price
      : Math.floor(selectedItem.price * 0.6)
    : 0;

  const canAfford = mode === 'sell' || balance >= unitPrice;
  const hasStock = selectedItem ? (mode === 'buy' ? (selectedItem.stock ?? 0) > 0 : selectedItem.quantity > 0) : false;

  const confirmTransaction = () => {
    if (!selectedItem) return;
    if (mode === 'buy' && canAfford && hasStock) {
      setBalance((b) => b - unitPrice);
      setStock((prev) =>
        prev.map((item) =>
          item.id === selectedItem.id ? { ...item, stock: Math.max(0, (item.stock ?? 1) - 1) } : item
        )
      );
      setNotice(`Adquirido: ${selectedItem.name} (-${unitPrice} Aurum)`);
    } else if (mode === 'sell' && hasStock) {
      setBalance((b) => b + unitPrice);
      setSellBag((prev) =>
        prev
          .map((item) =>
            item.id === selectedItem.id ? { ...item, quantity: item.quantity - 1 } : item
          )
          .filter((item) => item.quantity > 0)
      );
      setNotice(`Vendido: ${selectedItem.name} (+${unitPrice} Aurum)`);
    }
    setConfirmOpen(false);
    setTimeout(() => setNotice(null), 2600);
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h3 className="font-pixel text-xl text-[#F4EFE4]">04. Proposta de Loja &amp; Confirmação</h3>
          <p className="text-sm text-[#A89B82]">
            Balcão comercial de relíquias e suprimentos com alternância Comprar/Vender, saldo visível e janela de confirmação integrada.
          </p>
        </div>
        <div className="text-xs text-[#A89B82]">Clique em &ldquo;Comprar&rdquo; ou &ldquo;Vender&rdquo; para avaliar o modal</div>
      </div>

      <PixelPanel
        variant="ancestral"
        veins={showVeins}
        veinsOpacity={0.075}
        veinsOffset={[70, 50]}
        className="p-5 md:p-6 relative"
      >
        {showGrid && <div className="absolute inset-0 pixel-grid-overlay pointer-events-none z-20" />}

        {/* Top Merchant Header */}
        <div className="flex flex-wrap items-center justify-between gap-4 pb-5">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-[#110F0D] shadow-[inset_0_0_0_2px_#C99E4C] flex items-center justify-center shrink-0">
              <PixelAurumCoin size={20} />
            </div>
            <div>
              <h4 className="font-pixel text-lg text-[#F4EFE4]">Relicário do Nômade</h4>
              <div className="text-xs text-[#A89B82]">Comerciante das Ruínas de Solis</div>
            </div>
          </div>

          <div className="flex items-center gap-4">
            <div className="flex items-center gap-1.5 bg-[#110F0D] p-1 shadow-[inset_0_0_0_2px_#5E4B38]">
              <button
                type="button"
                onClick={() => {
                  setMode('buy');
                  if (stock[0]) setSelectedId(stock[0].id);
                }}
                className={`font-pixel px-3 py-1 text-xs cursor-pointer transition-colors ${
                  mode === 'buy' ? 'bg-[#C99E4C] text-[#110F0D] font-bold' : 'text-[#D6CCB8] hover:text-[#F4EFE4]'
                }`}
              >
                Comprar
              </button>
              <button
                type="button"
                onClick={() => {
                  setMode('sell');
                  if (sellBag[0]) setSelectedId(sellBag[0].id);
                }}
                className={`font-pixel px-3 py-1 text-xs cursor-pointer transition-colors ${
                  mode === 'sell' ? 'bg-[#C99E4C] text-[#110F0D] font-bold' : 'text-[#D6CCB8] hover:text-[#F4EFE4]'
                }`}
              >
                Vender
              </button>
            </div>

            <div className="flex items-center gap-2 font-mono text-sm text-[#E8CD8A] tabular-nums bg-[#110F0D] px-3.5 py-2 shadow-[inset_0_0_0_2px_#C99E4C]">
              <PixelAurumCoin size={16} />
              <span className="font-bold">{balance.toLocaleString('pt-PT')}</span>
            </div>
          </div>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
          {/* Item List */}
          <div className="lg:col-span-7 relative overflow-hidden bg-[#14110E] p-3 shadow-[inset_2px_2px_0_0_#0A0807,inset_0_0_0_2px_#5E4B38]">
            {showVeins && <VeinsOverlay opacity={0.065} offsetX={140} offsetY={12} className="z-0" />}
            <div className="relative z-10 space-y-2">
            {activeList.length === 0 ? (
              <div className="p-8 text-center text-sm text-[#A89B82]">
                Nenhum item disponível para venda nesta aba.
              </div>
            ) : (
              activeList.map((item) => {
                const isSelected = selectedItem?.id === item.id;
                const price = mode === 'buy' ? item.price : Math.floor(item.price * 0.6);
                const count = mode === 'buy' ? item.stock ?? 0 : item.quantity;

                return (
                  <button
                    key={item.id}
                    type="button"
                    onClick={() => setSelectedId(item.id)}
                    className={`w-full flex items-center justify-between gap-3 p-2.5 text-left transition-colors cursor-pointer ${
                      isSelected
                        ? 'bg-[#26211B]/95 shadow-[inset_0_0_0_2px_#E8CD8A]'
                        : 'bg-[#1A1714]/92 hover:bg-[#221D18] shadow-[inset_0_0_0_2px_#3E3429]'
                    }`}
                  >
                    <div className="flex items-center gap-3 min-w-0">
                      <PixelSlot rarity={item.rarity} sizeClass="w-12 h-12 shrink-0">
                        <PixelItemSprite sprite={item.sprite} size={30} />
                      </PixelSlot>
                      <div className="min-w-0">
                        <div className="font-pixel text-sm text-[#F4EFE4] truncate">{item.name}</div>
                        <div className="text-xs text-[#A89B82]">
                          {item.category} · Estoque: <span className="font-mono tabular-nums">{count}</span>
                        </div>
                      </div>
                    </div>

                    <div className="flex items-center gap-1.5 font-mono text-sm tabular-nums shrink-0 pr-1">
                      <PixelAurumCoin size={14} />
                      <span className={mode === 'buy' && balance < price ? 'text-[#E07A68]' : 'text-[#E8CD8A] font-semibold'}>
                        {price}
                      </span>
                    </div>
                  </button>
                );
              })
            )}
            </div>
          </div>

          {/* Transaction Inspector */}
          <div className="lg:col-span-5 relative overflow-hidden bg-[#1D1915] p-5 shadow-[inset_0_2px_0_0_#7A5A32,inset_0_0_0_2px_#5E4B38]">
            {showVeins && <VeinsOverlay opacity={0.055} offsetX={40} offsetY={90} className="z-0" />}
            <div className="relative z-10">
            {selectedItem ? (
              <>
                <div className="flex items-start gap-4">
                  <div className="w-18 h-18 bg-[#110F0D] shadow-[inset_0_0_0_2px_#C99E4C] flex items-center justify-center shrink-0">
                    <PixelItemSprite sprite={selectedItem.sprite} size={44} />
                  </div>
                  <div className="min-w-0">
                    <div className="font-pixel text-lg text-[#F4EFE4]">{selectedItem.name}</div>
                    <div className="text-xs text-[#C99E4C] mt-0.5">{selectedItem.rarity} · {selectedItem.category}</div>
                  </div>
                </div>

                <PixelDivider className="my-4" />

                <p className="text-sm text-[#D6CCB8] leading-relaxed">{selectedItem.description}</p>

                <div className="mt-4 bg-[#14110E] p-3 shadow-[inset_0_0_0_2px_#3E3429] space-y-2 text-xs">
                  <div className="flex justify-between">
                    <span className="text-[#A89B82]">{mode === 'buy' ? 'Preço de Compra' : 'Valor de Retorno'}</span>
                    <span className="font-mono font-bold text-[#E8CD8A] tabular-nums">{unitPrice} Aurum</span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-[#A89B82]">Saldo após operação</span>
                    <span className="font-mono text-[#F4EFE4] tabular-nums">
                      {(mode === 'buy' ? balance - unitPrice : balance + unitPrice).toLocaleString('pt-PT')} Aurum
                    </span>
                  </div>
                </div>

                <div className="mt-5 flex items-center gap-3">
                  <PixelButton
                    variant="primary"
                    disabled={!canAfford || !hasStock}
                    onClick={() => setConfirmOpen(true)}
                    className="w-full"
                  >
                    {!hasStock
                      ? 'Esgotado'
                      : !canAfford
                      ? 'Aurum Insuficiente'
                      : mode === 'buy'
                      ? `Comprar por ${unitPrice}`
                      : `Vender por ${unitPrice}`}
                  </PixelButton>
                </div>
              </>
            ) : (
              <div className="text-sm text-[#A89B82]">Selecione um produto para negociar.</div>
            )}

            {notice && (
              <div className="mt-3 px-3 py-2 bg-[#26211B] border border-[#7B9456] font-pixel text-xs text-[#F4EFE4]">
                {notice}
              </div>
            )}
            </div>
          </div>
        </div>

        {/* Pixel-Art Confirmation Modal Overlay */}
        {confirmOpen && selectedItem && (
          <div
            className="absolute inset-0 z-30 bg-[#0A0807]/80 flex items-center justify-center p-4"
            role="dialog"
            aria-modal="true"
            aria-labelledby="confirm-modal-title"
          >
            <PixelPanel
              variant="ancestral"
              veins={showVeins}
              veinsOpacity={0.085}
              veinsOffset={[25, 35]}
              className="w-full max-w-md p-6 bg-[#1A1714]"
            >
              <h5 id="confirm-modal-title" className="font-pixel text-lg text-[#E8CD8A]">
                {mode === 'buy' ? 'Confirmar Aquisição' : 'Confirmar Venda'}
              </h5>
              <PixelDivider className="my-3" />
              <div className="flex items-center gap-4 my-4">
                <PixelSlot rarity={selectedItem.rarity} sizeClass="w-16 h-16 shrink-0">
                  <PixelItemSprite sprite={selectedItem.sprite} size={38} />
                </PixelSlot>
                <div className="text-sm text-[#D6CCB8] leading-relaxed">
                  Deseja {mode === 'buy' ? 'adquirir' : 'vender'}{' '}
                  <strong className="text-[#F4EFE4]">{selectedItem.name}</strong> por{' '}
                  <strong className="font-mono text-[#E8CD8A]">{unitPrice} Aurum</strong>?
                </div>
              </div>
              <div className="flex items-center justify-end gap-3 pt-2">
                <PixelButton variant="secondary" size="sm" onClick={() => setConfirmOpen(false)}>
                  Cancelar
                </PixelButton>
                <PixelButton variant="primary" size="sm" onClick={confirmTransaction}>
                  Confirmar
                </PixelButton>
              </div>
            </PixelPanel>
          </div>
        )}
      </PixelPanel>
    </div>
  );
};
