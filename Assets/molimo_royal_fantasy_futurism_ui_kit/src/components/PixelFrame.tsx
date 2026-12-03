import React from 'react';
import { PixelCornerOrnament } from './PixelSprites';
import { VeinsOverlay } from './VeinsOverlay';
import { ItemRarity } from '../data/molimoData';

export type PanelVariant = 'simple' | 'royal' | 'ancestral';

interface PixelPanelProps {
  children: React.ReactNode;
  variant?: PanelVariant;
  ornaments?: boolean;
  veins?: boolean;
  veinsOpacity?: number;
  veinsOffset?: [number, number];
  className?: string;
}

export const PixelPanel: React.FC<PixelPanelProps> = ({
  children,
  variant = 'royal',
  ornaments = true,
  veins = false,
  veinsOpacity = 0.08,
  veinsOffset = [0, 0],
  className = '',
}) => {
  const frameClass =
    variant === 'simple'
      ? 'pixel-box-simple'
      : variant === 'ancestral'
      ? 'pixel-box-ancestral'
      : 'pixel-box-royal';

  return (
    <div className={`relative overflow-hidden ${frameClass} ${className}`}>
      {veins && (
        <VeinsOverlay
          opacity={veinsOpacity}
          offsetX={veinsOffset[0]}
          offsetY={veinsOffset[1]}
          className="z-0"
        />
      )}
      {ornaments && variant !== 'simple' && (
        <>
          <span className="absolute top-0 left-0 z-20">
            <PixelCornerOrnament corner="tl" size={variant === 'ancestral' ? 18 : 14} />
          </span>
          <span className="absolute top-0 right-0 z-20">
            <PixelCornerOrnament corner="tr" size={variant === 'ancestral' ? 18 : 14} />
          </span>
          <span className="absolute bottom-0 left-0 z-20">
            <PixelCornerOrnament corner="bl" size={variant === 'ancestral' ? 18 : 14} />
          </span>
          <span className="absolute bottom-0 right-0 z-20">
            <PixelCornerOrnament corner="br" size={variant === 'ancestral' ? 18 : 14} />
          </span>
        </>
      )}
      <div className="relative z-10 h-full">{children}</div>
    </div>
  );
};

interface PixelButtonProps extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: 'primary' | 'secondary' | 'danger' | 'ghost';
  size?: 'sm' | 'md';
}

export const PixelButton: React.FC<PixelButtonProps> = ({
  children,
  variant = 'primary',
  size = 'md',
  disabled,
  className = '',
  ...props
}) => {
  const sizeClasses =
    size === 'sm' ? 'px-3 py-1.5 text-xs min-h-[36px]' : 'px-5 py-2.5 text-sm min-h-[42px]';

  const variantClasses = disabled
    ? 'bg-[#26211B] text-[#7A6E5B] cursor-not-allowed shadow-[inset_0_0_0_2px_#3E3429,0_0_0_2px_#0A0807]'
    : variant === 'primary'
    ? 'bg-[#C99E4C] text-[#110F0D] font-bold shadow-[inset_0_2px_0_0_#F4EFE4,inset_2px_0_0_0_#E8CD8A,inset_-2px_-2px_0_0_#7A5A32,0_0_0_2px_#0A0807,0_3px_0_0_#0A0807] hover:bg-[#E8CD8A] active:translate-y-[2px] active:shadow-[inset_0_2px_0_0_#7A5A32,0_0_0_2px_#0A0807]'
    : variant === 'danger'
    ? 'bg-[#9E4737] text-[#F4EFE4] font-semibold shadow-[inset_0_2px_0_0_#C76D5C,inset_-2px_-2px_0_0_#5C2319,0_0_0_2px_#0A0807,0_3px_0_0_#0A0807] hover:bg-[#B25442] active:translate-y-[2px] active:shadow-[inset_0_2px_0_0_#5C2319,0_0_0_2px_#0A0807]'
    : variant === 'ghost'
    ? 'bg-transparent text-[#D6CCB8] hover:text-[#F4EFE4] hover:bg-[#26211B] shadow-[inset_0_0_0_2px_#5E4B38]'
    : 'bg-[#26211B] text-[#F4EFE4] font-medium shadow-[inset_0_2px_0_0_#7A5A32,inset_2px_0_0_0_#5E4B38,inset_-2px_-2px_0_0_#110F0D,0_0_0_2px_#0A0807,0_3px_0_0_#0A0807] hover:bg-[#332C24] hover:shadow-[inset_0_2px_0_0_#C99E4C,inset_-2px_-2px_0_0_#110F0D,0_0_0_2px_#0A0807,0_3px_0_0_#0A0807] active:translate-y-[2px]';

  return (
    <button
      type="button"
      disabled={disabled}
      className={`font-pixel inline-flex items-center justify-center gap-2 whitespace-nowrap shrink-0 transition-transform duration-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#E8CD8A] cursor-pointer ${sizeClasses} ${variantClasses} ${className}`}
      {...props}
    >
      {children}
    </button>
  );
};

export const PixelDivider: React.FC<{ className?: string }> = ({ className = '' }) => (
  <div className={`flex items-center gap-3 w-full ${className}`} aria-hidden="true">
    <div className="h-[2px] flex-1 bg-[#5E4B38]" />
    <svg width="24" height="10" viewBox="0 0 24 10" shapeRendering="crispEdges" className="pixel-art shrink-0">
      <rect x="0" y="4" width="6" height="2" fill="#7A5A32" />
      <rect x="7" y="3" width="2" height="4" fill="#C99E4C" />
      <rect x="10" y="1" width="4" height="8" fill="#C99E4C" />
      <rect x="11" y="2" width="2" height="6" fill="#F4EFE4" />
      <rect x="15" y="3" width="2" height="4" fill="#C99E4C" />
      <rect x="18" y="4" width="6" height="2" fill="#7A5A32" />
    </svg>
    <div className="h-[2px] flex-1 bg-[#5E4B38]" />
  </div>
);

interface PixelProgressBarProps {
  label: string;
  current: number;
  max: number;
  tone: 'olive' | 'amber' | 'clay' | 'gold';
  segments?: number;
  statusText?: string;
}

export const PixelProgressBar: React.FC<PixelProgressBarProps> = ({
  label,
  current,
  max,
  tone,
  segments = 10,
  statusText,
}) => {
  const pct = Math.max(0, Math.min(100, (current / max) * 100));
  const filledSegments = Math.round((pct / 100) * segments);

  const palette = {
    olive: { fill: '#5B6E43', top: '#7B9456', bottom: '#3B482B' },
    amber: { fill: '#C98A32', top: '#E8CD8A', bottom: '#7A5A32' },
    clay: { fill: '#9E4737', top: '#C76D5C', bottom: '#5C2319' },
    gold: { fill: '#C99E4C', top: '#F4EFE4', bottom: '#7A5A32' },
  }[tone];

  return (
    <div className="space-y-1.5">
      <div className="flex items-center justify-between gap-3 text-xs">
        <span className="font-pixel text-[#D6CCB8] tracking-wide">{label}</span>
        <div className="flex items-center gap-2 font-mono tabular-nums">
          {statusText && <span className="text-[11px] text-[#A89B82]">{statusText}</span>}
          <span className="text-[#F4EFE4] font-semibold">
            {current}/{max}
          </span>
        </div>
      </div>
      <div
        className="p-[2px] bg-[#0A0807] shadow-[inset_0_0_0_2px_#5E4B38]"
        role="progressbar"
        aria-valuenow={current}
        aria-valuemin={0}
        aria-valuemax={max}
        aria-label={label}
      >
        <div className="grid gap-[2px]" style={{ gridTemplateColumns: `repeat(${segments}, minmax(0, 1fr))` }}>
          {Array.from({ length: segments }).map((_, idx) => {
            const active = idx < filledSegments;
            return (
              <div
                key={idx}
                className="h-3 transition-opacity duration-150"
                style={{
                  backgroundColor: active ? palette.fill : '#1E1A15',
                  boxShadow: active
                    ? `inset 0 2px 0 0 ${palette.top}, inset 0 -2px 0 0 ${palette.bottom}`
                    : 'inset 0 1px 0 0 #14110E',
                }}
              />
            );
          })}
        </div>
      </div>
    </div>
  );
};

interface PixelSlotProps {
  selected?: boolean;
  rarity?: ItemRarity;
  onClick?: () => void;
  children?: React.ReactNode;
  quantity?: number;
  label?: string;
  sizeClass?: string;
}

export const PixelSlot: React.FC<PixelSlotProps> = ({
  selected = false,
  rarity,
  onClick,
  children,
  quantity,
  label,
  sizeClass = 'w-16 h-16',
}) => {
  const rarityClass =
    rarity === 'Sagrado'
      ? 'pixel-slot-sacred'
      : rarity === 'Nobre'
      ? 'pixel-slot-gold'
      : 'pixel-slot-recessed';

  const Tag = onClick ? 'button' : 'div';

  return (
    <Tag
      {...(onClick ? { type: 'button', onClick } : {})}
      aria-label={label}
      className={`relative flex items-center justify-center ${sizeClass} ${rarityClass} transition-transform duration-100 ${
        onClick ? 'cursor-pointer hover:-translate-y-0.5 focus-visible:outline-2 focus-visible:outline-[#E8CD8A]' : ''
      } ${selected ? 'ring-2 ring-[#F4EFE4] bg-[#2D251B]' : ''}`}
    >
      {children}
      {typeof quantity === 'number' && quantity > 1 && (
        <span className="absolute bottom-1 right-1 px-1 bg-[#110F0D] text-[#F4EFE4] font-mono text-[11px] leading-tight tabular-nums border border-[#7A5A32]">
          {quantity}
        </span>
      )}
    </Tag>
  );
};
