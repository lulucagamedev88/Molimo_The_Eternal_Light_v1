# MOLIMO — `Assets/UI_Kit/` (Unity 6.5 URP)

Namespace obrigatório: **`MolimoByLulucaGameDev`**  
Resolução de referência: **`1920×1080` (16:9)** · Canvas Scaler `Scale With Screen Size` · Match **`0.5`**  
Input System: **New Input System** (`Assets/Molimo/Settings/Set_Input/InputSystem_Actions.inputactions`)

## Estrutura da Pasta
- `Art/Backgrounds/` — Fundo `desolate_solar_ruins_bg.png` (`Bilinear`, `Clamp`, PPU `100`)
- `Art/Equipment/` — Imagens da Sacola, Carta e Kit de Saúde (`Bilinear`, `Clamp`, PPU `100`)
- `Art/HUD/` — Ícones de HUD em pixel art + `ui_white_pixel.png` (para barras `Filled`)
- `Art/Icons/` — Ícones de armas, escudos, relíquias e consumíveis (`Point`, `Uncompressed`, PPU `16`)
- `Art/Map/` — Rosa dos ventos e marcadores cartográficos (`Point`, `Uncompressed`, PPU `16`)
- `Art/Ornaments/` — Diagrama da Guardiã (`equip_guardian_diagram.png`)
- `Art/UI/` — Sprites geométricos fiéis ao GameView: botões chanfrados 9-slice (`btn_chamfer_*`), abas chanfradas (`panel_tab_*`), rotas tracejadas (`route_dashed.png`), fundo radial do mapa (`map_radial_bg.png`), gradiente de backdrop (`backdrop_gradient.png`), grade sutil (`pixel_grid_tile.png`) e badge circular (`circle_badge.png`)
- `Art/Veins/` — Textura decorativa opcional (`veins_kingdom_tile.png`, desativada por padrão nos módulos)
- `Data/` — `items.json`, `shop.json`, `map_regions.json`, `cutscene_cues.json`, `palette.json`
- `Fonts/` — Guia de importação TextMeshPro (`FONTS_SETUP.md`: Cinzel, Plus Jakarta Sans, JetBrains Mono)
- `Prefabs/` — **9 Prefabs pré-gerados e prontos a usar** (`UIKit_CoreSystems.prefab` + 8 janelas `UIKit_*.prefab`)
- `Scenes/` — **8 Scenes completas e abertas diretamente no Unity** (`UIKit_MainMenu.unity` até `UIKit_Shop.unity`), com Câmara, `UIKit_CoreSystems`, `EventSystem` (New Input System) e `Canvas` 1920×1080
- `Scripts/Runtime/` — Controladores C# das 8 janelas + `UIKitAssetCatalog`, `UIKitAudioManager` (gestor de definições de áudio), `UIKitButtonFX`, `UIKitWindowTransition`, `UIKitSession`, `UIKitPalette`, `UIKitModels` (Assembly `Molimo.UIKit.Runtime`)
- `Scripts/Editor/` — `UIKitBuilder.cs` + `UIKitAutoBuildSettings.cs` + `UIKitSpriteImportPostprocessor.cs` (Assembly `Molimo.UIKit.Editor`)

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
   - As 8 cenas são registadas automaticamente em **Build Settings** (`Molimo > Register UI_Kit Scenes in Build Settings`).
   - Se quiser reconstruir ou regenerar tudo pelo Editor, execute **`Molimo > Build UI_Kit (Prefabs & Scenes)`**.
   - As 8 janelas incluídas:
     1. `UIKit_MainMenu` (`Novo Jogo`, `Continuar`, `Definições` interativas em 4 abas com definições de Áudio preservadas, `Créditos` editáveis persistentes, `Sair`, janela `Save Slots` com `Limpar Saves` no rodapé e rodapé `LULUCAGAMEDEV 2027`)
     2. `UIKit_Registration` (`INSERIR NOME · SLOT 01`, `0 / 16`, QWERTY + `—` + `ENT`, `CONFIRMAR`/`APAGAR`/`CANCELAR`)
     3. `UIKit_Cutscene` (`Slot 01`, temporizador `1.8s / 12s`, legendas e `Saltar ›`)
     4. `UIKit_HUD` (`KIM`, barras segmentadas de Vida Rubi com rastro retardado + lerp suave, Stamina Champanhe, XP Ouro e estado `ESTÁVEL`/`CRÍTICO`)
     5. `UIKit_WorldMap` (área de navegação expandida `1760×920`, fundo radial + grade sutil, filtros, `Rotas [Y]`, linhas tracejadas rubi para setores bloqueados, zoom/pan suave, `Focar Região [A]`, `Alternar Estado [X]`)
     6. `UIKit_Inventory` (`1.450 AURUM`, 6 abas, grelha `5×4` com células quadradas chanfradas em Pedra Ancestral `#282119`, inspetor tático e ações)
     7. `UIKit_Equipment` (`KIM · GUARDIÃ`, Escudo Ancestral, Arma Principal, Sacola com grelha `4×2`, 4 cards de stats, troca rápida `[X]`, modal da Carta)
     8. `UIKit_Shop` (`LOJA · RELICÁRIO DO NÔMADE`, Comprar/Vender, inversão `#DFCFA6/#0D0B09`, saldo após operação)

## Menus Utilitários no Unity
- **`Molimo > Build UI_Kit (Prefabs & Scenes)`** — Configura sprites e cria todos os 9 Prefabs (`UIKit_CoreSystems` + 8 janelas) e 8 Scenes.
- **`Molimo > Configure UI_Kit Sprites`** — Reaplica padrões de textura (9-slice / Point / Bilinear / Repeat) para URP.
- **`Molimo > Register UI_Kit Scenes in Build Settings`** — Regista todas as 8 cenas no Build Settings.
- **`Molimo > Validate UI_Kit Integrity (Unity 6.5 URP)`** — Verifica JSONs, sprites de UI e caminhos de `items.json`.
- **`Molimo > Export UI_Kit .unitypackage`** — Reexporta o pacote instalável diretamente do Editor.
