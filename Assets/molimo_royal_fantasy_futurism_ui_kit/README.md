# Molimo — Royal Fantasy Futurism UI Kit

UI Kit oficial do projeto **Molimo: A Luz Eterna** (Unity 6.5 / URP).

## Conteúdo

- `MolimoByLulucaGameDev/` — kit completo:
  - `Art/` — icons, borders, components, fonts
  - `Audio/` — sons de UI (buttons, HUD, inventory, shop, menus, navigation, world map, transitions)
  - `Prefabs/` — prefabs prontos (HUD, Inventory, MainMenu, Shop, Transitions, WorldMap, Audio, Session...)
  - `Scenes/` — cenas de demonstração do kit
  - `ScriptableObjects/` — itens e definições de áudio
  - `Scripts/` — código do kit (`MolimoUIManager` central + Audio, Core, Editor, Equipment, Gameplay, HUD, Inventory, LoadingScreen, MainMenu, PlayerRegistration, Session, Shop, Transitions, Utilities, WorldMap)
  - `Documentation/` — guias de integração (`INTEGRATION_GUIDE.md`, `ASSET_IMPORT.md`, ...)

## Convenções

- Namespace: `MolimoByLulucaGameDev` (scripts de Editor: `MolimoByLulucaGameDev.Editor`)
- TextMeshPro obrigatório (usado por ~52 scripts)
- Prefixo `Molimo` em todos os componentes para evitar colisões

## Instalação no projeto Molimo

1. Copiar a pasta `MolimoByLulucaGameDev/` (com todos os `.meta`) para `Assets/`.
2. Abrir o projeto e confirmar que não há erros de compilação.
3. Seguir `Documentation/INTEGRATION_GUIDE.md` para wiring das cenas/prefabs.
