# MOLIMO — A LUZ ETERNA: Configuração do Sistema de Entrada da UI (Unity 6.5)

**Namespace:** `MolimoByLulucaGameDev`  
**Asset Oficial de Input:** `Assets/MOLIMO/UI/Settings/Molimo_InputActions.inputactions` (GUID `831330a36561575dc79ff60d93c2d500`)  
**Nota de Diretório:** Os ficheiros do UI Kit estão organizados sob `Assets/MOLIMO/UI/`.

---

## 1. Arquitetura Unificada (Gamepad + Teclado + Rato)

O sistema de entrada utiliza exclusivamente o pacote oficial **Unity Input System (`UnityEngine.InputSystem`)** sem chamadas legadas (`UnityEngine.Input`) nem `StandaloneInputModule`:

1. **`MolimoInputManager`** (`Prefabs/Common/Molimo_InputManager.prefab`)
   - Gere os três modos ativos (`MolimoActiveInputMode.Gamepad`, `Keyboard`, `Mouse`) com deteção automática do último dispositivo usado.
   - Expõe eventos tipados (`OnUIPrimaryConfirmPressed`, `OnUICancelPressed`, `OnUITertiaryActionPressed`, `OnUIPreviousTabPressed`, `OnUINextTabPressed`, `OnPausePressed`, `OnInventoryPressed`, `OnMapPressed`).
   - Reencaminha os movimentos de `UI/Navigate` (`D-Pad`, `Left Stick`, `Setas`, `WASD`) para navegação uGUI e para o World Map.

2. **`MolimoUIInputController`**
   - Configura dinamicamente o `InputSystemUIInputModule` da cena ativa via `ConfigureActiveSceneEventSystem()`:
     - Associa `UI/Point`, `UI/Navigate`, `UI/Submit`, `UI/Cancel`, `UI/Click` e `UI/ScrollWheel` a partir de `Molimo_InputActions.inputactions`.
     - Define `deselectOnBackgroundClick = false` para proteger o foco de teclado/gamepad ao clicar fora de botões.
   - Mantém o `MaintainFocusWatchdog` ativo apenas quando o utilizador está em modo Gamepad ou Keyboard; em modo `Mouse`, limpa a seleção uGUI ao mover o rato livremente para evitar estados presos em botões não focados.

3. **`MolimoInputPromptBinder`**
   - Atualiza automaticamente legendas e prompts visuais quando `OnActiveInputModeChanged` ou a família de comando (`Xbox` / `PlayStation`) muda.

---

## 2. Configuração do EventSystem em Todas as Scenes

Todas as 5 Scenes (`MainMenu`, `PlayerRegistration`, `Cutscene`, `GameplayUI`, `UITest`) incluem:
- `EventSystem` (`UnityEngine.EventSystems.EventSystem`)
- `InputSystemUIInputModule` (`m_ActionsAsset` ligado a `Molimo_InputActions.inputactions`, `m_DeselectOnBackgroundClick: 0`)
- `Molimo_InputManager` persistente (`DontDestroyOnLoad`)

---

## 3. Validação Automática no Editor Unity

No menu superior do Unity 6.5:
- **`Molimo > Input > Validar Sistema de Entrada (3 Modos)`** (`MolimoInputValidator`) verifica:
  - Ausência de `UnityEngine.Input` em todos os scripts `.cs`.
  - Presença de `InputSystemUIInputModule` e `m_DeselectOnBackgroundClick: 0` em todas as Scenes.
  - Ligações de `Molimo_InputActions.inputactions`, `MolimoSegmentedBar` (5 blocos) e `MolimoWorldMapController` (`< > ↑ ↓`).
- **`Molimo > Scenes > Construir UITest.unity`** reconstrói a Scene interativa `Assets/MOLIMO/UI/Scenes/UITest/UITest.unity` com `MolimoUITestHarness`.
