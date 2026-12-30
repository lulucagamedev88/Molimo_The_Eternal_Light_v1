# MOLIMO — A LUZ ETERNA: Controlos de Teclado & Rato

Os modos **Keyboard** e **Mouse** funcionam em paralelo e sem conflitos com o modo **Gamepad**, alternando automaticamente conforme o último dispositivo utilizado.

---

## 1. Teclado (Keyboard)

| Tecla(s) | Ação | Contexto |
| :--- | :--- | :--- |
| `Setas` / `W A S D` | Navegação direcional (`UI/Navigate`) | Menus, Save Slots, Inventário, Equipamento, Loja e World Map |
| `Enter` / `Espaço` | Confirmar (`UI/Submit`) | Executa botão ou item atualmente selecionado |
| `Esc` / `Backspace` | Cancelar / Voltar (`UI/Cancel`) | Fecha modal, regressa do painel ou abre/fecha Pausa |
| `Tab` / `Q` / `E` | Separador / Marcador Anterior & Seguinte | Alterna abas em Settings (`Q/E/Tab`) ou marcadores no World Map (`Q/E`) |
| `+` / `-` (e Numpad) | Zoom In / Zoom Out | Aproxima ou afasta suavemente o mapa (`0.75x` – `2.25x`) |
| `F` / `C` | Centrar em Kim (`UI/TertiaryAction`) | No World Map, recentra a câmara cartográfica em Kim |
| `I` / `M` / `P` | Atalhos de Gameplay | Alterna Inventário, Mapa do Mundo ou Menu de Pausa em `GameplayUI` |

> **Nota para Teclado Virtual (`PlayerRegistration`):** Ao clicar ou focar teclas do teclado no ecrã, o cursor pode navegar livremente com `Setas` ou `WASD` e também aceita entrada direta de letras no modo Keyboard.

---

## 2. Rato (Mouse)

- **Hover Exclusivo (`IPointerEnterHandler` / `IPointerExitHandler`):**
  - `PixelButtonVisuals` aplica imediatamente o estado **Hover** sem deixar botões anteriores presos em estado **Selected** quando o utilizador está em modo Mouse.
  - Em `SaveSlotController`, passar o rato sobre `SaveSlot_01..04` destaca exclusivamente o slot ativo (com `CardBorderHighlight` e `SelectedHighlightOverlay`).
- **Higiene de Raycast (`m_RaycastTarget`):**
  - Todas as decorações, divisórias, ícones internos, molduras de barras e rótulos `TMP_Text` dentro de botões usam `raycastTarget = false`.
  - Apenas os `Button`, `Toggle`, `Slider`, cartões de Save Slot, marcadores do mapa e `MapViewport` intercetam eventos do ponteiro.
- **World Map (Mouse):**
  - **Arrastar (`Left Drag` sobre `MapViewport`):** Move a cartografia livremente sem disparar quando o clique começa sobre botões (`< > ↑ ↓`, `Btn_CenterKim`) ou marcadores clicáveis.
  - **ScrollWheel:** Zoom suave entre `75%` e `225%` com leitura atualizada em `ZoomReadout`.
  - **Clique nos Marcadores:** Abre diretamente os detalhes no `MapInfoPanel`.
