# CHANGELOG — UI Input System, Navigation & Functional Refinement

## [Unity 6.5 — 3-Mode Input & UI Refinement]

### Input System & Navegação (`Assets/MOLIMO/UI/Settings/Molimo_InputActions.inputactions` & `Scripts/Input/`)
- Atualizado `MolimoInputManager`, `MolimoInputStateManager` e `MolimoUIInputController` para operação unificada **Gamepad + Teclado + Rato** sem conflitos de seleção.
- Adicionado binding `<Keyboard>/tab` em `UI/NextTab` em `Molimo_InputActions.inputactions`.
- Adicionado `MolimoUIInputController.ConfigureActiveSceneEventSystem()` com `m_DeselectOnBackgroundClick = false` nas 5 Scenes.
- Adicionado `MolimoInputPromptBinder` para troca automática de legendas Xbox / PlayStation / Keyboard / Mouse.
- Adicionado `MolimoInputValidator` (`Molimo > Input > Validar Sistema de Entrada (3 Modos)`).

### Estados Visuais, Raycasts & Save Slots
- Expandido `PixelButtonVisuals` para suportar os 5 estados (`Normal`, `Hover`, `Selected`, `Pressed`, `Disabled`) com tinta opcional de fundo/borda e notificações de ponteiro seguras.
- Atualizado `MolimoConfirmationModal` com referência explícita `cancelButtonLabel` e restauração determinística de foco.
- Refinado `SaveSlotController` e `SaveSlotSelectionController` com destaque exclusivo de cartão (`CardBorderHighlight` + `SelectedHighlightOverlay`) e `OverwriteConfirmModal` integrado em `Molimo_MainMenu.prefab` e `MainMenu.unity`.
- Aplicada higiene global de `m_RaycastTarget` em prefabs e scenes (decorações e textos internos a `0`, apenas elementos interativos e bloqueadores a `1`).

### HUD (5 Blocos) & World Map Minimalista
- Atualizado `MolimoSegmentedBar` (`HealthBar`, `StaminaBar`) e `MolimoSpecialChargeBar` para **5 blocos discretos** por padrão (`segmentCount = 5`, reconfigurável via `SetSegmentCount(int)`).
- Removida a `CompassRose` de `Molimo_WorldMap.prefab` e `GameplayUI.unity`; implementadas setas minimalistas `< > ↑ ↓` nas bordas internas de `MapViewport`, botão `Btn_CenterKim` (`◎`), `ZoomReadout` (`75%`–`225%`), drag direto no `MapViewport` sem conflito com marcadores e marcadores clicáveis (`SelectMarker`).

### Nova Scene de Testes & Documentação
- Criada `Assets/MOLIMO/UI/Scenes/UITest/UITest.unity` com `MolimoUITestHarness`, registada em `ProjectSettings/EditorBuildSettings.asset`.
- Adicionados guias em `Assets/MOLIMO/UI/Documentation/`: `UI_INPUT_SETUP.md`, `GAMEPAD_CONTROLS.md`, `KEYBOARD_MOUSE_CONTROLS.md`, `UI_NAVIGATION_GUIDE.md`, `WORLD_MAP_CONTROLS.md`, `CHANGELOG.md`.
- Nota: Todos os ficheiros estão consolidados sob `Assets/MOLIMO/UI/` (sem criação de diretório duplicado `Assets/Molimo/UI(kit)`).
