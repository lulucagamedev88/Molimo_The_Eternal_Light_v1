# Mapeamento de Integração de Pastas — MOLIMO UI Kit (Unity 6.5 URP)

Namespace obrigatório: `MolimoByLulucaGameDev` (`MolimoByLulucaGameDev.Editor` nos scripts de Editor).
Alvo: **Desktop HD 1920×1080 (16:9)** — zero arquivos ou dependências Android/Gradle/Mobile.

| Pasta no Pacote | Destino Recomendado no Projeto Unity | Conteúdo |
|---|---|---|
| `Assets/MOLIMO/UI/Scripts/Core/` + Managers | `Assets/_Core/` | `MolimoUIManager`, `UIResolutionManager`, `UISafeAreaController`, `MolimoInputManager`, `MolimoInputStateManager`, `GameSessionManager`, `SaveSystemManager`, `SettingsManager` |
| `Assets/MOLIMO/UI/Animations/` | `Assets/Animations/UI/` | Animator Controllers e `.anim` de transição/botões/caret |
| `Assets/MOLIMO/UI/Art/`, `Fonts/`, `Materials/` | `Assets/Art/UI/` | 117 sprites PNG (Point/Uncompressed), materiais Pixel Art e guia de fontes |
| `Assets/MOLIMO/UI/Audio/` | `Assets/Audio/UI/` | 3 WAVs oficiais UI (`UI_Select`, `UI_Enter`, `UI_Exit`) |
| `Assets/MOLIMO/UI/ScriptableObjects/` | `Assets/Data/UI/` | `MolimoDemoDatabase`, `MolimoCutsceneData`, `UIAudioLibrary` e 9 itens demo |
| `Assets/MOLIMO/UI/Scripts/Editor/` | `Assets/Editor/MolimoUI/` | `MolimoPackageBuilder`, `MolimoGameFlowBuilder`, `MolimoInputValidator`, `UISetupValidator`, `MolimoAudioSetupWindow` |
| `Assets/MOLIMO/UI/Scenes/` | `Assets/Scenes/` | `MainMenu`, `PlayerRegistration`, `Cutscene`, `GameplayUI`, `UITest` |
| `Assets/MOLIMO/UI/Scripts/` (módulos) | `Assets/Scripts/UI/` | Audio, Cutscene, Equipment, HUD, Input, Inventory, Map, Navigation, Registration, Shop, Transitions, Utilities |
| `Assets/MOLIMO/UI/Settings/` | `Assets/Settings/UI/` | `Molimo_InputActions.inputactions`, `MolimoInputSettings.asset`, `MolimoUIConfig.asset`, `Molimo_UI_Integration_Manifest.json`, `UI_PIXEL_ART_SETTINGS.txt` |
| `Assets/MOLIMO/UI/Prefabs/` + `Documentation/` | `Assets/UI/` | 16 Prefabs modulares e documentação técnica |

## Aviso sobre `OptionalSoundKit_46WAVs/`
A pasta `OptionalSoundKit_46WAVs/` contém os 46 WAVs estendidos de interface e documentação. **Não importe os scripts C# de `MOLIMO_UI_SoundKit/Unity/Scripts/` em conjunto com `Assets/MOLIMO/UI/Scripts/Audio/`**, pois possuem nomes de classe idênticos (`UIAudioManager`, `MolimoAudioSetupWindow`, etc.).

## Nota de Revisão de Build / Input
1. No Unity: **Edit → Project Settings → Player → Active Input Handling** = `Input System Package (New)`.
2. Menu **Molimo → 1. Validar Definições Pixel Art dos Sprites** e **Molimo → Input → Executar Auditoria Hybrid Input**.
3. O Prólogo (`Cutscene`) inicia sem legendas nem prompts visuais (`showPrologueUiPrompts = false`, `subtitlesEnabledByDefault = false`), mantendo o skip funcional via `B` (Xbox) / `Esc`.
