# UI Kit — contrato de integração

## Escopo
A raiz futura do kit é `Assets/Molimo/UI/`. Esta pasta contém apenas este contrato; nenhum asset visual foi criado. Preserve os `.meta` e os GUIDs durante a importação.

## Destino dos assets
- Prefabs de menus, HUD, mapa e overlays: `Assets/Molimo/UI/Prefabs/`, usando subpastas por módulo.
- Sprites e texturas: `Assets/Molimo/UI/Art/`, preservando as subpastas de buttons, panels, icons e textures.
- Áudios de UI: `Assets/Molimo/UI/Audio/`.
- Scripts do kit: `Assets/Molimo/UI/Scripts/`, sempre no namespace `MolimoByLulucaGameDev`.
- Cenas de demonstração: `Assets/Molimo/UI/Scenes/`, mantidas fora dos Build Profiles do jogo.

O router lógico fica em `Assets/Molimo/Scripts/UI/MolimoUIInputRouter.cs`. O asset de input é `Assets/Molimo/Settings/Set_Input/InputSystem_Actions.inputactions`. Para ativar, anexe o componente a um objeto persistente da cena; as referências de EventSystem, módulo e asset são resolvidas automaticamente quando deixadas vazias.

## Eventos para o kit subscrever
O router expõe os eventos abaixo; os novos menus, HUD e mapa devem usar estes pontos de extensão:

- `OnPauseRequested` (`Action`): solicitar a camada de pause.
- `OnMapRequested` (`Action`): solicitar a camada de mapa.
- `OnPrevTab` (`Action`): aba anterior.
- `OnNextTab` (`Action`): próxima aba.
- `OnSecondaryAction` (`Action`): ação secundária.
- `OnDetailsOrFilter` (`Action`): detalhes ou filtro.
- `OnMapPanZoom` (`Action<Vector2>`): pan/zoom do mapa; `Vector2.zero` encerra o movimento.

Ao receber Pause ou Mapa, o kit deve chamar `PushPause(root, initialFocus)` ou `PushMap(root, initialFocus)` para abrir a camada, anexar o root e definir o foco inicial; o router ativa o root ao abrir e desativa ao fechar. Sem subscribers nesses eventos, o router cria uma entrada lógica e bloqueia o map `Player`. `Cancel` fecha somente a camada superior; o map `Player` é restaurado quando a pilha ficar vazia. Use `CloseTopModal()` para fechar por um botão e `CloseAllModals()` para encerrar tudo.

## Resoluções de validação do Game View
Use estes presets no Unity 6.5, com `1920x1080` como referência principal do Canvas:

| Preset | Resolução |
| --- | --- |
| 16:9 Full HD (padrão) | 1920x1080 |
| 16:10 | 1920x1200 |
| WXGA | 1366x768 |
| QHD | 2560x1440 |
| 4K UHD | 3840x2160 |
| 21:9 | 3440x1440 |
| 21:9_01 | 2560x1080 |

Estes são os presets de teste do projeto; o Game View permite tamanho livre e esta lista não limita o Unity.
