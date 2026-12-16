# SETUP_GUIDE — MOLIMO — A Luz Eterna UI Kit & Scenes (Unity 6.5)

Guia oficial de instalação, configuração e validação do pacote **MolimoByLulucaGameDev** no **Unity 6.5** (`uGUI + TextMeshPro + New Input System`).

---

## 1. Resumo do Pacote & Estado dos Sistemas

- **Sprites PNG:** 117 ficheiros (incluindo botões minimalistas `btn_minimal_*`, 16 silhuetas em `Art/Buttons/Silhouettes/`, e teclas `vkb_*`).
- **Áudio UI:** 3 ficheiros WAV em pasta única `Assets/MOLIMO/UI/Audio/` (`UI_Select.wav`, `UI_Enter.wav`, `UI_Exit.wav`). **Zero áudio em transições de UI ou de Níveis (*The Veins*).**
- **Scripts C#:** 71 scripts modulares sob `MolimoByLulucaGameDev`.
- **Prefabs & Scenes:** 16 Prefabs e 4 Scenes (`MainMenu`, `PlayerRegistration`, `Cutscene`, `GameplayUI`).
- **Integridade `.meta`:** 308 ficheiros `.meta` (306 em `Assets/MOLIMO/UI/` + 2 de raiz) com GUIDs únicos preservados.

### Estado de Implementação
- **Implementados e Prontos:** Entrada Híbrida (`Gamepad + Teclado + Rato`), Sistema de Save em 4 Slots (`SaveSystemManager` + `SaveSlotSelectionController`), Ecrã `ENTER NAME` (teclado virtual de 3 linhas `Q–P / A–L / Z–M,-,ENT`), Botões Minimalistas (`1px` hairline + silhuetas de estado/mapa), Settings v2 (`Control`, `Audio` com 4 sliders, `Display` com `APPLY`/`CANCEL`), Cutscene System substituível (`VideoClip` / `ImageSequence`, áudio próprio, legendas On/Off, `Skip` e `LoadSceneAsync` silencioso em background) e separação estrita `UITransitionController` (Fade) vs `LevelTransitionController` (*The Veins*).
- **Temporariamente Indisponível:** Seleção de **Language** (`Português` / `English`) em `Settings` — apresentada de forma visível, desativada e claramente marcada como **TEMPORARILY UNAVAILABLE**.

---

## 2. Instalação no Projeto Unity 6.5

1. Extraia `MolimoByLulucaGameDev_Unity6_UIKit.zip`.
2. Copie `Assets/MOLIMO/UI`, `Assets/MOLIMO.meta`, `Assets/MOLIMO/UI.meta` e `ProjectSettings/EditorBuildSettings.asset` para a raiz do seu projeto Unity 6.5. **Nunca apague os `.meta`.**
3. Instale no Package Manager: `com.unity.ugui` (TextMeshPro) e `com.unity.inputsystem` (`UnityEngine.InputSystem`).
4. Em **Project Settings > Player > Other Settings**, defina **Active Input Handling = Input System Package (New)**.
5. Siga `Assets/MOLIMO/UI/Fonts/FONTS_SETUP.md` para gerar os `TMP_FontAsset` de **Cinzel**, **Plus Jakarta Sans** e **JetBrains Mono**.
6. Execute no Editor:
   - `Molimo > Input > Abrir Gamepad Input Validator` (valida esquema híbrido sem Input legado nem `StandaloneInputModule`)
   - `Molimo > Validation > Abrir Setup & Validation Wizard` (confirma 0 Erros)
7. Abra `Assets/MOLIMO/UI/Scenes/MainMenu/MainMenu.unity` e prima **Play**.

---

## 3. Fluxo Completo & Controlos Híbridos

1. **Main Menu → NEW GAME:** Executa Fade UI silencioso (`UITransitionController`) e abre a seleção de **4 Save Slots** (`SaveSlotSelectionController`).
   - Slot **Vazio (`EMPTY`)** → abre `PlayerRegistration` (`ENTER NAME`).
   - Slot **Ocupado (`OCCUPIED`)** → abre modal com **Continue** ou **Overwrite** (confirmação obrigatória antes de substituir).
2. **Player Registration (`ENTER NAME`):**
   - Campo central (`K I M |`), teclado de 3 linhas (`Q–P`, `A–L`, `Z–M,-,ENT`) com foco em `#F4E4BC` e barras de ação `[A] CONFIRM`, `[X] DELETE`, `[B] CANCEL`.
   - Aceita simultaneamente **Gamepad**, **Teclado físico** e **Rato** sem conflitos.
3. **Cutscene System (`Cutscene.unity`):**
   - `MolimoCutsceneController` reproduz Vídeo (`VideoClip`) ou Sequência de Imagens configuráveis em `MolimoCutsceneData.asset`, com áudio próprio, legendas toggle (`On/Off`), `Skip` e `SceneManager.LoadSceneAsync` silencioso nos bastidores (sem barra de loading).
4. **Gameplay UI (`GameplayUI.unity`):**
   - `MolimoHudController` exibe automaticamente o nome do jogador guardado no Save Slot ativo.
   - `LevelTransitionController` (*The Veins*) só é usado em trocas de nível de gameplay, também sem áudio.

---

## 4. Nota Técnica de Transparência

Todos os assets PNG, WAV, C#, Prefabs, Scenes e `.meta` foram verificados por auditoria automatizada neste workspace. A compilação final no Unity 6.5 Editor, atribuição de `TMP_FontAsset`, AudioMixer opcional e testes em Play Mode devem ser executados no seu Unity 6.5 local.
