# RELATÓRIO TÉCNICO — MOLIMO UI-Kit (Auditoria e Reconstrução Unity 6.5 URP)

**Data:** 2027-01-01  
**Namespace:** `MolimoByLulucaGameDev`  
**Destino final previsto no projeto Unity:**  
`C:\Users\rgvan\Documents\Game Dev\04_Project_Unity\Molimo_The_Eternal_Light_v1\Assets\UI_Kit_Molimo_LulucaGamedev\UI_Kit`  
**Assemblies:** `Molimo.UIKit.Runtime` (21 scripts `.cs`) · `Molimo.UIKit.Editor` (3 scripts `.cs`)

---

## 1. Resumo Executivo da Auditoria
Esta reconstrução auditou integralmente todos os scripts C# (Runtime e Editor), ficheiros `.asmdef`, 10 Prefabs, 8 Cenas `.unity`, 6 ficheiros de dados (`Data/`), 8 fontes `.ttf`, 45 recursos gráficos (`Art/`), ficheiros `.meta` e os pacotes de distribuição `.unitypackage` e `.zip` da versão anterior.

Foram identificados e corrigidos **6 problemas técnicos reais** que não se manifestavam no AI Studio Preview web, mas causariam falha de compilação no Unity Editor, perda de ícones ao reconstruir via Builder em subpasta, falha de fonte dinâmica nos overlays, risco de referências nulas de fonte em Edit Mode, ausência de componentes de atalho pré-ligados nas cenas ou importação para o caminho errado no `.unitypackage`.

---

## 2. Problemas Encontrados na Auditoria e Correções Aplicadas

### Problema 1 — Erro de compilação C# em `UIKitBuilder.cs:763` (`CS1061`)
- **Causa:** `BuildRegistration()` invocava `fx.ApplyImmediate()`, mas `UIKitButtonFX.cs` só possuía o método privado `ApplyInstant()`. Sem esta correção, o código Editor não compilava dentro do Unity.
- **Correção aplicada:** Adicionado `public void ApplyImmediate() => ApplyInstant();` em `Scripts/Runtime/UIKitButtonFX.cs`.

### Problema 2 — Caminho fixo `Assets/UI_Kit/` ao carregar ícones de `items.json` em `UIKitBuilder.cs`
- **Causa:** Embora `ValidateIntegrity()` e `UIKitAssetCatalog.FindSprite()` já resolvessem caminhos relativos a `UI_Kit/`, `UIKitBuilder.LoadSprite(string path)` chamava `AssetDatabase.LoadAssetAtPath<Sprite>(path)` diretamente. Ao executar `Molimo > Build UI_Kit` dentro de `Assets/UI_Kit_Molimo_LulucaGamedev/UI_Kit/`, `BuildInventory()` (linhas 1174 e 1235) falharia ao localizar os sprites definidos em `Data/items.json` (`"Assets/UI_Kit/Art/..."`).
- **Correção aplicada:** Criado o auxiliar `ResolveAssetPath(string path)` em `Scripts/Editor/UIKitBuilder.cs` (partilhado por `LoadSprite()` e `ValidateIntegrity()`) para mapear qualquer caminho contendo `/UI_Kit/` ou `UI_Kit/` para o `RootDir` detetado dinamicamente.

### Problema 3 — Referência a `TMP_FontAsset` não persistente em Edit Mode (`UIKitFontManager.cs`)
- **Causa:** `UIKitFontManager.GetOrCreateFontAsset()` gera um `TMP_FontAsset` dinâmico em memória (não gravado em disco). `UIKitBuilder.BuildModule()` chamava `ApplyCatalogFontsToScene()` em Edit Mode imediatamente antes de `PrefabUtility.SaveAsPrefabAsset()` e `EditorSceneManager.SaveScene()`, o que arriscava serializar referências nulas (`{fileID: 0}`) após recarregar o projeto.
- **Correção aplicada:** Em `Scripts/Runtime/UIKitFontManager.cs`, adicionado guarda `#if UNITY_EDITOR` para não atribuir `tmpAsset` não persistente quando `!Application.isPlaying`, preservando `LiberationSans SDF` válido nos ficheiros serializados e aplicando `Cinzel` / `Plus Jakarta Sans` / `JetBrains Mono` normalmente em Play Mode.

### Problema 4 — Overlays de Mapa e Inventário sem aplicação de fontes ao instanciar (`UIKitWorldMapToggle.cs`, `UIKitInventoryToggle.cs`)
- **Causa:** `UIKitSession.ApplyCatalogFontsToScene()` executava apenas em `Awake()` e `SceneManager.sceneLoaded`. Ao abrir `UIKit_WorldMap.prefab` ou `UIKit_Inventory.prefab` pela primeira vez como overlay durante o HUD, os respetivos `TextMeshProUGUI` mantinham a fonte padrão TMP em vez de receberem as fontes do catálogo.
- **Correção aplicada:** Em `EnsureOverlayInstance()` de `Scripts/Runtime/UIKitWorldMapToggle.cs` e `Scripts/Runtime/UIKitInventoryToggle.cs`, adicionada chamada direta a `UIKitFontManager.ApplyCatalogFontsToScene(UIKitSession.Instance.catalog)` logo após instanciar o prefab.

### Problema 5 — `UIKitWorldMapToggle` e `UIKitInventoryToggle` ausentes no `UIKit_CoreSystems` das 8 Cenas `.unity`
- **Causa:** `Prefabs/UIKit_CoreSystems.prefab` já incluía os dois componentes ligados aos prefabs `UIKit_WorldMap.prefab` e `UIKit_Inventory.prefab`, mas as 8 cenas pré-serializadas em `Scenes/` só possuíam `UIKitAssetCatalog`, `UIKitAudioManager` e `UIKitSession`. Em runtime sem re-executar o Builder, `UIKitSession.EnsureGameplayToggles()` adicionava os componentes dinamicamente sem `worldMapPrefab` / `inventoryPrefab` ligados.
- **Correção aplicada:** Os componentes `UIKitWorldMapToggle` (ligado ao prefab `guid: 43440f49b70ffae2a477bba41c7bae83`) e `UIKitInventoryToggle` (ligado ao prefab `guid: cfbe9c885f7e445108924a559bb72f39`) foram injetados com `fileID` únicos e verificados no GameObject `UIKit_CoreSystems` de todas as 8 cenas `.unity`.

### Problema 6 — `pathname` incorreto no pacote `.unitypackage` anterior
- **Causa:** O ficheiro `MOLIMO_UI_Kit_Unity65_URP.unitypackage` anterior utilizava o prefixo interno `Assets/UI_Kit/...` em vez do destino obrigatório `Assets/UI_Kit_Molimo_LulucaGamedev/UI_Kit/...`.
- **Correção aplicada:** Reconstrução completa de `Assets/MOLIMO_UI_Kit_Unity65_URP.unitypackage` e `public/MOLIMO_UI_Kit_Unity65_URP.unitypackage` com todos os 123 ativos/pastas e respetivos `.meta` mapeados para `Assets/UI_Kit_Molimo_LulucaGamedev/UI_Kit/...`, além da reconstrução de `public/MOLIMO_UI_Kit_Unity65_URP.zip` com raiz limpa `UI_Kit/...`.

---

## 3. Ficheiros Modificados Nesta Auditoria
- `Scripts/Runtime/UIKitButtonFX.cs`
- `Scripts/Runtime/UIKitFontManager.cs`
- `Scripts/Runtime/UIKitWorldMapToggle.cs`
- `Scripts/Runtime/UIKitInventoryToggle.cs`
- `Scripts/Editor/UIKitBuilder.cs`
- `Scenes/UIKit_MainMenu.unity`
- `Scenes/UIKit_Registration.unity`
- `Scenes/UIKit_Cutscene.unity`
- `Scenes/UIKit_HUD.unity`
- `Scenes/UIKit_WorldMap.unity`
- `Scenes/UIKit_Inventory.unity`
- `Scenes/UIKit_Equipment.unity`
- `Scenes/UIKit_Shop.unity`
- `README.md`
- `RELATORIO_TECNICO.md`
- Pacotes reconstruídos: `Assets/MOLIMO_UI_Kit_Unity65_URP.unitypackage`, `public/MOLIMO_UI_Kit_Unity65_URP.unitypackage`, `public/MOLIMO_UI_Kit_Unity65_URP.zip`

---

## 4. Estrutura Final e Dependências
- **Scripts:** `Scripts/Runtime/` (21 `.cs` + `Molimo.UIKit.Runtime.asmdef`) e `Scripts/Editor/` (3 `.cs` + `Molimo.UIKit.Editor.asmdef`)
- **Prefabs (`Prefabs/`):** 10 prefabs (`UIKit_CoreSystems`, `UIKit_PauseMenu` e as 8 janelas `UIKit_*.prefab`)
- **Cenas (`Scenes/`):** 8 cenas `.unity`
- **Dados (`Data/`):** `items.json`, `shop.json`, `map_regions.json`, `cutscene_cues.json`, `palette.json`, `Molimo_UIKit.inputactions`
- **Fontes (`Fonts/`):** 8 fontes `.ttf` SIL OFL + `FONTS_SETUP.md`
- **Arte (`Art/`):** 45 ficheiros gráficos distribuídos por `Backgrounds/`, `Equipment/`, `HUD/`, `Icons/`, `Map/`, `Ornaments/`, `UI/` e `Veins/`
- **Dependências Unity:** `com.unity.render-pipelines.universal` (URP), `com.unity.inputsystem` e `com.unity.ugui` (uGUI / TextMeshPro). Zero dependências Web (`React`, `HTML`, `CSS` ou APIs de browser).
- **Controlos preservados:** `D-Pad ↑`/`M` (World Map), `View/Select`/`I` (Inventário), `Start`/`Esc` (Pause Menu), `B`/Cancel e `Data/Molimo_UIKit.inputactions` mantidos exatamente como validado no Preview.

---

## 5. Validações Estáticas Executadas Neste Ambiente
| Verificação | Método | Resultado |
|---|---|---|
| Ficheiros `.meta` em falta ou órfãos | Auditoria Python em toda a árvore `Assets/UI_Kit/` | **OK** (0 em falta, 0 órfãos) |
| Integridade e unicidade de GUIDs | Auditoria Python de todos os `.meta` dentro de `UI_Kit/` | **OK** (123 GUIDs únicos, 0 duplicados) |
| Sintaxe JSON / `.inputactions` / `.asmdef` | `json.load()` nos 6 ficheiros `Data/` e 2 `.asmdef` | **OK** (todos válidos) |
| Caminhos de `items.json` | Verificação de existência relativa a `UI_Kit/` no disco | **OK** (100% dos sprites presentes) |
| Balanceamento sintático C# | Parser Python de chavetas/parênteses nos 24 `.cs` | **OK** (todos balanceados) |
| Referências cruzadas `UIKitBuilder` ↔ Runtime | Análise estática de chamadas e campos públicos entre scripts | **OK** (`ApplyImmediate()` corrigido, 0 chamadas inválidas restantes) |
| Guardas `#if UNITY_EDITOR` em `Runtime/` | Scanner estático nos 21 scripts Runtime | **OK** (0 usos desprotegidos) |
| Referências YAML internas (`fileID` e `guid`) | Scanner YAML nos 10 Prefabs e 8 Cenas | **OK** (0 referências partidas; `UIKitWorldMapToggle` e `UIKitInventoryToggle` presentes nas 8 cenas e em `UIKit_CoreSystems.prefab`) |
| Manifesto `.unitypackage` | Leitura `tarfile` em `Assets/` e `public/` | **OK** (todos os `pathname` sob `Assets/UI_Kit_Molimo_LulucaGamedev/UI_Kit/...`, sem temporários) |
| Integridade `.zip` | `zipfile.testzip()` + inspeção da raiz `UI_Kit/` | **OK** (`testzip() == None`, 100% dos ficheiros e `.meta` incluídos) |
| Compilação e Lint do Web Preview | `compile_applet` e `lint_applet` | **OK** (sem erros) |

---

## 6. Limitações Conhecidas e Testes Pendentes no Unity Editor
- **Unity Editor 6.5 não instalado neste ambiente:** Este ambiente Linux não dispõe do Unity Editor nem dos assemblies `UnityEngine.*` / `UnityEditor.*`. Por isso, **não foi executada compilação real do código C# dentro do Unity nem testes em Play Mode** neste ambiente.
- **Testes obrigatórios ao abrir no Unity Editor 6.5:**
  1. Confirmar 0 erros de compilação na janela Console após importar o pacote.
  2. Verificar `Active Input Handling = Input System Package (New)` e importar *TMP Essentials* se pedido.
  3. Executar **`Molimo > Validate UI_Kit Integrity (Unity 6.5 URP)`** (opcionalmente **`Molimo > Build UI_Kit (Prefabs & Scenes)`** para registar todas as cenas no Build Settings e validar re-serialização no seu Editor).
  4. Testar em Play Mode todas as cenas, transições, botões do Pause Menu (`RETOMAR`, `EQUIPMENT`, `REINICIAR`, `DEFINIÇÕES`, `MENU PRINCIPAL`) e atalhos de Gamepad/Teclado (`D-Pad ↑`/`M`, `View`/`I`, `Start`/`Esc`, `B`).
- **Entrega dos ficheiros:** Como o servidor não tem acesso ao disco local Windows (`C:\Users\rgvan\...`), ambos os pacotes reconstruídos são entregues prontos para download direto pela interface da aplicação.
