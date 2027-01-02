# MolimoUIInputActions — Gamepad UI (MOLIMO UI Kit)

Input Action Asset e router de Gamepad para o UI Kit integrado no projeto do jogo.
Namespace: `MolimoByLulucaGameDev`. Unity 6.5 + New Input System.

## Ficheiros

- `Assets/UI_Kit_Molimo_LulucaGamedev/UI_Kit/Data/MolimoUIInputActions.inputactions`
- `Assets/UI_Kit_Molimo_LulucaGamedev/UI_Kit/Scripts/Runtime/UIKitGamepadRouter.cs`
- `Documentation/UI-Kit-Gamepad-Router.md`

## Action map `UI`

| Ação | Tipo | Gamepad |
|------|------|---------|
| `Navigate` | Value (Vector2) | `<Gamepad>/dpad`, `<Gamepad>/leftStick` |
| `Submit` | Button | `<Gamepad>/buttonSouth` |
| `Cancel` | Button | `<Gamepad>/buttonEast` |
| `TabPrev` | Button | `<Gamepad>/leftShoulder` |
| `TabNext` | Button | `<Gamepad>/rightShoulder` |
| `ActionWest` | Button | `<Gamepad>/buttonWest` |
| `ActionNorth` | Button | `<Gamepad>/buttonNorth` |
| `MapCenter` | Button | `<Gamepad>/leftStickPress` |
| `Zoom` | Value (Vector2) | `<Gamepad>/rightStick` |
| `Pause` | Button | `<Gamepad>/start`, `<Gamepad>/select` |

Control scheme: `Gamepad`. `Pause` agrega Start + Select para o requisito "Start/Select = Pausa" do HUD.

## Mapeamento contextual por ecrã

Os flags já vêm pré-definidos no array `screens` do `UIKitGamepadRouter`.
Basta ligar cada `windowRoot` no Inspector.

| Ecrã | Navigate | Submit | Cancel | L1/R1 | West [X] | North [Y] | MapCenter (L3) | Zoom (Right Stick) | Pause |
|------|----------|--------|--------|-------|----------|-----------|----------------|--------------------|-------|
| MainMenu | D-Pad / Left Stick | Confirmar | — | — | — | — | — | — | — |
| Registration | D-Pad / Left Stick | Tecla / Confirmar | Voltar | — | Apagar | — | — | — | — |
| Cutscene | — | Saltar | — | — | — | — | — | — | — |
| HUD | Left Stick (8 direções) | — | — | — | Ataque / Interação | — | — | Câmara / alvo | Pausa (Start/Select) |
| WorldMap | Pan (Left Stick) | Focar Região [A] | Voltar | Zoom | Alternar Estado [X] | Rotas [Y] | Centrar em Kim | Pan (Right Stick) | — |
| Inventory | D-Pad / Left Stick | Equipar | Voltar | Abas | Descartar [X] | Detalhes [Y] | — | — | — |
| Equipment | D-Pad / Left Stick | Trocar | Voltar | — | Quick-Swap [X] | — | — | — | — |
| Shop | D-Pad / Left Stick | Comprar / Vender | Voltar | Comprar / Vender | — | — | — | — | — |

## Configuração no Unity

1. Importar `MolimoUIInputActions.inputactions`.
2. Criar um GameObject com `UIKitGamepadRouter`.
3. Ligar `actionAsset` ao asset `MolimoUIInputActions`. As referências de ações são resolvidas automaticamente por `FindAction("UI/<nome>")` se ficarem vazias.
4. Ligar `eventSystem` ou deixar vazio para usar `EventSystem.current`; ligar `defaultSelected` com o botão inicial.
5. Em `screens`, ligar o `windowRoot` de cada janela. `autoDetectScreens` ativa/desativa as ações conforme a janela ativa.
6. Em `modals`, ligar `root` + `initialFocus`. Ao abrir, o router faz push do foco atual; ao fechar, restaura o último botão selecionado. Também está exposta via `OpenModal()`/`CloseModal()`.
7. Subscrever os eventos (`Submitted`, `Cancelled`, `WestAction`, `NorthAction`, `MapCentered`, `PauseRequested`, `Navigated`, `Zoomed`, `TabPrevious`, `TabNext`) nos controllers de cada janela.
8. No EventSystem, usar `InputSystemUIInputModule` com um Player Input apontando para `MolimoUIInputActions` (mapa `UI`) para que D-Pad/Left Stick movam o foco pelos Selectables. O router mantém o foco estável; não o move por si.

## Sons (anti-duplicação)

- Navigate/hover: `UIKitSoundId.Hover` apenas quando o objeto selecionado não tem `UIKitButtonFX` (que já toca `Select` em `OnSelect`).
- Confirm: `UIKitSoundId.Enter` apenas quando o botão atual não tem `UIKitButtonFX` (que já toca o click em `OnSubmit`/`onClick`).
- Cancel: `UIKitSoundId.Exit`; L1/R1: `UIKitSoundId.TabSwitch`.
- Guarda por frame (`PlayExclusive`) evita sons duplicados no mesmo frame.
