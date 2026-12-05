# SCRIPT_REFERENCE — Namespace `MolimoByLulucaGameDev` (71 Scripts C#)

## Scripts/Navigation (Save System 4 Slots, Settings v2 & Fluxo)
- `SaveSlotData.cs` · `SaveSystemManager.cs`: Persistência JSON para 4 slots (nome do jogador, nível, tempo de jogo, progresso, data e `ActiveSlotId`) + `HasAnySave()` / `GetMostRecentSlot()`.
- `SaveSlotSelectionController.cs` · `SaveSlotController.cs`: Seleção visual dos 4 slots no `NEW GAME`, abrindo `PlayerRegistration` em slots vazios ou modal `Continue / Overwrite` em slots ocupados.
- `SettingsManager.cs` · `SettingsNavigationController.cs` · `MolimoSettingsPanel.cs`: Painel de Settings com 4 categorias (`Control`, `Audio`, `Language` [desativado — `TEMPORARILY UNAVAILABLE`], `Display`), `Apply`, `Cancel/Revert` e `Restore Defaults`.
- `AudioSettingsController.cs` · `DisplaySettingsController.cs`: 4 sliders (`Master`, `Music`, `SFX`, `UI`) ligados ao `UIAudioManager` e controlo de Resolução, Fullscreen/Windowed/Borderless e VSync.
- `MolimoMainMenuController.cs` · `MolimoCreditsPanel.cs` · `MolimoQuitConfirmModal.cs` · `MolimoPauseMenuController.cs` · `GameSessionManager.cs` · `UINavigator.cs`.

## Scripts/Registration (`ENTER NAME`)
- `PlayerNameEntryController.cs` · `PlayerRegistrationController.cs` · `VirtualKeyboardController.cs`: Ecrã `ENTER NAME` fiel à referência com 3 linhas (`Q–P` / `A–L` / `Z–M,-,ENT`), cursor intermitente (`K I M |`), destaque `#F4E4BC` e ações `[A] CONFIRM`, `[X] DELETE`, `[B] CANCEL`.

## Scripts/Input (Entrada Híbrida sem Conflito)
- `MolimoInputManager.cs` · `MolimoInputStateManager.cs` · `MolimoGamepadHandler.cs` · `MolimoInputSettings.cs` · `MolimoUIInputController.cs` · `MolimoPlayerInputController.cs` · `MolimoVirtualKeyboardInput.cs`: `UnityEngine.InputSystem` + `InputSystemUIInputModule` com bindings unificados de Gamepad + Teclado + Rato (zero `UnityEngine.Input.` legado, zero `StandaloneInputModule`).

## Scripts/Audio (3 Sons Consolidados)
- `UIAudioEnums.cs` (`UISoundId.UI_Select`, `UI_Enter`, `UI_Exit`) · `UIAudioLibrary.cs` · `UIAudioSettings.cs` · `UIAudioManager.cs` · `UIAudioButtonBinder.cs`.
- **Política Silenciosa:** Transições de UI, Transições de Nível (*The Veins*) e Loading Screen não emitem qualquer som UI.

## Scripts/Transitions & Scripts/Loading
- `UITransitionController.cs`: Fade Out/In rápido e silencioso exclusivamente para UI/painéis/submenus.
- `LevelTransitionController.cs` · `MolimoTransitionCanvasController.cs`: Padrão *The Veins* silencioso exclusivamente para carregamento/troca de níveis de gameplay.
- `LoadingScreenController.cs` · `MolimoLoadingScreenController.cs`: Carregamento assíncrono `AsyncOperation.progress` com interpolação suave (`0 -> 0.9 -> 1.0`), silencioso.

## Scripts/HUD, Map, Inventory, Equipment, Shop & Editor
- `MolimoHudController.cs`, `MolimoSegmentedBar.cs`, `MolimoSpecialChargeBar.cs`, `MolimoQuickSlotView.cs` (lê nome do jogador do slot ativo).
- `MolimoWorldMapController.cs`, `MolimoWorldMapInfoPanel.cs`, `MolimoWorldMapLegendView.cs`, `MolimoWorldMapModels.cs`.
- `MolimoInventoryController.cs`, `MolimoEquipmentController.cs`, `MolimoShopController.cs`, `MolimoUIManager.cs`.
- Editor: `MolimoPackageBuilder.cs`, `MolimoGameFlowBuilder.cs`, `MolimoAudioSetupWindow.cs`, `MolimoInputValidator.cs`, `UISetupValidator.cs`.
