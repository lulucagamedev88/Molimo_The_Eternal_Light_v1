# ASSET_IMPORT — Definições de Pixel Art, Escala e Atlas

Documentação técnica das regras de importação e proporção de pixels para **MOLIMO — A Luz Eterna** na Unity 6.5.

---

## 1. Regra de Escala Consistente (PPU = 16 | Canvas Reference PPU = 64)

Para manter contornos nítidos em resoluções HD, Full HD (1920×1080) e 4K sem duplicar assets em múltiplos tamanhos:

- **Sprite Pixels Per Unit (PPU):** `16` para todos os ícones, molduras 9-slice, botões, barras e ornamentos em Pixel Art.
- **Backdrop (`hud_ruins_backdrop.png`):** `100` PPU (cenário de fundo 16:9).
- **Canvas Reference Pixels Per Unit:** `64`.

### Fórmula de Escala Resultante

$$\text{Escala Pixel UI} = \frac{\text{Canvas Reference PPU}}{\text{Sprite PPU}} = \frac{64}{16} = 4\times$$

Cada pixel desenhado nos PNGs nativos (`16x16`, `20x20`, `32x32`) ocupa exatamente **4×4 unidades de referência** num Canvas `1920×1080`. Exemplo: um ícone `16×16` apresenta-se a `64×64` unidades; uma borda de `8px` em `panel_royal_bg.png` apresenta-se com `32px` nítidos.

**Quando ajustar o PPU:**
- Para interfaces mais compactas em 1080p (escala `3×`), reduza `Canvas Reference PPU` para `48` (ou ajuste `pixelsPerUnitMultiplier` no componente `Image`).
- Nunca altere o `Filter Mode` para Bilinear ou Trilinear.

---

## 2. Parâmetros Obrigatórios no TextureImporter (`.meta`)

Todos os ficheiros `.png.meta` entregues no pacote já incluem estes valores:

| Parâmetro | Valor Obrigatório | Motivo |
| :--- | :--- | :--- |
| `Texture Type` | `Sprite (2D and UI)` | Exceto `veins_kingdom_tile.png`, importado como `Default` com `Wrap Mode: Repeat` para repetição via UV em `RawImage`. |
| `Sprite Mode` | `Single` | Cada recurso é independente para facilitar 9-slicing e substituição modular. |
| `Filter Mode` | `Point (no filter)` | Preserva arestas rígidas de Pixel Art sem borrão. |
| `Compression` | `None` | Evita artefactos de compressão DXT/BC em linhas de 1px e dourados subtis. |
| `Mip Maps` | `Disabled` | Impede suavização em escalas menores. |
| `Alpha Is Transparency` | `Enabled` | Mantém transparência limpa nos cantos e ícones. |
| `Mesh Type` | `Full Rect` | Evita recortes irregulares em sprites 9-slice. |

---

## 3. Configuração de 9-Slicing (`spriteBorder`)

Os seguintes sprites possuem bordas de 9-slicing já configuradas nos ficheiros `.meta` (`L, B, R, T` em pixels nativos):

- `panel_simple_bg.png` (`24×24`): `[6, 6, 6, 6]`
- `panel_royal_bg.png` (`32×32`): `[8, 8, 8, 8]`
- `panel_ancestral_bg.png` (`40×40`): `[10, 10, 10, 10]`
- `window_confirm_bg.png` (`40×40`): `[10, 10, 10, 10]`
- `panel_chamber_dark.png` (`24×24`): `[6, 6, 6, 6]`
- `panel_inspector_inset.png` (`24×24`): `[6, 6, 6, 6]`
- `tooltip_bg.png` (`24×24`): `[6, 6, 6, 6]`
- `btn_*` (`24×16`): `[5, 5, 5, 5]`
- `tab_*` (`20×14`): `[4, 4, 4, 4]`
- `slot_*` (`20×20`): `[4, 4, 4, 4]`
- `bar_frame.png` (`24×10`): `[3, 3, 3, 3]`
- `bar_fill_*` (`8×6`): `[2, 2, 2, 2]`
- `shop_row_*` (`24×16`): `[4, 4, 4, 4]`

---

## 4. Sprite Atlas (Recomendado para Produção)

Para reduzir draw calls em runtime:
1. Crie um `Sprite Atlas` em `Assets/MolimoByLulucaGameDev/Art/Molimo_UI_Atlas.spriteatlasv2`.
2. Defina `Filter Mode: Point`, `Compression: None`, `Include in Build: true`, `Allow Rotation: false`, `Tight Packing: false` (obrigatório para sprites 9-slice!).
3. Adicione as pastas `Art/UI/Components`, `Art/UI/HUD`, `Art/UI/Inventory`, `Art/UI/Equipment`, `Art/UI/Shop` e `Art/Icons`.
4. **Não** inclua `veins_kingdom_tile.png` no Sprite Atlas, pois necessita de `Wrap Mode: Repeat` como `Texture2D` isolada para repetição contínua em `RawImage`.

---

## 5. Catálogo Completo de Assets

Consulte `Assets/MolimoByLulucaGameDev/Documentation/ASSET_CATALOG.md` para a tabela detalhada de cada PNG (nome, dimensões, categoria, finalidade, margens e utilização na Unity).
