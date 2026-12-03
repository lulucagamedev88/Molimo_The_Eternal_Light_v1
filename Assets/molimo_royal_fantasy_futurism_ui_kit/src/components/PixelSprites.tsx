import React from 'react';
import { SpriteKey } from '../data/molimoData';

interface SpriteProps {
  sprite: SpriteKey;
  size?: number;
  className?: string;
}

/**
 * Hand-crafted pixel-exact 16x16 SVG sprites using shapeRendering="crispEdges".
 * Palette strictly follows Molimo's Ivory, Champagne Gold, Antique Gold,
 * Bronze, Umber, Charcoal, Olive Moss, and Solar Amber. Zero laser weapons.
 */
export const PixelItemSprite: React.FC<SpriteProps> = ({
  sprite,
  size = 32,
  className = '',
}) => {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 16 16"
      shapeRendering="crispEdges"
      className={`pixel-art shrink-0 ${className}`}
      aria-hidden="true"
    >
      {sprite === 'sword_aurora' && (
        <>
          {/* Futuristic-ancestral ivory blade with bronze kinetic fuller & gold crossguard */}
          <rect x="12" y="1" width="2" height="2" fill="#F4EFE4" />
          <rect x="11" y="2" width="2" height="2" fill="#F4EFE4" />
          <rect x="10" y="3" width="2" height="2" fill="#D6CCB8" />
          <rect x="9" y="4" width="2" height="2" fill="#F4EFE4" />
          <rect x="8" y="5" width="2" height="2" fill="#C98A32" />
          <rect x="7" y="6" width="2" height="2" fill="#F4EFE4" />
          <rect x="6" y="7" width="2" height="2" fill="#C98A32" />
          <rect x="5" y="8" width="2" height="2" fill="#D6CCB8" />
          {/* Bronze fuller spine */}
          <rect x="11" y="1" width="1" height="1" fill="#E8CD8A" />
          <rect x="10" y="2" width="1" height="1" fill="#7A5A32" />
          <rect x="9" y="3" width="1" height="1" fill="#7A5A32" />
          <rect x="8" y="4" width="1" height="1" fill="#E8CD8A" />
          <rect x="7" y="5" width="1" height="1" fill="#7A5A32" />
          <rect x="6" y="6" width="1" height="1" fill="#7A5A32" />
          {/* Royal wing crossguard */}
          <rect x="3" y="8" width="2" height="1" fill="#E8CD8A" />
          <rect x="4" y="9" width="3" height="1" fill="#C99E4C" />
          <rect x="6" y="10" width="2" height="2" fill="#C99E4C" />
          <rect x="5" y="10" width="1" height="1" fill="#C98A32" />
          {/* Grip & pommel */}
          <rect x="3" y="11" width="2" height="1" fill="#5E4B38" />
          <rect x="2" y="12" width="2" height="1" fill="#7A5A32" />
          <rect x="1" y="13" width="2" height="2" fill="#E8CD8A" />
          <rect x="1" y="14" width="1" height="1" fill="#C99E4C" />
        </>
      )}

      {sprite === 'sword_solstice' && (
        <>
          <rect x="12" y="1" width="3" height="1" fill="#E8CD8A" />
          <rect x="11" y="2" width="3" height="2" fill="#D6CCB8" />
          <rect x="10" y="3" width="3" height="2" fill="#F4EFE4" />
          <rect x="9" y="4" width="2" height="2" fill="#7A5A32" />
          <rect x="8" y="5" width="3" height="2" fill="#D6CCB8" />
          <rect x="7" y="6" width="2" height="2" fill="#C99E4C" />
          <rect x="6" y="7" width="3" height="2" fill="#D6CCB8" />
          <rect x="5" y="8" width="2" height="2" fill="#7A5A32" />
          {/* Heavy solar crossguard */}
          <rect x="3" y="8" width="1" height="2" fill="#C99E4C" />
          <rect x="4" y="9" width="3" height="2" fill="#E8CD8A" />
          <rect x="6" y="11" width="2" height="1" fill="#C99E4C" />
          <rect x="5" y="10" width="1" height="1" fill="#C98A32" />
          <rect x="3" y="11" width="2" height="2" fill="#5E4B38" />
          <rect x="1" y="13" width="2" height="2" fill="#C99E4C" />
        </>
      )}

      {sprite === 'dagger_obsidian' && (
        <>
          <rect x="11" y="3" width="2" height="2" fill="#A89B82" />
          <rect x="10" y="4" width="2" height="2" fill="#5E4B38" />
          <rect x="9" y="5" width="2" height="2" fill="#332C24" />
          <rect x="8" y="6" width="2" height="2" fill="#5E4B38" />
          <rect x="7" y="7" width="2" height="2" fill="#332C24" />
          <rect x="5" y="8" width="3" height="1" fill="#C99E4C" />
          <rect x="6" y="9" width="2" height="2" fill="#7A5A32" />
          <rect x="4" y="10" width="2" height="2" fill="#5E4B38" />
          <rect x="3" y="12" width="2" height="1" fill="#C99E4C" />
        </>
      )}

      {sprite === 'shield_aegis' && (
        <>
          {/* Hexagonal Ivory & Gold Ancestral Shield */}
          <rect x="5" y="1" width="6" height="1" fill="#E8CD8A" />
          <rect x="3" y="2" width="10" height="1" fill="#C99E4C" />
          <rect x="2" y="3" width="12" height="7" fill="#7A5A32" />
          <rect x="3" y="3" width="10" height="6" fill="#F4EFE4" />
          <rect x="4" y="4" width="8" height="5" fill="#D6CCB8" />
          {/* Inner bronze frame & solar core */}
          <rect x="5" y="4" width="6" height="4" fill="#26211B" />
          <rect x="6" y="5" width="4" height="3" fill="#C99E4C" />
          <rect x="7" y="5" width="2" height="2" fill="#C98A32" />
          <rect x="7" y="5" width="1" height="1" fill="#F4EFE4" />
          {/* Tapered bottom */}
          <rect x="3" y="10" width="10" height="2" fill="#C99E4C" />
          <rect x="4" y="10" width="8" height="2" fill="#F4EFE4" />
          <rect x="5" y="12" width="6" height="2" fill="#C99E4C" />
          <rect x="6" y="12" width="4" height="1" fill="#D6CCB8" />
          <rect x="7" y="14" width="2" height="1" fill="#E8CD8A" />
        </>
      )}

      {sprite === 'shield_bronze' && (
        <>
          <rect x="5" y="2" width="6" height="1" fill="#C99E4C" />
          <rect x="3" y="3" width="10" height="2" fill="#7A5A32" />
          <rect x="2" y="5" width="12" height="6" fill="#7A5A32" />
          <rect x="4" y="4" width="8" height="8" fill="#5E4B38" />
          <rect x="5" y="5" width="6" height="6" fill="#C99E4C" />
          <rect x="6" y="6" width="4" height="4" fill="#332C24" />
          <rect x="7" y="7" width="2" height="2" fill="#E8CD8A" />
          <rect x="3" y="11" width="10" height="2" fill="#7A5A32" />
          <rect x="5" y="13" width="6" height="1" fill="#5E4B38" />
        </>
      )}

      {sprite === 'crown_filigree' && (
        <>
          <rect x="7" y="2" width="2" height="2" fill="#E8CD8A" />
          <rect x="3" y="4" width="2" height="2" fill="#C99E4C" />
          <rect x="11" y="4" width="2" height="2" fill="#C99E4C" />
          <rect x="7" y="4" width="2" height="2" fill="#F4EFE4" />
          <rect x="2" y="6" width="12" height="2" fill="#C99E4C" />
          <rect x="4" y="6" width="8" height="1" fill="#E8CD8A" />
          <rect x="2" y="8" width="12" height="3" fill="#7A5A32" />
          <rect x="3" y="9" width="10" height="2" fill="#F4EFE4" />
          <rect x="7" y="9" width="2" height="2" fill="#C98A32" />
          <rect x="3" y="11" width="10" height="1" fill="#C99E4C" />
        </>
      )}

      {sprite === 'chest_ivory' && (
        <>
          {/* Royal shoulder pauldrons & ivory cuirass */}
          <rect x="2" y="2" width="3" height="3" fill="#C99E4C" />
          <rect x="11" y="2" width="3" height="3" fill="#C99E4C" />
          <rect x="3" y="2" width="2" height="1" fill="#E8CD8A" />
          <rect x="11" y="2" width="2" height="1" fill="#E8CD8A" />
          <rect x="4" y="3" width="8" height="3" fill="#F4EFE4" />
          <rect x="5" y="3" width="6" height="1" fill="#26211B" />
          <rect x="4" y="6" width="8" height="6" fill="#D6CCB8" />
          <rect x="5" y="6" width="6" height="5" fill="#F4EFE4" />
          {/* Gold harness & core */}
          <rect x="7" y="5" width="2" height="7" fill="#C99E4C" />
          <rect x="6" y="6" width="4" height="2" fill="#E8CD8A" />
          <rect x="7" y="6" width="2" height="2" fill="#C98A32" />
          <rect x="4" y="12" width="8" height="2" fill="#7A5A32" />
          <rect x="5" y="12" width="6" height="1" fill="#C99E4C" />
        </>
      )}

      {sprite === 'cloak_desert' && (
        <>
          <rect x="5" y="2" width="6" height="2" fill="#C99E4C" />
          <rect x="7" y="3" width="2" height="1" fill="#E8CD8A" />
          <rect x="4" y="4" width="8" height="3" fill="#5B6E43" />
          <rect x="3" y="7" width="10" height="4" fill="#5B6E43" />
          <rect x="5" y="5" width="6" height="6" fill="#7B9456" />
          <rect x="6" y="4" width="4" height="9" fill="#A89B82" />
          <rect x="2" y="11" width="4" height="3" fill="#5E4B38" />
          <rect x="10" y="11" width="4" height="3" fill="#5E4B38" />
          <rect x="5" y="12" width="6" height="2" fill="#D6CCB8" />
        </>
      )}

      {sprite === 'greaves_bronze' && (
        <>
          <rect x="3" y="2" width="4" height="4" fill="#C99E4C" />
          <rect x="9" y="2" width="4" height="4" fill="#C99E4C" />
          <rect x="4" y="3" width="2" height="2" fill="#E8CD8A" />
          <rect x="10" y="3" width="2" height="2" fill="#E8CD8A" />
          <rect x="3" y="6" width="4" height="5" fill="#7A5A32" />
          <rect x="9" y="6" width="4" height="5" fill="#7A5A32" />
          <rect x="4" y="7" width="2" height="3" fill="#D6CCB8" />
          <rect x="10" y="7" width="2" height="3" fill="#D6CCB8" />
          <rect x="2" y="11" width="5" height="3" fill="#5E4B38" />
          <rect x="9" y="11" width="5" height="3" fill="#5E4B38" />
          <rect x="2" y="13" width="5" height="1" fill="#C99E4C" />
          <rect x="9" y="13" width="5" height="1" fill="#C99E4C" />
        </>
      )}

      {sprite === 'ring_solar' && (
        <>
          <rect x="6" y="2" width="4" height="2" fill="#E8CD8A" />
          <rect x="7" y="2" width="2" height="2" fill="#C98A32" />
          <rect x="5" y="4" width="6" height="1" fill="#C99E4C" />
          <rect x="3" y="5" width="2" height="6" fill="#C99E4C" />
          <rect x="11" y="5" width="2" height="6" fill="#7A5A32" />
          <rect x="4" y="5" width="1" height="5" fill="#E8CD8A" />
          <rect x="4" y="11" width="8" height="2" fill="#7A5A32" />
          <rect x="5" y="12" width="6" height="1" fill="#C99E4C" />
        </>
      )}

      {sprite === 'amulet_goddess' && (
        <>
          <rect x="5" y="1" width="1" height="3" fill="#C99E4C" />
          <rect x="10" y="1" width="1" height="3" fill="#C99E4C" />
          <rect x="6" y="4" width="4" height="1" fill="#E8CD8A" />
          <rect x="5" y="5" width="6" height="6" fill="#C99E4C" />
          <rect x="4" y="6" width="8" height="4" fill="#7A5A32" />
          <rect x="5" y="6" width="6" height="4" fill="#F4EFE4" />
          <rect x="7" y="7" width="2" height="2" fill="#C98A32" />
          <rect x="6" y="11" width="4" height="2" fill="#E8CD8A" />
          <rect x="7" y="13" width="2" height="2" fill="#C99E4C" />
        </>
      )}

      {sprite === 'elixir_sap' && (
        <>
          {/* Gold stopper & glass flask with olive-sage botanical sap */}
          <rect x="6" y="1" width="4" height="2" fill="#C99E4C" />
          <rect x="7" y="1" width="2" height="1" fill="#E8CD8A" />
          <rect x="6" y="3" width="4" height="2" fill="#D6CCB8" />
          <rect x="4" y="5" width="8" height="2" fill="#D6CCB8" />
          <rect x="3" y="7" width="10" height="6" fill="#F4EFE4" />
          <rect x="4" y="8" width="8" height="4" fill="#5B6E43" />
          <rect x="5" y="8" width="5" height="3" fill="#7B9456" />
          <rect x="5" y="9" width="2" height="1" fill="#F4EFE4" />
          <rect x="4" y="13" width="8" height="2" fill="#C99E4C" />
        </>
      )}

      {sprite === 'amber_shard' && (
        <>
          <rect x="7" y="2" width="2" height="2" fill="#E8CD8A" />
          <rect x="6" y="4" width="4" height="2" fill="#C98A32" />
          <rect x="5" y="6" width="6" height="4" fill="#C98A32" />
          <rect x="6" y="5" width="2" height="4" fill="#F4EFE4" />
          <rect x="5" y="10" width="6" height="2" fill="#7A5A32" />
          <rect x="6" y="12" width="4" height="2" fill="#5E4B38" />
        </>
      )}

      {sprite === 'relic_light' && (
        <>
          {/* Diamond Eternal Light Relic */}
          <rect x="7" y="1" width="2" height="2" fill="#F4EFE4" />
          <rect x="5" y="3" width="6" height="2" fill="#E8CD8A" />
          <rect x="3" y="5" width="10" height="4" fill="#C99E4C" />
          <rect x="5" y="5" width="6" height="4" fill="#F4EFE4" />
          <rect x="6" y="6" width="4" height="2" fill="#C98A32" />
          <rect x="5" y="9" width="6" height="3" fill="#C99E4C" />
          <rect x="7" y="12" width="2" height="3" fill="#7A5A32" />
        </>
      )}

      {sprite === 'seal_royal' && (
        <>
          <rect x="4" y="2" width="8" height="12" fill="#7A5A32" />
          <rect x="3" y="4" width="10" height="8" fill="#C99E4C" />
          <rect x="5" y="4" width="6" height="8" fill="#26211B" />
          <rect x="6" y="5" width="4" height="6" fill="#E8CD8A" />
          <rect x="7" y="6" width="2" height="4" fill="#F4EFE4" />
          <rect x="7" y="1" width="2" height="1" fill="#E8CD8A" />
          <rect x="7" y="14" width="2" height="1" fill="#E8CD8A" />
        </>
      )}
    </svg>
  );
};

export const PixelCrestEmblem: React.FC<{ size?: number; className?: string }> = ({
  size = 40,
  className = '',
}) => (
  <svg
    width={size}
    height={size}
    viewBox="0 0 20 20"
    shapeRendering="crispEdges"
    className={`pixel-art shrink-0 ${className}`}
    aria-hidden="true"
  >
    {/* Royal sun-guardian diamond crest */}
    <rect x="9" y="1" width="2" height="2" fill="#E8CD8A" />
    <rect x="8" y="3" width="4" height="1" fill="#C99E4C" />
    <rect x="6" y="4" width="8" height="2" fill="#7A5A32" />
    <rect x="4" y="6" width="12" height="8" fill="#26211B" />
    <rect x="3" y="7" width="14" height="6" fill="#C99E4C" />
    <rect x="4" y="7" width="12" height="6" fill="#1A1714" />
    <rect x="6" y="6" width="8" height="8" fill="#F4EFE4" />
    <rect x="7" y="7" width="6" height="6" fill="#26211B" />
    <rect x="8" y="8" width="4" height="4" fill="#E8CD8A" />
    <rect x="9" y="9" width="2" height="2" fill="#F4EFE4" />
    <rect x="6" y="14" width="8" height="2" fill="#7A5A32" />
    <rect x="8" y="16" width="4" height="1" fill="#C99E4C" />
    <rect x="9" y="17" width="2" height="2" fill="#E8CD8A" />
    {/* Lateral crown wings */}
    <rect x="1" y="9" width="2" height="2" fill="#E8CD8A" />
    <rect x="17" y="9" width="2" height="2" fill="#E8CD8A" />
  </svg>
);

export const PixelAurumCoin: React.FC<{ size?: number }> = ({ size = 16 }) => (
  <svg
    width={size}
    height={size}
    viewBox="0 0 12 12"
    shapeRendering="crispEdges"
    className="pixel-art shrink-0"
    aria-hidden="true"
  >
    <rect x="4" y="1" width="4" height="1" fill="#E8CD8A" />
    <rect x="2" y="2" width="8" height="8" fill="#C99E4C" />
    <rect x="1" y="4" width="10" height="4" fill="#C99E4C" />
    <rect x="3" y="3" width="6" height="6" fill="#7A5A32" />
    <rect x="4" y="3" width="4" height="6" fill="#E8CD8A" />
    <rect x="5" y="4" width="2" height="4" fill="#F4EFE4" />
    <rect x="4" y="10" width="4" height="1" fill="#7A5A32" />
  </svg>
);

export const PixelCornerOrnament: React.FC<{
  corner: 'tl' | 'tr' | 'bl' | 'br';
  size?: number;
}> = ({ corner, size = 16 }) => {
  const transformMap = {
    tl: '',
    tr: 'scale(-1, 1)',
    bl: 'scale(1, -1)',
    br: 'scale(-1, -1)',
  };

  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 8 8"
      shapeRendering="crispEdges"
      className="pixel-art pointer-events-none select-none"
      style={{ transform: transformMap[corner] }}
      aria-hidden="true"
    >
      <rect x="0" y="0" width="2" height="2" fill="#F4EFE4" />
      <rect x="2" y="0" width="4" height="1" fill="#E8CD8A" />
      <rect x="0" y="2" width="1" height="4" fill="#E8CD8A" />
      <rect x="2" y="2" width="2" height="2" fill="#C99E4C" />
      <rect x="4" y="1" width="3" height="1" fill="#7A5A32" />
      <rect x="1" y="4" width="1" height="3" fill="#7A5A32" />
    </svg>
  );
};

/**
 * Silhueta de demonstração de Kim (24x24px) — placeholder cerimonial sem inventar traços definitivos,
 * preparado para receber o retrato oficial da protagonista.
 */
export const PixelKimDemoPortrait: React.FC<{
  size?: number;
  critical?: boolean;
  className?: string;
}> = ({ size = 72, critical = false, className = '' }) => (
  <svg
    width={size}
    height={size}
    viewBox="0 0 24 24"
    shapeRendering="crispEdges"
    className={`pixel-art shrink-0 ${className}`}
    aria-label="Retrato de demonstração da protagonista Kim"
  >
    {/* Fundo escuro com halo ancestral discreto */}
    <rect x="0" y="0" width="24" height="24" fill="#110F0D" />
    <rect x="2" y="2" width="20" height="20" fill="#161310" />
    <rect x="11" y="2" width="2" height="1" fill={critical ? '#9E4737' : '#7A5A32'} />
    <rect x="8" y="3" width="8" height="1" fill={critical ? '#7C2424' : '#3E3429'} />

    {/* Coroa / diadema simbólico da guardiã */}
    <rect x="11" y="3" width="2" height="2" fill="#E8CD8A" />
    <rect x="8" y="4" width="2" height="2" fill="#C99E4C" />
    <rect x="14" y="4" width="2" height="2" fill="#C99E4C" />
    <rect x="9" y="5" width="6" height="1" fill="#F4EFE4" />

    {/* Silhueta velada da cabeça e ombros (sem detalhes definitivos do rosto) */}
    <rect x="8" y="6" width="8" height="2" fill="#332C24" />
    <rect x="7" y="8" width="10" height="5" fill="#26211B" />
    <rect x="9" y="7" width="6" height="5" fill="#1A1714" />
    <rect x="10" y="8" width="4" height="3" fill="#3E3429" />
    <rect x="11" y="9" width="2" height="1" fill={critical ? '#C76D5C' : '#E8CD8A'} />

    {/* Pescoço, manto de marfim e ombreiras reais */}
    <rect x="9" y="13" width="6" height="2" fill="#5E4B38" />
    <rect x="5" y="15" width="14" height="7" fill="#26211B" />
    <rect x="6" y="15" width="12" height="6" fill="#332C24" />
    <rect x="4" y="16" width="3" height="3" fill="#C99E4C" />
    <rect x="17" y="16" width="3" height="3" fill="#C99E4C" />
    <rect x="5" y="16" width="2" height="1" fill="#E8CD8A" />
    <rect x="17" y="16" width="2" height="1" fill="#E8CD8A" />
    <rect x="8" y="16" width="8" height="6" fill="#D6CCB8" />
    <rect x="9" y="16" width="6" height="6" fill="#F4EFE4" />

    {/* Emblema central no peitoral */}
    <rect x="11" y="16" width="2" height="6" fill="#C99E4C" />
    <rect x="10" y="17" width="4" height="2" fill="#E8CD8A" />
    <rect x="11" y="17" width="2" height="2" fill={critical ? '#7C2424' : '#5B6E43'} />
  </svg>
);

export const PixelSpecialCrest: React.FC<{
  size?: number;
  ready?: boolean;
  className?: string;
}> = ({ size = 16, ready = false, className = '' }) => (
  <svg
    width={size}
    height={size}
    viewBox="0 0 16 16"
    shapeRendering="crispEdges"
    className={`pixel-art shrink-0 ${className}`}
    aria-hidden="true"
  >
    <rect x="7" y="1" width="2" height="2" fill={ready ? '#F4EFE4' : '#7A5A32'} />
    <rect x="5" y="3" width="6" height="2" fill={ready ? '#E8CD8A' : '#5E4B38'} />
    <rect x="3" y="5" width="10" height="6" fill={ready ? '#C99E4C' : '#3E3429'} />
    <rect x="5" y="5" width="6" height="6" fill={ready ? '#F4EFE4' : '#7A5A32'} />
    <rect x="6" y="6" width="4" height="4" fill={ready ? '#E8CD8A' : '#26211B'} />
    <rect x="7" y="7" width="2" height="2" fill={ready ? '#F4EFE4' : '#C99E4C'} />
    <rect x="5" y="11" width="6" height="2" fill={ready ? '#E8CD8A' : '#5E4B38'} />
    <rect x="7" y="13" width="2" height="2" fill={ready ? '#F4EFE4' : '#7A5A32'} />
    <rect x="1" y="7" width="2" height="2" fill={ready ? '#E8CD8A' : '#5E4B38'} />
    <rect x="13" y="7" width="2" height="2" fill={ready ? '#E8CD8A' : '#5E4B38'} />
  </svg>
);

export const PixelMenuCrest: React.FC<{ width?: number; className?: string }> = ({
  width = 144,
  className = '',
}) => (
  <svg
    width={width}
    height={Math.round((width * 32) / 48)}
    viewBox="0 0 48 32"
    shapeRendering="crispEdges"
    className={`pixel-art shrink-0 ${className}`}
    aria-hidden="true"
  >
    <rect x="22" y="2" width="4" height="2" fill="#E8CD8A" />
    <rect x="20" y="4" width="8" height="2" fill="#C99E4C" />
    <rect x="18" y="6" width="12" height="2" fill="#7A5A32" />
    <rect x="16" y="8" width="16" height="12" fill="#0A0807" />
    <rect x="17" y="9" width="14" height="10" fill="#C99E4C" />
    <rect x="18" y="10" width="12" height="8" fill="#1A1714" />
    <rect x="20" y="10" width="8" height="8" fill="#F4EFE4" />
    <rect x="21" y="11" width="6" height="6" fill="#26211B" />
    <rect x="22" y="12" width="4" height="4" fill="#E8CD8A" />
    <rect x="23" y="13" width="2" height="2" fill="#F4EFE4" />
    <rect x="18" y="20" width="12" height="2" fill="#7A5A32" />
    <rect x="20" y="22" width="8" height="2" fill="#C99E4C" />
    <rect x="22" y="24" width="4" height="3" fill="#E8CD8A" />
    {/* Royal ancestral wings */}
    <rect x="6" y="13" width="10" height="2" fill="#7A5A32" />
    <rect x="8" y="12" width="8" height="1" fill="#C99E4C" />
    <rect x="3" y="14" width="5" height="2" fill="#C99E4C" />
    <rect x="2" y="15" width="2" height="1" fill="#E8CD8A" />
    <rect x="32" y="13" width="10" height="2" fill="#7A5A32" />
    <rect x="32" y="12" width="8" height="1" fill="#C99E4C" />
    <rect x="40" y="14" width="5" height="2" fill="#C99E4C" />
    <rect x="44" y="15" width="2" height="1" fill="#E8CD8A" />
  </svg>
);

export const PixelMenuDivider: React.FC<{ width?: number; className?: string }> = ({
  width = 288,
  className = '',
}) => (
  <svg
    width={width}
    height={Math.round((width * 10) / 96)}
    viewBox="0 0 96 10"
    shapeRendering="crispEdges"
    className={`pixel-art shrink-0 ${className}`}
    aria-hidden="true"
  >
    <rect x="2" y="4" width="92" height="2" fill="#7A5A32" />
    <rect x="10" y="4" width="76" height="1" fill="#C99E4C" />
    <rect x="0" y="4" width="4" height="2" fill="#E8CD8A" />
    <rect x="92" y="4" width="4" height="2" fill="#E8CD8A" />
    <rect x="44" y="1" width="8" height="8" fill="#C99E4C" />
    <rect x="46" y="2" width="4" height="6" fill="#F4EFE4" />
    <rect x="38" y="3" width="4" height="4" fill="#E8CD8A" />
    <rect x="54" y="3" width="4" height="4" fill="#E8CD8A" />
  </svg>
);

export type MapMarkerKind = 'kim' | 'objective' | 'poi' | 'important' | 'locked';

export const PixelMapMarker: React.FC<{
  kind: MapMarkerKind;
  size?: number;
  className?: string;
}> = ({ kind, size = 24, className = '' }) => (
  <svg
    width={size}
    height={size}
    viewBox="0 0 16 16"
    shapeRendering="crispEdges"
    className={`pixel-art shrink-0 ${className}`}
    aria-hidden="true"
  >
    {kind === 'kim' && (
      <>
        {/* Exclusive Guardian Diamond Crown in Champagne Gold & Royal Ivory */}
        <rect x="7" y="0" width="2" height="2" fill="#F4EFE4" />
        <rect x="4" y="2" width="1" height="2" fill="#E8CD8A" />
        <rect x="11" y="2" width="1" height="2" fill="#E8CD8A" />
        <rect x="6" y="2" width="4" height="1" fill="#0A0807" />
        <rect x="4" y="3" width="8" height="10" fill="#0A0807" />
        <rect x="2" y="5" width="12" height="6" fill="#0A0807" />
        <rect x="7" y="2" width="2" height="12" fill="#C99E4C" />
        <rect x="5" y="4" width="6" height="8" fill="#C99E4C" />
        <rect x="3" y="6" width="10" height="4" fill="#C99E4C" />
        <rect x="6" y="4" width="4" height="8" fill="#E8CD8A" />
        <rect x="4" y="6" width="8" height="4" fill="#E8CD8A" />
        <rect x="7" y="5" width="2" height="6" fill="#F4EFE4" />
        <rect x="5" y="7" width="6" height="2" fill="#F4EFE4" />
      </>
    )}
    {kind === 'objective' && (
      <>
        <rect x="6" y="1" width="4" height="14" fill="#0A0807" />
        <rect x="1" y="6" width="14" height="4" fill="#0A0807" />
        <rect x="3" y="3" width="10" height="10" fill="#0A0807" />
        <rect x="7" y="2" width="2" height="12" fill="#C99E4C" />
        <rect x="2" y="7" width="12" height="2" fill="#C99E4C" />
        <rect x="4" y="4" width="8" height="8" fill="#C98A32" />
        <rect x="6" y="6" width="4" height="4" fill="#E8CD8A" />
        <rect x="7" y="7" width="2" height="2" fill="#F4EFE4" />
      </>
    )}
    {kind === 'poi' && (
      <>
        <rect x="5" y="2" width="6" height="12" fill="#0A0807" />
        <rect x="4" y="4" width="8" height="9" fill="#0A0807" />
        <rect x="6" y="3" width="4" height="10" fill="#C99E4C" />
        <rect x="5" y="5" width="6" height="7" fill="#5B6E43" />
        <rect x="6" y="6" width="4" height="4" fill="#7B9456" />
        <rect x="7" y="7" width="2" height="2" fill="#E8CD8A" />
        <rect x="4" y="13" width="8" height="2" fill="#7A5A32" />
      </>
    )}
    {kind === 'important' && (
      <>
        <rect x="4" y="2" width="8" height="12" fill="#0A0807" />
        <rect x="2" y="4" width="12" height="8" fill="#0A0807" />
        <rect x="5" y="3" width="6" height="10" fill="#7A5A32" />
        <rect x="3" y="5" width="10" height="6" fill="#7A5A32" />
        <rect x="5" y="4" width="6" height="8" fill="#C99E4C" />
        <rect x="4" y="5" width="8" height="6" fill="#C99E4C" />
        <rect x="6" y="6" width="4" height="4" fill="#D6CCB8" />
        <rect x="7" y="7" width="2" height="2" fill="#0A0807" />
      </>
    )}
    {kind === 'locked' && (
      <>
        <rect x="5" y="2" width="6" height="5" fill="#0A0807" />
        <rect x="6" y="3" width="4" height="3" fill="#A89B82" />
        <rect x="7" y="4" width="2" height="2" fill="#0A0807" />
        <rect x="3" y="6" width="10" height="8" fill="#0A0807" />
        <rect x="4" y="7" width="8" height="6" fill="#9E4737" />
        <rect x="5" y="8" width="6" height="4" fill="#5E4B38" />
        <rect x="7" y="9" width="2" height="3" fill="#E8CD8A" />
      </>
    )}
  </svg>
);

export const PixelCompassRose: React.FC<{ size?: number; className?: string }> = ({
  size = 64,
  className = '',
}) => (
  <svg
    width={size}
    height={size}
    viewBox="0 0 32 32"
    shapeRendering="crispEdges"
    className={`pixel-art shrink-0 ${className}`}
    aria-hidden="true"
  >
    {/* Outer octagonal bronze/gold ring */}
    <rect x="10" y="2" width="12" height="28" fill="#0A0807" />
    <rect x="2" y="10" width="28" height="12" fill="#0A0807" />
    <rect x="6" y="6" width="20" height="20" fill="#0A0807" />
    <rect x="11" y="3" width="10" height="26" fill="#332C24" />
    <rect x="3" y="11" width="26" height="10" fill="#332C24" />
    <rect x="7" y="7" width="18" height="18" fill="#1A1714" />
    <rect x="10" y="4" width="12" height="1" fill="#C99E4C" />
    <rect x="10" y="27" width="12" height="1" fill="#7A5A32" />
    <rect x="4" y="10" width="1" height="12" fill="#C99E4C" />
    <rect x="27" y="10" width="1" height="12" fill="#7A5A32" />
    {/* Minor diagonal points */}
    <rect x="8" y="8" width="2" height="2" fill="#7A5A32" />
    <rect x="22" y="8" width="2" height="2" fill="#7A5A32" />
    <rect x="8" y="22" width="2" height="2" fill="#7A5A32" />
    <rect x="22" y="22" width="2" height="2" fill="#7A5A32" />
    {/* North needle (bright Ivory/Champagne) */}
    <rect x="15" y="4" width="2" height="10" fill="#F4EFE4" />
    <rect x="14" y="9" width="1" height="5" fill="#E8CD8A" />
    <rect x="17" y="9" width="1" height="5" fill="#C99E4C" />
    {/* South needle */}
    <rect x="15" y="18" width="2" height="10" fill="#7A5A32" />
    <rect x="14" y="18" width="1" height="5" fill="#C99E4C" />
    <rect x="17" y="18" width="1" height="5" fill="#5E4B38" />
    {/* West & East needles */}
    <rect x="4" y="15" width="10" height="2" fill="#E8CD8A" />
    <rect x="18" y="15" width="10" height="2" fill="#C99E4C" />
    {/* Center royal hub */}
    <rect x="13" y="13" width="6" height="6" fill="#0A0807" />
    <rect x="14" y="14" width="4" height="4" fill="#C99E4C" />
    <rect x="15" y="15" width="2" height="2" fill="#F4EFE4" />
  </svg>
);

