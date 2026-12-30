# MOLIMO — `Assets/UI_Kit/` (Unity 6.5 URP)

Namespace obrigatório: **`MolimoByLulucaGameDev`**  
Resolução de referência: **`1920×1080` (16:9)** · Canvas Scaler `Scale With Screen Size` · Match **`0.5`**  
Input System: **New Input System** (`Data/Molimo_UIKit.inputactions`)

## Estrutura da Pasta
- `Art/Backgrounds/` — Fundo `desolate_solar_ruins_bg.png` (`Bilinear`, `Clamp`, PPU `100`)
- `Art/Equipment/` — Imagens da Sacola, Carta e Kit de Saúde (`Bilinear`, `Clamp`, PPU `100`)
- `Art/HUD/` — Ícones de HUD em pixel art + `ui_white_pixel.png` (para barras `Filled`)
- `Art/Icons/` — Ícones de armas, escudos, relíquias e consumíveis (`Point`, `Uncompressed`, PPU `16`)
- `Art/Map/` — Rosa dos ventos e marcadores cartográficos (`Point`, `Uncompressed`, PPU `16`)
- `Art/Ornaments/` — Diagrama da Guardiã (`equip_guardian_diagram.png`)
- `Art/UI/` — Sprites geométricos fiéis ao GameView: botões chanfrados 9-slice (`btn_chamfer_*`), abas chanfradas (`panel_tab_*`), rotas tracejadas (`route_dashed.png`), fundo radial do mapa (`map_radial_bg.png`), gradiente de backdrop (`backdrop_gradient.png`), grade sutil (`pixel_grid_tile.png`) e badge circular (`circle_badge.png`)
- `Art/Veins/` — Textura `veins_kingdom_tile.png` (`Repeat`, `Point`, PPU `16`)
- `Audio/Core/` — 3 WAVs oficiais (`UI_Select.wav`, `UI_Enter.wav`, `UI_Exit.wav`)
- `Audio/SoundKit/` — 46 WAVs categorizados (`Buttons`, `Menus`, `HUD`, `WorldMap`, `Inventory`, `Equipment`, `Shop`, `Navigation`, `LoadingScreen`, `TransitionCanvas`), configurados em `DecompressOnLoad` + `PCM`
- `Data/` — `items.json`, `shop.json`, `map_regions.json`, `cutscene_cues.json`, `palette.json`, `Molimo_UIKit.inputactions`
- `Fonts/` — Guia de importação TextMeshPro (`FONTS_SETUP.md`: Cinzel, Plus Jakarta Sans, JetBrains Mono)
- `Prefabs/` — **10 Prefabs pré-gerados e prontos a usar** (`UIKit_CoreSystems.prefab` + 9 janelas `UIKit_*.prefab`)
- `Scenes/` — **9 Scenes completas e abertas diretamente no Unity** (`UIKit_MainMenu.unity` até `UIKit_SoundKit.unity`), com Câmara, `UIKit_CoreSystems`, `EventSystem` (New Input System) e `Canvas` 1920×1080
- `Scripts/Runtime/` — Controladores C# das 9 janelas + `UIKitAssetCatalog`, `UIKitAudioManager`, `UIKitButtonFX`, `UIKitWindowTransition`, `UIKitSession`, `UIKitPalette`, `UIKitModels` (Assembly `Molimo.UIKit.Runtime`)
- `Scripts/Editor/` — `UIKitBuilder.cs` + `UIKitSpriteImportPostprocessor.cs` (Assembly `Molimo.UIKit.Editor`)

## Instalação no Unity 6.5 (URP)
1. **Importar o pacote**:
   - **Opção A (Recomendada):** `Assets > Import Package > Custom Package...` e selecione **`Assets/MOLIMO_UI_Kit_Unity65_URP.unitypackage`**.
   - **Opção B (Pasta direta):** Copie a pasta `Assets/UI_Kit/` (incluindo os `.meta`) para dentro de `Assets/` do seu projeto Unity 6.5 URP.
2. **Pré-requisitos do projeto**:
   - Pacotes **Input System** e **uGUI / TextMeshPro** instalados.
   - Em `Project Settings > Player > Other Settings > Active Input Handling`, selecione **`Input System Package (New)`**.
   - Na primeira abertura de uma cena, se o Unity pedir **Import TMP Essentials**, clique em **Import**.
   - *(Opcional)* Importe as fontes `.ttf` indicadas em `Fonts/FONTS_SETUP.md` para tipografia exata.
3. **Abrir Cenas e Prefabs (já pré-gerados!)**:
   - Abra diretamente qualquer cena em **`Assets/UI_Kit/Scenes/`** (ex.: `UIKit_MainMenu.unity`) ou arraste qualquer prefab de **`Assets/UI_Kit/Prefabs/`**.
   - Se quiser reconstruir ou regenerar tudo pelo Editor, execute **`Molimo > Build UI_Kit (Prefabs & Scenes)`**.
   - As 9 janelas incluídas (também registadas em `ProjectSettings/EditorBuildSettings.asset`):
     1. `UIKit_MainMenu` (`LULUCAGAMEDEV 2027`, Novo Jogo, Continuar, Definições interativas 4 abas, Créditos editáveis persistentes, Sair)
     2. `UIKit_Registration` (`INSERIR NOME · SLOT 01`, `0 / 16`, QWERTY + `—` + `ENT`, `CONFIRMAR`/`APAGAR`/`CANCELAR`)
     3. `UIKit_Cutscene` (`Slot 01`, temporizador `1.8s / 12s`, legendas e `Saltar ›`)
     4. `UIKit_HUD` (`KIM`, barras segmentadas de Vida Rubi com rastro retardado + lerp suave, Stamina Champanhe, XP Ouro e estado `ESTÁVEL`/`CRÍTICO`)
     5. `UIKit_WorldMap` (fundo radial + grade sutil, filtros, `Rotas [Y]`, linhas tracejadas rubi para setores bloqueados, zoom/pan suave, `Focar Região [A]`, `Alternar Estado [X]`)
     6. `UIKit_Inventory` (`1.450 AURUM`, 6 abas, grelha `5×4`, inspetor tático e ações)
     7. `UIKit_Equipment` (`KIM · GUARDIÃ`, Escudo Ancestral, Arma Principal, Sacola com grelha `4×2`, stats, troca rápida `[X]`, modal da Carta)
     8. `UIKit_Shop` (`LOJA · RELICÁRIO DO NÔMADE`, Comprar/Vender, inversão `#DFCFA6/#0D0B09`, saldo após operação)
     9. `UIKit_SoundKit` (`UI_Select`, `UI_Enter`, `UI_Exit` + Mixer UI)

## Menus Utilitários no Unity
- **`Molimo > Build UI_Kit (Prefabs & Scenes)`** — Configura assets e cria todos os 9 Prefabs, 9 Scenes e `UIKit_CoreSystems.prefab`.
- **`Molimo > Configure UI_Kit Sprites & Audio`** — Reaplica padrões de textura (9-slice / Point / Bilinear / Repeat) e áudio PCM.
- **`Molimo > Validate UI_Kit Integrity (Unity 6.5 URP)`** — Verifica JSONs, sprites de UI e caminhos de `items.json`.
- **`Molimo > Export UI_Kit .unitypackage`** — Reexporta o pacote instalável diretamente do Editor.
