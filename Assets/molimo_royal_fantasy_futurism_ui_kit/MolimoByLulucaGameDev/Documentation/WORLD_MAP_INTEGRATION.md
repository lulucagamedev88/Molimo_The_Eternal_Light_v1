# WORLD_MAP_INTEGRATION — Guia de Integração em Unity 6.5 (`MolimoByLulucaGameDev`)

Este documento orienta a montagem do módulo **World Map — Mapa do Mundo** em **Unity 6.5 (uGUI + TextMeshPro)** preservando a identidade **Royal Fantasy Futurism · Pixel Art** e separando a camada de interface da futura ilustração cartográfica definitiva.

> **Nota de transparência:** Os sprites PNG individuais, os metadados de 9-slice, os 4 scripts C# em `Scripts/WorldMap/` e o protótipo Web interativo foram preparados fora do Unity Editor. Não foram gerados prefabs `.prefab` nem cenas `.unity` do World Map no Unity Editor; a ligação aos dados reais do reino será feita na Unity.

---

## 1. Organização dos Ficheiros Exportados

```text
Assets/MolimoByLulucaGameDev/
├── Art/UI/
│   ├── Veins/veins_kingdom_tile.png              (Padrão As Veias do Reino nas molduras e painéis)
│   └── WorldMap/
│       ├── map_main_frame.png                    (40×40 · Sliced 10,10,10,10)
│       ├── map_canvas_placeholder_bg.png         (64×64 · Repeat · Base cartográfica neutra)
│       ├── map_compass_rose_base.png             (40×40 · Simple · Rosa dos ventos ancestral)
│       ├── map_dir_btn_normal.png                (20×20 · Sliced 4,4,4,4)
│       ├── map_dir_btn_active.png                (20×20 · Sliced 4,4,4,4)
│       ├── map_dir_btn_disabled.png              (20×20 · Sliced 4,4,4,4)
│       ├── map_marker_kim.png                    (16×16 · Simple · Posição atual de Kim)
│       ├── map_marker_objective.png              (16×16 · Simple · Objetivo principal)
│       ├── map_marker_poi.png                    (16×16 · Simple · Ponto de interesse)
│       ├── map_marker_important.png              (16×16 · Simple · Área importante)
│       ├── map_marker_locked.png                 (16×16 · Simple · Região bloqueada)
│       ├── map_region_explored_frame.png         (24×24 · Sliced 5,5,5,5)
│       ├── map_region_discovered_frame.png       (24×24 · Sliced 5,5,5,5)
│       ├── map_region_unknown_veil.png           (24×24 · Sliced 4,4,4,4)
│       ├── map_info_panel_bg.png                 (32×32 · Sliced 8,8,8,8)
│       └── map_legend_bg.png                     (24×24 · Sliced 6,6,6,6)
└── Scripts/WorldMap/
    ├── MolimoWorldMapModels.cs
    ├── MolimoWorldMapController.cs
    ├── MolimoWorldMapInfoPanel.cs
    └── MolimoWorldMapLegendView.cs
```

---

## 2. Arquitetura Desacoplada (Substituição Futura da Arte Cartográfica)

1. **Hierarquia uGUI sugerida:**
   - `WorldMap_Canvas` (`Scale With Screen Size`, `1920 × 1080`, Match `0.5`, `Reference PPU = 64`).
   - `Background_Veins` (`#110F0D` + `RawImage` com `veins_kingdom_tile.png` via `VeinsPatternController`).
   - `Map_Viewport` (`RectMask2D` + `Image (Sliced)` com `map_main_frame.png` por cima).
   - `Map_Content` (filho de `Map_Viewport`, dimensão maior que a janela para permitir pan Norte/Sul/Este/Oeste):
     - `Cartography_Base` (`RawImage` com `map_canvas_placeholder_bg.png` ou `Image` com a futura arte final via `SetCartographyArtwork(Sprite)`).
     - `Regions_Layer` (instâncias com `map_region_explored_frame.png`, `map_region_discovered_frame.png` ou `map_region_unknown_veil.png`).
     - `Markers_Layer` (marcadores configuráveis com coordenadas normalizadas `0..1`).
     - `Kim_Marker` (`map_marker_kim.png` no topo da hierarquia, reposicionável por `SetKimNormalizedPosition(Vector2)`).
   - `Compass_Rose_Controls` (âncora inferior esquerda, com `map_compass_rose_base.png` e 4 botões `NORTE`, `SUL`, `ESTE`, `OESTE`).
   - `Region_Info_Panel` (âncora superior/inferior direita com `map_info_panel_bg.png` e `MolimoWorldMapInfoPanel`).
   - `Map_Legend` (âncora superior esquerda com `map_legend_bg.png` e `MolimoWorldMapLegendView`).
2. **Responsividade (`16:9` e `21:9`):** Como `Map_Viewport` usa âncoras extensíveis com `RectMask2D` e `Map_Content` mantém proporção 1:1 via `ClampOffset`, resoluções `1920×1080`, `2560×1080` e `3440×1440` revelam mais área cartográfica sem deformar a arte nem esconder os controlos direcionais.
3. **Navegação por Teclado:** `MolimoWorldMapController` suporta `Setas` e `WASD` apenas para deslocar o mapa (`PanNorth/South/East/West`), nunca para mover a personagem Kim.
