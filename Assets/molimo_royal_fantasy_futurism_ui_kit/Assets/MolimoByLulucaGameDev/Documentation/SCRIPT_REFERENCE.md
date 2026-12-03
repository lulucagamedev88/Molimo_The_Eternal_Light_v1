# SCRIPT_REFERENCE — Namespace `MolimoByLulucaGameDev`

Referência técnica de todos os scripts C# incluídos no pacote.

---

## Scripts/Core

### `MolimoEnums.cs`
- **Responsabilidade:** Define as enumerações base do domínio (`ItemCategory`, `ItemRarity`, `EquipmentSlotType`, `HudStateMode` com 5 estados, `ShopTransactionMode`, `ProgressBarTone` incluindo `Ruby`).

### `MolimoPalette.cs`
- **Responsabilidade:** Centraliza as cores oficiais da paleta 60-30-10 de Molimo (incluindo `DarkRuby`, `RubyHighlight`, `RubyShadow`) e métodos auxiliares de conversão (`GetRarityAccent`, `GetCategoryLabel`, `GetRarityLabel`, `GetSlotLabel`).

### `MolimoItemSO.cs` (`ScriptableObject`)
- **Menu:** `Molimo > Data > Item Definition`
- **Campos no Inspector:** `itemId`, `displayName`, `category`, `rarity`, `icon`, `price`, `maxStack`, `sellMultiplier`, `equipSlot`, `isConsumable`, `description`, `stats`.
- **Utilização:** Asset partilhado entre Inventário, Equipamento e Loja.

### `MolimoDemoDatabaseSO.cs` (`ScriptableObject`)
- **Menu:** `Molimo > Data > Demo Database`
- **Responsabilidade:** Armazena o saldo inicial de Aurum, itens iniciais da mochila, equipamento inicial e estoque do mercador para a cena `Molimo_UI_Demo`.

### `MolimoUIManager.cs` (`MonoBehaviour`)
- **Dependências:** `MolimoHudController`, `MolimoInventoryController`, `MolimoEquipmentController`, `MolimoShopController`.
- **Responsabilidade:** Coordena a visibilidade dos módulos, gere o saldo global de Aurum (`TrySpendAurum`, `AddAurum`, `SetAurum`), propaga eventos de equipar/consumir para o HUD e ativa/desativa globalmente as *Veias do Reino* (`SetVeinsEnabled`).

---

## Scripts/HUD

### `MolimoHudController.cs`
- **Dependências:** `portraitImage` / `criticalFrameOverlay` (Retrato de Kim à esquerda), `MolimoSegmentedBar` (`healthBar` em Rubi Escuro e `staminaBar` em Verde-oliva), `MolimoSpecialChargeBar` (`specialChargeBar`), `MolimoQuickSlotView` (Arma, Escudo, Elixir).
- **Métodos principais:** `ApplyHudState(HudStateMode)` (5 estados: `Exploracao`, `Combate`, `Critico`, `HabilidadeDisponivel`, `StaminaBaixa`), `SetPortraitSprite(Sprite)`, `SetVitality(current, max)`, `ApplyDamage(amount)`, `RestoreVitality(amount)`, `SetStamina(current, max)`, `ConsumeStamina(amount)`, `RestoreEnergy(amount)`, `RegisterEnemyDefeated()`, `UseSpecialSkill()`, `SetEquippedLoadout(weapon, shield)`, `SetAurum(amount)`, `SetRegion(title, subtitle)`.
- **Comportamento:** Muda automaticamente a barra de Vida para estado crítico quando desce abaixo de `criticalHealthThreshold` (padrão `25%`) e nunca aumenta a Carga Especial por dano ou tempo.

### `MolimoSegmentedBar.cs`
- **Responsabilidade:** Atualiza visualmente segmentos discretos (`Image[]`) sem distorção (`Ruby`, `Olive`, `Amber`, `Clay`, `Gold`), controla visibilidade opcional dos números (`SetNumericVisible`) e anima o rasto de perda de vida (`damageTrailImage`).

### `MolimoSpecialChargeBar.cs`
- **Responsabilidade:** Gere a barra de Carga da Habilidade Especial em Ouro Champanhe e Marfim. Garante que a carga só sobe em `RegisterConfirmedEnemyDefeat()` (`+1` por derrota confirmada), permite configurar `requiredDefeats`, exibe o estado `DISPONÍVEL` com animação breve e discreta (sem neon) e só reinicia para `0` em `TryConsumeSpecialSkill()`.

### `MolimoQuickSlotView.cs`
- **Responsabilidade:** Apresenta o ícone do item rápido, moldura por raridade, anel de seleção e atalho de teclado.

---

## Scripts/Inventory

### `MolimoInventoryController.cs`
- **Dependências:** `MolimoInventorySlotView[]`, `MolimoItemInspectorView`, `MolimoConfirmationModal`, `MolimoTooltipController`.
- **Responsabilidade:** Gere `InventoryEntry` em memória, filtra por `ItemCategory`, controla seleção e dispara `OnItemEquipRequested` e `OnItemConsumed`.

### `MolimoInventorySlotView.cs`
- **Responsabilidade:** Renderiza cada célula do inventário (`Comum`, `Nobre`, `Sagrado`), contador de quantidade e eventos de hover para o tooltip.

### `MolimoItemInspectorView.cs`
- **Responsabilidade:** Mostra o pedestal ampliado do item selecionado, metadados, tabela dinâmica de atributos e botões contextuais (`Equipar` / `Usar Item`, `Detalhes`, `Descartar`).

---

## Scripts/Equipment

### `IKimStatsProvider.cs`
- **Responsabilidade:** Interface C# limpa (`GetBaseStats()`, `ApplyEquipmentModifiers(GuardianStatSnapshot)`) para ligação futura aos atributos reais de Kim.

### `MolimoEquipmentController.cs`
- **Dependências:** `MolimoEquipmentSlotView[]`, `MolimoInventoryController` (opcional para troca rápida).
- **Responsabilidade:** Gere os 8 encaixes (`Diadema`, `Peitoral`, `Manto`, `Grevas`, `Arma Principal`, `Escudo Ancestral`, `Amuleto`, `Anel`), calcula somatórios (`Ataque`, `Defesa`, `Ressonância`, `Agilidade`) e compara alternativas da mochila.

### `MolimoEquipmentSlotView.cs`
- **Responsabilidade:** Encaixe clicável do diagrama simbólico da guardiã.

---

## Scripts/Shop

### `MolimoShopController.cs`
- **Dependências:** `MolimoUIManager`, `MolimoInventoryController`, `MolimoConfirmationModal`, `MolimoShopRowView`.
- **Responsabilidade:** Alterna entre `Comprar` e `Vender`, valida saldo e espaço na mochila, exibe mensagens de sucesso/erro e invoca o modal de confirmação antes de debitar ou creditar Aurum.

### `MolimoShopRowView.cs`
- **Responsabilidade:** Linha clicável do catálogo do mercador com destaque de preço insuficiente em vermelho terracota (`CriticalAlert`).

---

## Scripts/Utilities

### `VeinsPatternController.cs` (`[ExecuteAlways]`, requer `RawImage`)
- **Campos configuráveis:** `veinsTexture`, `veinsTint`, `opacity` (`0.03–0.20`), `patternScale`, `enableTiling`, `tileOffset`, `patternActive`, `forceBehindSiblings`, `useCanvasSortingOrder`, `sortingOrderOffset`.
- **Responsabilidade:** Calcula automaticamente `uvRect` com base nas dimensões do `RectTransform` para manter o padrão nítido e sem esticamento em qualquer tamanho de painel.

### `PixelButtonVisuals.cs`
- **Responsabilidade:** Aplica deslocamento vertical de 4 unidades (`2px` em escala `2x`) ao pressionar botões uGUI.

### `MolimoTooltipController.cs`
- **Responsabilidade:** Posiciona e limita a janela de tooltip dentro da área visível do Canvas.

### `MolimoConfirmationModal.cs`
- **Responsabilidade:** Modal reutilizável com ícone, mensagem dinâmica e callbacks `onConfirm` / `onCancel`.

### `MolimoDemoControls.cs`
- **Responsabilidade:** Liga os botões da barra superior na cena `Molimo_UI_Demo` (incluindo os 5 estados do HUD, `+1 Inimigo` e `Usar Esp.`) sem acoplar o UI Kit a lógica fictícia do jogo.

---

## Scripts/MainMenu

### `MolimoMainMenuController.cs`
- **Responsabilidade:** Gere as 5 opções oficiais do Menu Principal (`NEW GAME`, `CONTINUE`, `SETTINGS`, `CREDITS`, `QUIT GAME`), controla `SetSaveAvailable(bool)` para ativar/desativar `CONTINUE` e coordena os submenus.

### `MolimoSettingsPanel.cs`
- **Responsabilidade:** Submenu de configurações essenciais (`VIDEO`: Resolução, Fullscreen/Windowed, VSync; `AUDIO`: Master, Music, SFX; `GAMEPLAY`: Language) com botões `APPLY` e `BACK`.

### `MolimoCreditsPanel.cs`
- **Responsabilidade:** Submenu de créditos com campos editáveis no Inspector (`Game Title`, `Game Developer`, `Programming`, `Art Direction`, `Music & Sound`, `Special Thanks`) e botão `BACK`.

### `MolimoQuitConfirmModal.cs`
- **Responsabilidade:** Janela de confirmação `"Are you sure you want to quit?"` com `YES` (`Application.Quit()`) e `NO`.

---

## Scripts/LoadingScreen

### `MolimoLoadingScreenController.cs`
- **Responsabilidade:** Controla a barra segmentada de carregamento (`0%–100%`), a animação subtil do texto `LOADING...`, o estado discreto de conclusão a `100%` e a área configurável de Gameplay Tip (`SetProgress`, `SetTipText`, `SetTipVisible`), preparado para futura ligação a `SceneManager.LoadSceneAsync`.

---

## Scripts/WorldMap

### `MolimoWorldMapModels.cs`
- **Responsabilidade:** Define as enumerações `ExplorationState` (`Explored`, `Discovered`, `Unknown`), `MapMarkerType` (`KimCurrentPosition`, `MainObjective`, `PointOfInterest`, `ImportantArea`, `LockedRegion`), `CompassDirection` (`North`, `South`, `East`, `West`) e os modelos serializáveis `MapRegionData` e `MapMarkerData`.

### `MolimoWorldMapController.cs`
- **Responsabilidade:** Gere a navegação direcional obrigatória (`PanNorth`, `PanSouth`, `PanEast`, `PanWest`) com desativação automática nos limites da área navegável e suporte de teclado (`Setas` / `WASD` exclusivo para o mapa), reposiciona o marcador de Kim independentemente da arte (`SetKimNormalizedPosition`) e permite substituir a ilustração final via `SetCartographyArtwork(Sprite)`.

### `MolimoWorldMapInfoPanel.cs`
- **Responsabilidade:** Atualiza o painel informativo compacto (nome da região, estado de exploração com texto e cor, descrição curta e ícone), ocultando automaticamente dados não descobertos no estado `Unknown`.

### `MolimoWorldMapLegendView.cs`
- **Responsabilidade:** Controla a visibilidade e os itens configuráveis da Legenda (`Map Legend`) do mapa.

---

## Scripts/Transitions

### `MolimoTransitionEnums.cs`
- **Responsabilidade:** Define `TransitionPhase` (`IdleOpen`, `Closing`, `ClosedHold`, `Opening`), `TransitionPropagationDirection` e a classe configurável `MolimoTransitionSettings` (duração, velocidade, escala, opacidade, contraste, cor dourada, fundo e direção).

### `MolimoTransitionCanvasController.cs`
- **Responsabilidade:** Controla o Canvas overlay independente de tela inteira (`Sorting Order = 32000`), reutilizando `veins_kingdom_tile.png` para executar `CloseTransition`, manter o estado `ClosedHold` até a próxima cena estar pronta e executar `OpenTransition` de forma inversa, sem esticar em `1920×1080`, `2560×1080` e `3440×1440`.
