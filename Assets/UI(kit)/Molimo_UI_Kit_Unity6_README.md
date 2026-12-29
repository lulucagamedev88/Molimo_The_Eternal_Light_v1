# MOLIMO — A Luz Eterna | UI Kit (Unity 6.5)

Pacote oficial consolidado e limpo para **Unity 6.5** (`MolimoByLulucaGameDev`).

## Conteúdo da Entrega
- **Art/** — 117 sprites Pixel Art & texturas (com definições `FilterMode.Point` e `Uncompressed` preservadas nos `.meta`)
- **Audio/** — 3 ficheiros WAV oficiais consolidados (`UI_Select.wav`, `UI_Enter.wav`, `UI_Exit.wav`) a 48kHz / 24-bit
- **Scripts/** — 73 scripts C# sob o namespace `MolimoByLulucaGameDev`
- **Prefabs/** — 16 prefabs modulares (HUD, MainMenu, Registration, Cutscene, Inventory, Equipment, Shop, WorldMap, TransitionCanvas, Common)
- **ScriptableObjects/** — Base de dados demo, 9 itens e `UIAudioLibrary.asset`
- **Scenes/** — 5 cenas oficiais (`MainMenu`, `PlayerRegistration`, `Cutscene`, `GameplayUI`, `UITest`)
- **Settings/** — `Molimo_InputActions.inputactions`, `MolimoInputSettings.asset`, `MolimoUIConfig.asset`
- **Animations/** & **Materials/** & **Fonts/** — Animadores, materiais crisp pixel art e guia de fontes
- **Documentation/** — Guias de integração, arquitetura, controlos e changelog

## Instalação no Unity 6.5
1. Copie o conteúdo da pasta `UI(kit)/` para `Assets/MOLIMO/UI/` no seu projeto Unity 6.5 (ou renomeie `UI(kit)` para `UI` dentro de `Assets/MOLIMO/`).
2. Preserve todos os ficheiros `.meta` para manter intactas as referências e os 316 GUIDs entre cenas, prefabs e ScriptableObjects.
3. Confirme que os pacotes **Input System** (`UnityEngine.InputSystem`) e **TextMeshPro** estão instalados e ativos (*Active Input Handling = Input System Package (New)*).
4. No menu superior do Unity Editor, execute `Molimo > Validation > Executar Auditoria Completa` para confirmar 0 erros.
