# SETUP_GUIDE — MOLIMO — A Luz Eterna UI Kit & Scenes (Unity 6.5)

Guia completo de instalação, configuração e validação do pacote **MolimoByLulucaGameDev** no **Unity 6.5** (`uGUI + TextMeshPro + UI Sound Kit`).

---

## 1. Requisitos do Projeto Unity 6.5

- **Versão recomendada:** Unity 6.5 (ou Unity 6000.x com `com.unity.ugui` e `TextMeshPro` integrados).
- **Pacotes necessários:**
  - `com.unity.ugui` (inclui `TextMeshPro`).
  - `com.unity.inputsystem` (opcional; os scripts suportam automaticamente `InputSystem` e `Input` legado via diretivas `ENABLE_INPUT_SYSTEM` / `ENABLE_LEGACY_INPUT_MANAGER`).

---

## 2. Estrutura Incluída no Pacote

```text
Assets/MolimoByLulucaGameDev/
├── Art/                         # 94 PNGs Pixel Art + .meta (Point, Uncompressed, 9-slice)
├── Audio/                       # 46 WAVs oficiais (48 kHz, 24-bit PCM) + .meta
├── Documentation/               # Documentação técnica completa + .meta
├── Prefabs/                     # 15 Prefabs modulares (.prefab + .meta)
│   ├── Audio/                   # Molimo_UIAudioManager.prefab
│   ├── Common/                  # Molimo_ConfirmationModal.prefab, Molimo_Tooltip.prefab
│   ├── Equipment/               # Molimo_Equipment.prefab
│   ├── Gameplay/                # Molimo_PauseMenu.prefab
│   ├── HUD/                     # Molimo_HUD.prefab
│   ├── Inventory/               # Molimo_Inventory.prefab
│   ├── LoadingScreen/           # Molimo_LoadingScreen.prefab
│   ├── MainMenu/                # Molimo_MainMenu.prefab
│   ├── PlayerRegistration/      # Molimo_PlayerRegistration.prefab, Molimo_VirtualKeyboard.prefab
│   ├── Session/                 # Molimo_GameSessionManager.prefab
│   ├── Shop/                    # Molimo_Shop.prefab
│   ├── Transitions/             # Molimo_TransitionCanvas.prefab
│   └── WorldMap/                # Molimo_WorldMap.prefab
├── Scenes/                      # 4 Scenes oficiais (.unity + .meta)
│   ├── MainMenu.unity
│   ├── PlayerRegistration.unity
│   ├── Loading.unity
│   └── GameplayUI.unity
├── ScriptableObjects/           # MolimoDemoDatabase.asset, UIAudioLibrary.asset, Items/*.asset
└── Scripts/                     # Namespace MolimoByLulucaGameDev
    ├── Audio/                   # UIAudioManager, UIAudioLibrary, UIAudioSettings, UIAudioButtonBinder, UIAudioEnums
    ├── Core/                    # MolimoUIManager, MolimoPalette, MolimoEnums, MolimoItemSO, MolimoDemoDatabaseSO
    ├── Editor/                  # MolimoPackageBuilder, MolimoAudioSetupWindow, MolimoGameFlowBuilder
    ├── Equipment/               # MolimoEquipmentController, MolimoEquipmentSlotView, IKimStatsProvider
    ├── Gameplay/                # MolimoPauseMenuController
    ├── HUD/                     # MolimoHudController, MolimoSegmentedBar, MolimoSpecialChargeBar, MolimoQuickSlotView
    ├── Inventory/               # MolimoInventoryController, MolimoInventorySlotView, MolimoItemInspectorView
    ├── LoadingScreen/           # MolimoLoadingScreenController
    ├── MainMenu/                # MolimoMainMenuController, MolimoSettingsPanel, MolimoCreditsPanel, MolimoQuitConfirmModal
    ├── PlayerRegistration/      # PlayerRegistrationController, VirtualKeyboardController
    ├── Session/                 # GameSessionManager
    ├── Shop/                    # MolimoShopController, MolimoShopRowView
    ├── Transitions/             # MolimoTransitionCanvasController, MolimoTransitionEnums
    ├── Utilities/               # VeinsPatternController, PixelButtonVisuals, MolimoTooltipController, MolimoConfirmationModal, MolimoDemoControls
    └── WorldMap/                # MolimoWorldMapController, MolimoWorldMapInfoPanel, MolimoWorldMapLegendView, MolimoWorldMapModels

ProjectSettings/
└── EditorBuildSettings.asset    # Ordem oficial das 4 Scenes para Build Profiles
```

---

## 3. Instalação no Projeto Unity 6.5

1. Extraia `MolimoByLulucaGameDev_Unity6_UIKit.zip`.
2. Copie a pasta `Assets/MolimoByLulucaGameDev` para a pasta `Assets/` do seu projeto Unity 6.5 (todos os ficheiros e pastas já acompanham os seus respetivos `.meta` com GUIDs únicos preservados).
   - **Nota sobre áudio:** A pasta `Assets/MolimoByLulucaGameDev/Audio` e `Scripts/Audio` já contêm os 46 ficheiros WAV e o sistema `UIAudioManager` integrados. Se tiver importado anteriormente a pasta isolada `MOLIMO_UI_SoundKit/Unity/Scripts`, remova essa cópia anterior para não duplicar as classes C# no mesmo projeto.
3. Copie `ProjectSettings/EditorBuildSettings.asset` (ou registe as 4 Scenes manualmente no menu **File > Build Profiles** do Unity 6.5):
   - Índice `0`: `Assets/MolimoByLulucaGameDev/Scenes/MainMenu.unity`
   - Índice `1`: `Assets/MolimoByLulucaGameDev/Scenes/PlayerRegistration.unity`
   - Índice `2`: `Assets/MolimoByLulucaGameDev/Scenes/Loading.unity`
   - Índice `3`: `Assets/MolimoByLulucaGameDev/Scenes/GameplayUI.unity`
4. Abra o projeto no Unity 6.5 Editor e aguarde a compilação dos scripts no namespace `MolimoByLulucaGameDev`.
5. Caso seja a primeira vez que utiliza TextMeshPro no projeto, aceite **Import TMP Essential Resources** (`Window > TextMeshPro > Import TMP Essential Resources`).

---

## 4. Configuração de Fontes (TextMeshPro) e AudioMixer

1. **Fontes Pixel Art:** Siga `Assets/MolimoByLulucaGameDev/Art/Fonts/FONTS_SETUP.md` para gerar os `TMP_FontAsset` de **Pixelify Sans** e **JetBrains Mono** (modo Raster/Point).
2. **AudioMixer (Opcional recomendado):** Crie um `AudioMixer` em `Assets/MolimoByLulucaGameDev/Audio/Molimo_AudioMixer.mixer` com grupos `Master > Music`, `SFX`, `UI`, exponha `MasterVolume` e `UIVolume`, e associe ao prefab `Molimo_UIAudioManager.prefab` (`UIAudioManager.uiMixerGroup` e `UIAudioSettings.targetMixer`).

---

## 5. Reconstrução & Validação no Unity 6.5 Editor

Embora as 4 Scenes `.unity`, 15 `.prefab` e `ScriptableObjects` já sigam YAML válido para Unity 6.5 com GUIDs reais dos seus scripts, sprites e áudios, incluímos ferramentas nativas de Editor caso pretenda regenerar ou atualizar o layout detalhado dos painéis de Inventário/Equipamento/Loja diretamente dentro da sua versão local do Unity 6.5:

1. `Molimo > Build Flow > 1. Validar Assets, Audio e Metas` — Reaplica `FilterMode.Point`, `Uncompressed` e `AudioClipLoadType` nos 94 PNGs e 46 WAVs.
2. `Molimo > Build Flow > 2. Construir Todos os Prefabs do Fluxo` — Constrói todos os prefabs completos (`HUD`, `Inventory`, `Equipment`, `Shop`, `WorldMap`, `PauseMenu`, `MainMenu`, `PlayerRegistration`, `VirtualKeyboard`, `LoadingScreen`, `TransitionCanvas`, `UIAudioManager`, `GameSessionManager`).
3. `Molimo > Build Flow > 3. Construir Scenes e Registar Build Profiles` — Reconstrói as 4 Scenes oficiais e regista-as automaticamente em `EditorBuildSettings` / **Build Profiles**.

---

## 6. Fluxo Completo & Controlos em Play Mode

1. Abra `Assets/MolimoByLulucaGameDev/Scenes/MainMenu.unity` e prima **Play**.
2. Clique em **NEW GAME** -> a transição *The Veins* abre a Scene `PlayerRegistration`.
3. Introduza o nome usando o **teclado virtual temático MOLIMO** (clique com rato) ou o **teclado físico** (A–Z, 0–9, Space, Backspace, Enter).
4. Clique em **NEW GAME** (ou prima `Enter`) -> `PlayerRegistrationController` valida o nome, guarda em `GameSessionManager` (`molimo_player_session.json` + `PlayerPrefs`), abre a Scene `Loading` de forma assíncrona e carrega `GameplayUI` (ou o primeiro nível configurado em `GameSessionManager.firstLevelSceneName`).
5. Na Scene `GameplayUI`:
   - `HUD` permanece visível com o nome da guardiã registada.
   - Atalhos integrados (sem recarregar Scene):
     - `M`: abrir/fechar **World Map**
     - `I` ou `Tab`: abrir/fechar **Inventory**
     - `E`: abrir/fechar **Equipment**
     - `B`: abrir/fechar **Shop**
     - `Esc`: fechar painel aberto ou alternar **Pause Menu**
6. Ao regressar ao `MainMenu`, o botão **CONTINUE** fica ativo e carrega diretamente o jogo via `Loading`, sem voltar a pedir o registo do nome.

---

## 7. Nota Técnica de Transparência

Todos os ficheiros C#, `.meta`, GUIDs, `.asset`, `.prefab`, `.unity` e `EditorBuildSettings.asset` foram gerados e verificados por auditoria automatizada de integridade de YAML e referências fora do Unity Editor. Como o Unity 6.5 Editor não está presente neste ambiente Web, a compilação final em Editor, atribuição de `TMP_FontAsset`, criação do `AudioMixer` binário e testes visuais em **Play Mode** devem ser executados diretamente no seu Unity 6.5 Editor.
