# MOLIMO — `UI_Kit` (Unity 6.5 URP)

**Namespace:** `MolimoByLulucaGameDev`  
**Assemblies:** `Molimo.UIKit.Runtime` (21 scripts) · `Molimo.UIKit.Editor` (3 scripts)  
**Resolução de referência:** `1920×1080` (16:9) · `CanvasScaler` `Scale With Screen Size` · Match `0.5`  
**Input System:** New Input System (`Data/Molimo_UIKit.inputactions`)  
**Destino final no projeto Unity:**  
`C:\Users\rgvan\Documents\Game Dev\04_Project_Unity\Molimo_The_Eternal_Light_v1\Assets\UI_Kit_Molimo_LulucaGamedev\UI_Kit`

> **Pacote autocontido:** Todos os scripts, prefabs, cenas, dados JSON, fontes, sprites e documentação residem exclusivamente dentro da pasta `UI_Kit/`. Nenhum script ou utilitário escreve ficheiros fora dessa pasta, e todos os caminhos são resolvidos dinamicamente a partir da localização real do script dentro de `Assets/`.

---

## 1. Estrutura da Pasta `UI_Kit/`
- `Art/Backgrounds/` — Fundo `desolate_solar_ruins_bg.png` (`Bilinear`, `Clamp`, PPU `100`)
- `Art/Equipment/` — Imagens da Sacola, Carta e Kit de Saúde (`Bilinear`, `Clamp`, PPU `100`)
- `Art/HUD/` — Ícones de HUD em pixel art + `ui_white_pixel.png`
- `Art/Icons/` — Ícones de armas, escudos, relíquias e consumíveis (`Point`, `Uncompressed`, PPU `16`)
- `Art/Map/` — Rosa dos ventos e marcadores cartográficos (`Point`, `Uncompressed`, PPU `16`)
- `Art/Ornaments/` — Diagrama da Guardiã (`equip_guardian_diagram.png`)
- `Art/UI/` — Sprites geométricos 9-slice (`btn_chamfer_*`, `panel_tab_*`), `route_dashed.png`, `map_radial_bg.png`, `backdrop_gradient.png`, `pixel_grid_tile.png`, `circle_badge.png`, diagramas de Gamepad/Teclado
- `Art/Veins/` — Textura decorativa opcional (`veins_kingdom_tile.png`)
- `Data/` — `items.json`, `shop.json`, `map_regions.json`, `cutscene_cues.json`, `palette.json`, `Molimo_UIKit.inputactions`
- `Fonts/` — 8 fontes **SIL OFL** (`Cinzel`, `Plus Jakarta Sans`, `JetBrains Mono`) + `FONTS_SETUP.md`
- `Prefabs/` — 10 Prefabs (`UIKit_CoreSystems`, `UIKit_PauseMenu`, `UIKit_MainMenu`, `UIKit_Registration`, `UIKit_Cutscene`, `UIKit_HUD`, `UIKit_WorldMap`, `UIKit_Inventory`, `UIKit_Equipment`, `UIKit_Shop`)
- `Scenes/` — 8 Scenes (`UIKit_MainMenu`, `UIKit_Registration`, `UIKit_Cutscene`, `UIKit_HUD`, `UIKit_WorldMap`, `UIKit_Inventory`, `UIKit_Equipment`, `UIKit_Shop`)
- `Scripts/Runtime/` — 21 scripts C# (`Molimo.UIKit.Runtime.asmdef`)
- `Scripts/Editor/` — 3 scripts C# (`Molimo.UIKit.Editor.asmdef`)
- `README.md` — Guia completo de instalação, configuração e resolução de problemas
- `RELATORIO_TECNICO.md` — Relatório técnico da auditoria, correções aplicadas e estado de testes

---

## 2. Como Instalar a Partir do ZIP (`MOLIMO_UI_Kit_Unity65_URP.zip`)
1. Feche o Unity Editor antes de extrair (recomendado para importação limpa).
2. Descompacte **`MOLIMO_UI_Kit_Unity65_URP.zip`** dentro de:
   ```text
   C:\Users\rgvan\Documents\Game Dev\04_Project_Unity\Molimo_The_Eternal_Light_v1\Assets\UI_Kit_Molimo_LulucaGamedev\
   ```
3. Confirme que a estrutura resultante ficou exatamente:
   ```text
   ...\Molimo_The_Eternal_Light_v1\Assets\UI_Kit_Molimo_LulucaGamedev\UI_Kit\
   ```
   com todos os ficheiros `.meta` incluídos na raiz e subpastas.
4. Abra o projeto no Unity 6.5 para concluir a importação inicial.

---

## 3. Como Importar o `.unitypackage` (`MOLIMO_UI_Kit_Unity65_URP.unitypackage`)
1. Abra o projeto `Molimo_The_Eternal_Light_v1` no Unity 6.5.
2. No menu superior, aceda a **`Assets > Import Package > Custom Package...`**.
3. Selecione **`MOLIMO_UI_Kit_Unity65_URP.unitypackage`**.
4. Na janela **Import Unity Package**, mantenha todos os itens selecionados e clique em **Import**.
5. Todos os ficheiros serão importados diretamente para:
   ```text
   Assets/UI_Kit_Molimo_LulucaGamedev/UI_Kit/
   ```
   preservando integralmente os **GUIDs** originais de scripts, prefabs, cenas, fontes, dados e texturas.

---

## 4. Pacotes UPM Obrigatórios no Unity 6.5
Confirme em **`Window > Package Manager`** (filtro *In Project*) que estes pacotes estão instalados:
- **Universal RP (`com.unity.render-pipelines.universal`)** — Renderização base do projeto Unity 6.5 URP
- **Input System (`com.unity.inputsystem`)** — Sistema de controlos Gamepad / Teclado / Rato (`Molimo_UIKit.inputactions`)
- **Unity UI / TextMeshPro (`com.unity.ugui`)** — Componentes Canvas, uGUI e `TextMeshProUGUI` / `TMP_InputField`

---

## 5. Configurações Obrigatórias do Projeto Unity
Antes de entrar em Play Mode:
1. **Active Input Handling:**  
   Vá a **`Edit > Project Settings > Player > Other Settings > Configuration > Active Input Handling`** e selecione **`Input System Package (New)`** *(ou `Both`)*. Reinicie o Editor se solicitado.
2. **TMP Essentials (TextMeshPro):**  
   Se o Unity apresentar a janela **TMP Importer** na primeira abertura de uma cena ou prefab UI, clique em **`Import TMP Essentials`** *(ou execute `Window > TextMeshPro > Import TMP Essential Resources`)*.
3. **Fontes Oficiais:**  
   As 8 fontes `.ttf` (`Cinzel`, `Plus Jakarta Sans`, `JetBrains Mono`) estão em `Fonts/` e são convertidas dinamicamente em `TMP_FontAsset` durante o Play Mode pelo `UIKitFontManager` (sem quebrar referências em Edit Mode).

---

## 6. Como Executar o Builder e Regenerar Prefabs / Cenas
Os 10 Prefabs e as 8 Cenas já seguem prontos nos ficheiros distribuídos. Se quiser recompilar e re-serializar tudo diretamente na versão exata do seu Unity Editor ou registar automaticamente as cenas no Build Settings:
1. No menu superior do Unity, clique em:
   ```text
   Molimo > Build UI_Kit (Prefabs & Scenes)
   ```
2. Este comando:
   - Reaplica as definições de sprite (`UIKitSpriteImportPostprocessor`) em toda a pasta `Art/`.
   - Recria os 10 Prefabs em `Prefabs/` (`UIKit_CoreSystems`, `UIKit_PauseMenu` e os 8 prefabs de janelas).
   - Recria as 8 Cenas em `Scenes/` com `Main Camera`, `AudioListener`, `EventSystem` (`InputSystemUIInputModule`), `CanvasScaler` `1920x1080` (`Match = 0.5`), `UIKit_CoreSystems` e `UIKit_PauseMenu` nas cenas de jogo/UI.
   - Liga automaticamente `UIKit_WorldMap.prefab`, `UIKit_Inventory.prefab` e `Molimo_UIKit.inputactions` ao `UIKit_CoreSystems.prefab`.
   - Regista as 8 cenas em **`File > Build Settings`** sem apagar outras cenas válidas do projeto.

Se apenas precisar de registar as cenas existentes sem reconstruir prefabs:
```text
Molimo > Register UI_Kit Scenes in Build Settings
```

---

## 7. Como Validar a Integridade do Pacote
Execute no menu do Unity:
```text
Molimo > Validate UI_Kit Integrity (Unity 6.5 URP)
```
O validador verifica:
- Presença dos 5 ficheiros `.json` e de `Molimo_UIKit.inputactions` em `Data/`.
- Presença dos 12 sprites essenciais de interface em `Art/UI/` e `Art/HUD/`.
- Presença das 8 fontes `.ttf` em `Fonts/`.
- Validade de todos os caminhos de `spritePath` em `Data/items.json` relativos à localização real de `UI_Kit/`.

Resultado esperado no Console:  
`[MOLIMO UI_Kit] Validação OK — todos os JSONs, sprites e caminhos estão íntegros.`

---

## 8. Mapeamento de Controlos (Preservado)
- **`D-Pad ↑` (`<Gamepad>/dpad/up`) / Tecla `M`** — Abre/fecha o **World Map** *(exclusivo do HUD; pausa a gameplay enquanto aberto; bloqueado no Pause Menu)*.
- **`View / Select` (`<Gamepad>/select`) / Tecla `I`** — Abre/fecha o **Inventário** *(exclusivo do HUD; pausa a gameplay enquanto aberto; bloqueado no Pause Menu)*.
- **`Start` (`<Gamepad>/start`) / Tecla `Esc`** — Abre/fecha o **Pause Menu** *(exclusivo do HUD quando não há overlay/modal externo aberto)*.
- **`B` (`<Gamepad>/buttonEast`)** — Recuar/Cancelar/Fechar janela ou subpainel ativo.

---

## 9. Resolução de Problemas (Troubleshooting)
- **Erro de Input ao entrar em Play Mode (`InvalidOperationException: You are trying to read Input using the UnityEngine.Input class...`):**  
  Confirme que `Active Input Handling` está em **`Input System Package (New)`** ou **`Both`** em *Project Settings > Player*.
- **Textos aparecem em quadrado branco ou pedem TMP Essentials:**  
  Execute **`Window > TextMeshPro > Import TMP Essential Resources`** e reinicie o Play Mode. O `UIKitSession` aplica as fontes `Cinzel`, `Plus Jakarta Sans` e `JetBrains Mono` automaticamente em runtime.
- **Erro ao carregar cena a partir de outro menu (`Scene '...' couldn't be loaded because it has not been added to the build settings`):**  
  Execute **`Molimo > Register UI_Kit Scenes in Build Settings`** (ou `Molimo > Build UI_Kit (Prefabs & Scenes)`).
- **Sprites da UI ou ícones aparecem desfocados:**  
  Execute **`Molimo > Configure UI_Kit Sprites`** para reaplicar `Point` nos ícones/pixel art e `Bilinear` + 9-slice nos elementos geométricos.
- **Conflito de pastas ou duplicação ao importar:**  
  Garanta que existe apenas **uma** cópia da pasta `UI_Kit` dentro do projeto (idealmente em `Assets/UI_Kit_Molimo_LulucaGamedev/UI_Kit/`) para evitar scripts ou GUIDs duplicados.
