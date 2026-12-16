# MAIN_MENU_INTEGRATION — Unity 6.5 (`MolimoByLulucaGameDev`)

- Botões minimalistas (`btn_minimal_*.png`) com **silhueta acima do texto** (`Art/Buttons/Silhouettes/btn_sil_*.png`).
- **NEW GAME** → Fade UI (`UITransitionController`) → **4 Save Slots** (`SaveSlotSelectionController`):
  - Slot vazio abre `PlayerRegistration` (`ENTER NAME`).
  - Slot ocupado abre diálogo `Continue` ou `Overwrite` (com confirmação).
- **CONTINUE** ativo automaticamente quando existe qualquer Save Slot ocupado.
- **SETTINGS** (`SettingsManager` + `MolimoSettingsPanel`) com 4 abas:
  - `Control` (Gamepad + Teclado, Deadzone, Sensibilidade, Vibração, Restore Defaults)
  - `Audio` (Master, Music, SFX, UI)
  - `Language` (`Português` / `English` visíveis, desativados e marcados **TEMPORARILY UNAVAILABLE**)
  - `Display` (Resolução, Modo Fullscreen/Windowed/Borderless, VSync, Apply, Cancel)
- **CREDITS** & **QUIT GAME** (com modal de confirmação).
