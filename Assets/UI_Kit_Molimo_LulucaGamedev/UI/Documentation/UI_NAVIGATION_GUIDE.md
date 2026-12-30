# MOLIMO — A LUZ ETERNA: Guia de Navegação da UI

Este documento descreve as regras de foco, transição de estados e higiene de interação aplicadas a todo o UI Kit.

---

## 1. Os 5 Estados Visuais dos Botões (`PixelButtonVisuals`)

Todos os botões padrão implementam os cinco estados na paleta oficial (*Obsidian Iron*, *Champagne Gold*, *Royal Ivory*, *Muted Bronze*):

1. **Normal:** Texto em *Royal Ivory* (`#F4EFE4`) sobre fundo escuro chanfrado.
2. **Hover:** Texto em *Champagne Gold* (`#E8CD8A`) e realce subtil de fundo quando apontado pelo rato.
3. **Selected (Foco Teclado/Gamepad):** Texto e borda em *Champagne Gold* (`#E8CD8A`), indicando o alvo ativo de `Enter` / `A`.
4. **Pressed:** Pulso vertical (`pressedOffsetY`) e texto em marfim luminoso (`#FFF6DD`).
5. **Disabled:** `interactable = false`, texto e silhueta em *Muted Bronze* (`#6E6354`) sem resposta a clique ou navegação.

---

## 2. Fluxo de Save Slots (`MainMenu` -> `SaveSlotsPanel`)

1. `MolimoMainMenuController` abre `SaveSlotsPanel` via **NEW GAME** (`Open()`).
2. `SaveSlotSelectionController` atualiza os 4 cartões fixos (`SaveSlot_01..04`), aplica destaque exclusivo ao primeiro slot e foca o respetivo `Btn_Primary` (`NEW SAVE` ou `CONTINUE`).
3. Em slots ocupados, `Btn_Overwrite` torna-se ativo e abre `OverwriteConfirmModal` (`MolimoConfirmationModal`) sem perder o foco do slot caso o jogador escolha **CANCELAR**.
4. Ao fechar com **BACK** ou `Esc` / `B`, os destaques visuais dos cartões são limpos e o foco retorna ao botão principal do menu.

---

## 3. Barra de Vida, Stamina e Carga Especial em 5 Blocos

- **`MolimoSegmentedBar` (`HealthBar`, `StaminaBar`):** Configurada com `segmentCount = 5` e `segmentSpacing = 4` (expansível em runtime via `SetSegmentCount(int)` para upgrades de progressão).
- **`MolimoSpecialChargeBar` (`SpecialChargeBar`):** Configurada com **5 blocos discretos** (`requiredDefeats = 5`, `currentDefeats = 3` na demonstração) usando sprites `hud_special_fill_champagne.png` e `bar_segment_bg.png`. Só incrementa mediante `RegisterConfirmedEnemyDefeat()`.

---

## 4. Verificação na Scene `UITest.unity`

Abra `Assets/MOLIMO/UI/Scenes/UITest/UITest.unity` e entre em Play Mode para testar numa única cena:
- Mudança dinâmica de `MODO ATIVO` (Gamepad / Keyboard / Mouse) e prompts.
- Alternância dos 5 estados de botão (incluindo `DISABLED STATE` via `TOGGLE DISABLED`).
- Simulação das barras HUD (`DANO -20`, `CURA +20`, `DERROTA (+1 CARGA)`, `USAR ESPECIAL`, `5 / 8 BLOCOS`).
- Controlo completo do `Molimo_WorldMap` e isolamento de foco no `MolimoConfirmationModal`.
