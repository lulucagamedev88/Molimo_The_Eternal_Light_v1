export type SpriteKey =
  | 'sword_aurora'
  | 'sword_solstice'
  | 'dagger_obsidian'
  | 'shield_aegis'
  | 'shield_bronze'
  | 'crown_filigree'
  | 'chest_ivory'
  | 'cloak_desert'
  | 'ring_solar'
  | 'amulet_goddess'
  | 'greaves_bronze'
  | 'elixir_sap'
  | 'amber_shard'
  | 'relic_light'
  | 'seal_royal';

export type ItemCategory = 'Todos' | 'Armas' | 'Escudos' | 'Armaduras' | 'Relíquias' | 'Consumíveis';
export type ItemRarity = 'Comum' | 'Nobre' | 'Sagrado';

export interface MolimoItem {
  id: string;
  name: string;
  category: Exclude<ItemCategory, 'Todos'>;
  rarity: ItemRarity;
  sprite: SpriteKey;
  quantity: number;
  price: number;
  stock?: number;
  description: string;
  stats: { label: string; value: string }[];
  equipSlot?: string;
}

export interface PaletteSwatch {
  name: string;
  role: string;
  hex: string;
  group: '60% Fundos & Pedra' | '30% Marfim, Bronze & Terra' | '10% Ouro Real & Acentos Naturais';
  contrastNote: string;
}

export const MOLIMO_PALETTE: PaletteSwatch[] = [
  {
    name: 'Obsidiana Profunda',
    role: 'Fundo base & contornos externos',
    hex: '#110F0D',
    group: '60% Fundos & Pedra',
    contrastNote: 'Contraste máximo para dourados e marfim',
  },
  {
    name: 'Basalto Carvão',
    role: 'Superfície principal dos painéis',
    hex: '#1A1714',
    group: '60% Fundos & Pedra',
    contrastNote: 'Leitura limpa sem cansaço visual',
  },
  {
    name: 'Umbra Desolada',
    role: 'Sub-painéis & molduras internas',
    hex: '#26211B',
    group: '60% Fundos & Pedra',
    contrastNote: 'Separação sutil por valor tonal',
  },
  {
    name: 'Pedra Ancestral',
    role: 'Slots rebaixados & áreas inativas',
    hex: '#332C24',
    group: '60% Fundos & Pedra',
    contrastNote: 'Textura terrosa discreta',
  },
  {
    name: 'Marfim Real',
    role: 'Tipografia nobre & placas da armadura',
    hex: '#F4EFE4',
    group: '30% Marfim, Bronze & Terra',
    contrastNote: '14.2:1 sobre Basalto Carvão',
  },
  {
    name: 'Pergaminho Antigo',
    role: 'Textos descritivos & rótulos médios',
    hex: '#D6CCB8',
    group: '30% Marfim, Bronze & Terra',
    contrastNote: '10.6:1 sobre Basalto Carvão',
  },
  {
    name: 'Areia do Deserto',
    role: 'Metadados, legendas & valores secundários',
    hex: '#A89B82',
    group: '30% Marfim, Bronze & Terra',
    contrastNote: '6.2:1 sobre Basalto Carvão',
  },
  {
    name: 'Terra Sombria',
    role: 'Chanfros inferiores & divisores',
    hex: '#5E4B38',
    group: '30% Marfim, Bronze & Terra',
    contrastNote: 'Sombra estrutural das bordas',
  },
  {
    name: 'Bronze Nobre',
    role: 'Ornamentos secundários & engrenagens',
    hex: '#7A5A32',
    group: '30% Marfim, Bronze & Terra',
    contrastNote: 'Transição metálica entre terra e ouro',
  },
  {
    name: 'Ouro Antigo',
    role: 'Molduras reais, ícones & destaques',
    hex: '#C99E4C',
    group: '10% Ouro Real & Acentos Naturais',
    contrastNote: 'Assinatura visual da realeza de Molimo',
  },
  {
    name: 'Ouro Champanhe',
    role: 'Luz especular em cantos & seleção ativa',
    hex: '#E8CD8A',
    group: '10% Ouro Real & Acentos Naturais',
    contrastNote: 'Pixel highlight superior esquerdo',
  },
  {
    name: 'Musgo Oliva',
    role: 'Barra de vitalidade & flora do mundo',
    hex: '#5B6E43',
    group: '10% Ouro Real & Acentos Naturais',
    contrastNote: 'Verde orgânico sem saturação artificial',
  },
  {
    name: 'Sálvia Guardiã',
    role: 'Brilho natural da vida & cura',
    hex: '#7B9456',
    group: '10% Ouro Real & Acentos Naturais',
    contrastNote: 'Highlight dos segmentos de vida',
  },
  {
    name: 'Âmbar Solar',
    role: 'Energia ancestral & núcleo cinético',
    hex: '#C98A32',
    group: '10% Ouro Real & Acentos Naturais',
    contrastNote: 'Luz eterna contida, nunca neon',
  },
  {
    name: 'Terracota Argila',
    role: 'Estado crítico, dano & confirmação de descarte',
    hex: '#9E4737',
    group: '10% Ouro Real & Acentos Naturais',
    contrastNote: 'Alerta terroso coerente com ruínas',
  },
];

export const INVENTORY_ITEMS: MolimoItem[] = [
  {
    id: 'lamina-aurora',
    name: 'Lâmina da Aurora',
    category: 'Armas',
    rarity: 'Sagrado',
    sprite: 'sword_aurora',
    quantity: 1,
    price: 680,
    equipSlot: 'Arma Principal',
    description:
      'Espada cerimonial forjada em liga de marfim temperado com canais de bronze que amplificam o impacto cinético sem emitir feixes artificiais.',
    stats: [
      { label: 'Corte Físico', value: '48' },
      { label: 'Impulso Cinético', value: '+14' },
      { label: 'Velocidade', value: '1.25x' },
    ],
  },
  {
    id: 'egide-guardia',
    name: 'Égide da Guardiã',
    category: 'Escudos',
    rarity: 'Sagrado',
    sprite: 'shield_aegis',
    quantity: 1,
    price: 620,
    equipSlot: 'Escudo Ancestral',
    description:
      'Escudo hexagonal de placas articuladas em marfim e ouro antigo. Seu núcleo âmbar dissipa choques de combate corpo a corpo.',
    stats: [
      { label: 'Bloqueio', value: '62' },
      { label: 'Estabilidade', value: '+20%' },
      { label: 'Aparar Perfeito', value: '180 ms' },
    ],
  },
  {
    id: 'espada-solsticio',
    name: 'Espada do Solstício',
    category: 'Armas',
    rarity: 'Nobre',
    sprite: 'sword_solstice',
    quantity: 1,
    price: 420,
    equipSlot: 'Arma Principal',
    description:
      'Lâmina larga equilibrada com contrapeso solar em bronze. Ideal para golpes em arco contra sentinelas das ruínas.',
    stats: [
      { label: 'Corte Físico', value: '56' },
      { label: 'Alcance', value: '+12%' },
      { label: 'Velocidade', value: '0.95x' },
    ],
  },
  {
    id: 'adaga-obsidiana',
    name: 'Punhal de Basalto',
    category: 'Armas',
    rarity: 'Comum',
    sprite: 'dagger_obsidian',
    quantity: 1,
    price: 190,
    equipSlot: 'Arma Principal',
    description:
      'Arma secundária leve utilizada por batedores reais do deserto para investidas rápidas entre colunas.',
    stats: [
      { label: 'Corte Físico', value: '29' },
      { label: 'Crítico', value: '+18%' },
      { label: 'Velocidade', value: '1.50x' },
    ],
  },
  {
    id: 'escudo-bronze',
    name: 'Broquel de Bronze',
    category: 'Escudos',
    rarity: 'Comum',
    sprite: 'shield_bronze',
    quantity: 1,
    price: 210,
    equipSlot: 'Escudo Ancestral',
    description:
      'Escudo circular leve com anéis concêntricos gravados segundo a geometria do Primeiro Reino.',
    stats: [
      { label: 'Bloqueio', value: '38' },
      { label: 'Peso', value: 'Leve' },
      { label: 'Aparar Perfeito', value: '150 ms' },
    ],
  },
  {
    id: 'peitoral-marfim',
    name: 'Peitoral de Marfim',
    category: 'Armaduras',
    rarity: 'Sagrado',
    sprite: 'chest_ivory',
    quantity: 1,
    price: 740,
    equipSlot: 'Peitoral',
    description:
      'Armadura segmentada da linhagem das guardiãs. Combina placas cerâmicas brancas e malha interna de bronze flexível.',
    stats: [
      { label: 'Defesa', value: '54' },
      { label: 'Ressonância', value: '+18' },
      { label: 'Mobilidade', value: 'Alta' },
    ],
  },
  {
    id: 'coroa-filigrana',
    name: 'Diadema de Filigrana',
    category: 'Armaduras',
    rarity: 'Nobre',
    sprite: 'crown_filigree',
    quantity: 1,
    price: 490,
    equipSlot: 'Diadema',
    description:
      'Tiara de ouro antigo com micro-resonadores ancestrais que estabilizam a percepção em combate.',
    stats: [
      { label: 'Defesa', value: '16' },
      { label: 'Energia Máx.', value: '+25' },
      { label: 'Foco', value: '+12%' },
    ],
  },
  {
    id: 'manto-deserto',
    name: 'Manto de Areia e Oliva',
    category: 'Armaduras',
    rarity: 'Nobre',
    sprite: 'cloak_desert',
    quantity: 1,
    price: 340,
    equipSlot: 'Manto',
    description:
      'Tecido pesado tingido em folhas de oliveira seca e areia fina, com fecho dourado para travessias em tempestades.',
    stats: [
      { label: 'Defesa', value: '22' },
      { label: 'Esquiva', value: '+10%' },
      { label: 'Resist. Poeira', value: '100%' },
    ],
  },
  {
    id: 'grevas-bronze',
    name: 'Grevas Articuladas',
    category: 'Armaduras',
    rarity: 'Comum',
    sprite: 'greaves_bronze',
    quantity: 1,
    price: 260,
    equipSlot: 'Grevas',
    description:
      'Proteções de bronze batido com juntas mecânicas silenciosas que absorvem quedas e impulsos.',
    stats: [
      { label: 'Defesa', value: '20' },
      { label: 'Velocidade', value: '+8%' },
      { label: 'Postura', value: '+12' },
    ],
  },
  {
    id: 'anel-solar',
    name: 'Anel do Núcleo Solar',
    category: 'Relíquias',
    rarity: 'Sagrado',
    sprite: 'ring_solar',
    quantity: 1,
    price: 540,
    equipSlot: 'Anel',
    description:
      'Relíquia mecânica de bolso que recicla energia cinética durante o bloqueio para acelerar a regeneração ancestral.',
    stats: [
      { label: 'Regen. Energia', value: '+3 /s' },
      { label: 'Ressonância', value: '+10' },
    ],
  },
  {
    id: 'amuleto-deusa',
    name: 'Talismã da Deusa',
    category: 'Relíquias',
    rarity: 'Sagrado',
    sprite: 'amulet_goddess',
    quantity: 1,
    price: 890,
    equipSlot: 'Amuleto',
    description:
      'Emblema hereditário da corte de Molimo. Sua luz calma orienta o portador nas zonas devastadas.',
    stats: [
      { label: 'Vitalidade Máx.', value: '+40' },
      { label: 'Aura Real', value: '+15%' },
    ],
  },
  {
    id: 'fragmento-luz',
    name: 'Fragmento de Luz Eterna',
    category: 'Relíquias',
    rarity: 'Nobre',
    sprite: 'relic_light',
    quantity: 3,
    price: 310,
    description:
      'Cristal fóssil de civilização antiga utilizado para despertar altares adormecidos e forjar ligas reais.',
    stats: [
      { label: 'Pureza', value: '94%' },
      { label: 'Uso', value: 'Forja / Altar' },
    ],
  },
  {
    id: 'seiva-real',
    name: 'Frasco de Seiva Real',
    category: 'Consumíveis',
    rarity: 'Nobre',
    sprite: 'elixir_sap',
    quantity: 4,
    price: 85,
    description:
      'Infusão botânica rara extraída das raízes sobreviventes do bosque sagrado. Restaura vitalidade gradualmente.',
    stats: [
      { label: 'Cura', value: '+90 PV' },
      { label: 'Duração', value: '3 s' },
    ],
  },
  {
    id: 'ambar-restauracao',
    name: 'Âmbar de Restauração',
    category: 'Consumíveis',
    rarity: 'Comum',
    sprite: 'amber_shard',
    quantity: 6,
    price: 55,
    description:
      'Cápsula mineral seca que liberta calor ancestral imediato, recuperando a barra de energia em combate.',
    stats: [
      { label: 'Energia', value: '+45 EN' },
      { label: 'Ativação', value: 'Imediata' },
    ],
  },
  {
    id: 'selo-real',
    name: 'Selo de Passagem Real',
    category: 'Relíquias',
    rarity: 'Nobre',
    sprite: 'seal_royal',
    quantity: 2,
    price: 240,
    description:
      'Chave geométrica gravada em ouro e bronze que destranca câmaras seladas dos antigos templos.',
    stats: [
      { label: 'Acesso', value: 'Cripta Solis' },
      { label: 'Cargas', value: '2' },
    ],
  },
];

export const SHOP_STOCK: MolimoItem[] = [
  { ...INVENTORY_ITEMS[2], stock: 1 },
  { ...INVENTORY_ITEMS[6], stock: 1 },
  { ...INVENTORY_ITEMS[9], stock: 1 },
  { ...INVENTORY_ITEMS[11], stock: 3 },
  { ...INVENTORY_ITEMS[12], stock: 5 },
  { ...INVENTORY_ITEMS[13], stock: 8 },
];

export interface EquipSlotDef {
  id: string;
  label: string;
  item: MolimoItem | null;
  position: 'left' | 'right';
}

export const INITIAL_EQUIPMENT: EquipSlotDef[] = [
  { id: 'Diadema', label: 'Diadema', item: INVENTORY_ITEMS[6], position: 'left' },
  { id: 'Peitoral', label: 'Peitoral', item: INVENTORY_ITEMS[5], position: 'left' },
  { id: 'Manto', label: 'Manto', item: INVENTORY_ITEMS[7], position: 'left' },
  { id: 'Grevas', label: 'Grevas', item: INVENTORY_ITEMS[8], position: 'left' },
  { id: 'Arma Principal', label: 'Arma Principal', item: INVENTORY_ITEMS[0], position: 'right' },
  { id: 'Escudo Ancestral', label: 'Escudo', item: INVENTORY_ITEMS[1], position: 'right' },
  { id: 'Amuleto', label: 'Amuleto', item: INVENTORY_ITEMS[10], position: 'right' },
  { id: 'Anel', label: 'Anel', item: INVENTORY_ITEMS[9], position: 'right' },
];
