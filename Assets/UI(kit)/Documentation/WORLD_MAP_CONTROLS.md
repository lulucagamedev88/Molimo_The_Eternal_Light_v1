# MOLIMO — A LUZ ETERNA: Controlos do Mapa do Mundo

**Prefab:** `Assets/MOLIMO/UI/Prefabs/Map/Molimo_WorldMap.prefab`  
**Controlador:** `MolimoByLulucaGameDev.MolimoWorldMapController`

---

## 1. Design Minimalista das Setas de Navegação (`< > ↑ ↓`)

A antiga `CompassRose` decorativa foi removida da viewport para preservar a clareza cartográfica (*Minimalist Royal UI*). Em seu lugar, quatro botões compactos (`34x34 px`) ancorados nas extremidades internas de `MapViewport` controlam o deslocamento:

| Botão | Âncora na Viewport | Rótulo | Ação |
| :--- | :--- | :---: | :--- |
| `Btn_North` | Topo-Centro `(0.5, 1)` | `↑` | `PanNorth()` |
| `Btn_South` | Base-Centro `(0.5, 0)` | `↓` | `PanSouth()` |
| `Btn_West` | Esquerda-Centro `(0, 0.5)` | `<` | `PanWest()` |
| `Btn_East` | Direita-Centro `(1, 0.5)` | `>` | `PanEast()` |
| `Btn_CenterKim` | Inferior-Direito `(1, 0)` | `◎` | `CenterOnKim()` |

Os botões direcionais mudam automaticamente para `dirDisabledSprite` quando a cartografia atinge o limite do viewport nessa direção.

---

## 2. Interação por Rato, Teclado e Gamepad

- **Mouse Drag:** `ViewportPointerRelay` anexo a `MapViewport` deteta `IBeginDragHandler` / `IDragHandler` / `IEndDragHandler` e verifica `CanBeginViewportDrag()` — ignorando toques iniciados sobre `Selectable`s (botões `< > ↑ ↓`, `Btn_CenterKim` e marcadores).
- **Zoom (`0.75x` a `2.25x`):**
  - Rato: `ScrollWheel` sobre `MapViewport`.
  - Teclado: `+` / `-` (e Numpad `+/-`).
  - Gamepad: `RT` (`ZoomIn`) e `LT` (`ZoomOut`).
  - O indicador `ZoomReadout` no canto superior direito exibe a percentagem atual (`75%`–`225%`).
- **Ciclo de Marcadores:**
  - Mouse: Clique direto em `Marker_Objective`, `Marker_Important`, `Marker_POI_East` ou `Marker_Locked`.
  - Teclado / Gamepad: `Q` / `E` ou `LB` / `RB` (`SelectPreviousMarker()` / `SelectNextMarker()`).
  - Centrar em Kim: `F` / `C` / `Y` / `△` ou botão `◎`.
