# PLAYER_REGISTRATION_AND_SCENES — Guia Técnico de Fluxo (`MolimoByLulucaGameDev`)

Documentação técnica da extensão do UI Kit de **MOLIMO — A Luz Eterna** para **Unity 6.5**.

---

## 1. Mapa das Scenes & Build Profiles

| Índice Build | Scene | Controladores Principais | Função |
| :--- | :--- | :--- | :--- |
| `0` | `MainMenu.unity` | `MolimoMainMenuController`, `MolimoSettingsPanel`, `MolimoQuitConfirmModal` | Ecrã inicial (`NEW GAME`, `CONTINUE`, `SETTINGS`, `QUIT GAME`) |
| `1` | `PlayerRegistration.unity` | `PlayerRegistrationController`, `VirtualKeyboardController` | Registo do nome da partida no primeiro `NEW GAME` |
| `2` | `Loading.unity` | `MolimoLoadingScreenController` | Carregamento assíncrono (`SceneManager.LoadSceneAsync`) com padrão *The Veins* |
| `3` | `GameplayUI.unity` | `MolimoUIManager`, `MolimoHudController`, `MolimoWorldMapController`, `MolimoInventoryController`, `MolimoEquipmentController`, `MolimoShopController`, `MolimoPauseMenuController` | Interface unificada de gameplay com painéis alternáveis sem troca de Scene |

> **Primeiro Nível Futuro:** Em `GameSessionManager`, configure o campo `firstLevelSceneName` no Inspector (por omissão aponta para `"GameplayUI"`). Antes de carregar, `ResolvePlayableTargetScene()` verifica `Application.CanStreamedLevelBeLoaded(preferredScene)` para evitar erros caso o nível ainda não esteja nos Build Profiles.

---

## 2. Player Registration & Teclado Temático MOLIMO

- **Visual:** Reutiliza `panel_ancestral_bg.png`, `panel_inspector_inset.png`, `panel_chamber_dark.png`, `btn_primary_normal/pressed.png`, `btn_secondary_normal/pressed.png`, `menu_title_divider.png` e `veins_kingdom_tile.png` (*The Veins*).
- **Elementos obrigatórios:**
  - Título `PLAYER REGISTRATION` e orientação `ENTER YOUR NAME`
  - Campo de exibição do nome com resposta imediata
  - Contador de caracteres (`0 / 16`, configurável via `maxCharacters`)
  - Botão `CLEAR` e botão `BACK`
  - Botão `NEW GAME` (bloqueado enquanto o nome não cumprir `minCharacters` e caracteres válidos)
- **Teclado Virtual (`VirtualKeyboardController` + `MolimoVirtualKeyboardInput`):**
  - Letras `A–Z`, linha numérica `0–9` opcional (`includeNumbers`), `SPACE`, `BACKSPACE`, `CLEAR` e `CONFIRM` (`RB` / `Start`).
  - Navegação e entrada 100% por **Gamepad** (`UnityEngine.InputSystem`, esquema `Gamepad`): D-Pad / Left Stick navegam a grelha 2D explícita, `A` seleciona tecla, `B` apaga/volta, `X` limpa, `Y` insere espaço e `RB`/`Start` confirma.
  - Bloqueia nomes vazios, espaços iniciais, espaços duplos e símbolos inválidos.

---

## 3. Reutilização de Áudio (Sem Duplicação de Ficheiros)

| Evento | `UISoundId` Utilizado | Ficheiro WAV Existente (`Audio/`) |
| :--- | :--- | :--- |
| Hover em botões/teclas | `UI_Button_Hover` | `Buttons/UI_Button_Hover.wav` |
| Clique de botão / Espaço | `UI_Button_Click` | `Buttons/UI_Button_Click.wav` |
| Pressão de tecla do teclado | `UI_Item_Select` | `Inventory/UI_Item_Select.wav` |
| Backspace / Clear / Voltar | `UI_Back` | `Navigation/UI_Back.wav` |
| Confirmar / Enter / New Game | `UI_Confirm` | `Navigation/UI_Confirm.wav` |
| Nome vazio / Tecla inválida | `UI_Item_Reject` | `Inventory/UI_Item_Reject.wav` |
| Transição entre Scenes | `UI_Transition_Close_Start`, `UI_Transition_Close_Complete`, `UI_Transition_Open_Start`, `UI_Transition_Open_Complete` | `TransitionCanvas/UI_Transition_*.wav` |
