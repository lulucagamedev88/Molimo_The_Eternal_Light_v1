# AUDIO_MAPPING — Mapeamento Completo dos 46 Efeitos Sonoros

| Ficheiro WAV | Categoria | Componente UI | Evento de Disparo | Volume Rec. | Observações de Utilização |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `UI_Button_Hover.wav` | Buttons | Botões gerais e slots | `OnPointerEnter` | `0.55` | Curto (70ms); protegido por `hoverMinIntervalSeconds = 0.065s` |
| `UI_Button_Click.wav` | Buttons | Botões gerais | `OnClick` | `0.85` | Clique definido em bronze e pedra |
| `UI_Button_Selected.wav` | Buttons | Navegação por teclado/gamepad | `OnSelect` | `0.70` | Confirmação discreta de foco |
| `UI_Button_Disabled.wav` | Buttons | Botões bloqueados (ex.: `CONTINUE`) | Clique em botão desativado | `0.75` | Impacto seco em basalto sem agudos |
| `UI_Back.wav` | Navigation | Botão Voltar / `ESC` | Regressar ao ecrã anterior | `0.80` | Descida tonal suave |
| `UI_Confirm.wav` | Navigation | Modais / Aplicar Settings | Confirmação de ação importante | `0.85` | Acorde dourado ascendente |
| `UI_Cancel.wav` | Navigation | Modais de confirmação | Cancelar ação | `0.75` | Fecho discreto em madeira/pedra |
| `UI_Menu_Open.wav` | Menus | Main Menu / Pause Menu | Abertura do menu | `0.85` | Ressonância ancestral ampla |
| `UI_Menu_Close.wav` | Menus | Main Menu / Pause Menu | Fecho do menu | `0.80` | Retração suave de pedra e bronze |
| `UI_Tab_Switch.wav` | Menus | Abas de filtro e submenus | Mudança de aba ativa | `0.70` | Deslize rápido e limpo |
| `UI_Panel_Open.wav` | Menus | Painéis secundários | Abertura de painel | `0.78` | Semelhante a `Menu_Open`, mais curto |
| `UI_Panel_Close.wav` | Menus | Painéis secundários | Fecho de painel | `0.75` | Fecho curto e contido |
| `UI_Notification.wav` | Menus | Banner de notificação UI | Exibição de aviso | `0.80` | Sinos cristalinos identificáveis sem intrusão |
| `UI_Health_Low.wav` | HUD | Barra de Vida (Rubi Escuro) | Entrada em estado Crítico (`<= 25%`) | `0.65` | Disparar apenas na transição de estado, nunca em loop contínuo |
| `UI_Health_Restored.wav` | HUD | Barra de Vida / Elixir | Recuperação significativa de vida | `0.75` | Harmónico orgânico cálido |
| `UI_Stamina_Low.wav` | HUD | Barra de Stamina | Entrada em `StaminaBaixa` | `0.60` | Pulso seco discreto (disparo único) |
| `UI_Stamina_Restored.wav` | HUD | Barra de Stamina | Recuperação total de stamina | `0.65` | Brilho leve em verde-oliva/bronze |
| `UI_Special_Charge_Increment.wav` | HUD | Barra Especial (Champanhe) | Incremento por derrota confirmada | `0.75` | Sobe 1 por inimigo derrotado |
| `UI_Special_Ready.wav` | HUD | Barra Especial (`DISPONÍVEL`) | Carga atinge 100% | `0.85` | Acorde real ressonante |
| `UI_Inventory_Open.wav` | Inventory | Painel do Inventário | Abrir mochila | `0.82` | Câmara de pedra e metal |
| `UI_Inventory_Close.wav` | Inventory | Painel do Inventário | Fechar mochila | `0.78` | Encerramento sólido |
| `UI_Item_Select.wav` | Inventory | Células da grelha | Selecionar slot com item | `0.72` | Toque curto de inspeção |
| `UI_Item_Pickup.wav` | Inventory | Entrada de item na mochila | Recolha / adição de item | `0.80` | Duas notas claras de marfim/ouro |
| `UI_Item_Use.wav` | Inventory | Botão `Usar Item` | Consumo de consumível | `0.82` | Ressonância orgânica dourada |
| `UI_Item_Reject.wav` | Inventory | Ações inválidas de mochila | Inventário cheio ou item inválido | `0.75` | Duplo toque abafado em basalto |
| `UI_Item_Equip.wav` | Equipment | Botão `Equipar` / Encaixe | Equipar arma, escudo ou armadura | `0.85` | Encaixe firme em bronze e pedra |
| `UI_Item_Unequip.wav` | Equipment | Encaixe de equipamento | Desequipar peça | `0.78` | Desencaixe metálico suave |
| `UI_Equipment_Change.wav` | Equipment | Painel de Equipamento | Alteração confirmada de atributos | `0.80` | Ressonância de armadura cerimonial |
| `UI_Shop_Open.wav` | Shop | Balcão da Loja | Abrir ecrã de comércio | `0.82` | Madeira, sino quente de bronze |
| `UI_Shop_Close.wav` | Shop | Balcão da Loja | Fechar loja | `0.78` | Fecho de balcão |
| `UI_Purchase.wav` | Shop | Confirmação de Compra | Compra concluída com Aurum | `0.85` | Toque metálico de moedas Aurum + confirmação |
| `UI_Purchase_Failed.wav` | Shop | Loja | Saldo insuficiente ou sem espaço | `0.75` | Som grave de recusa |
| `UI_Sell.wav` | Shop | Confirmação de Venda | Venda de item concluída | `0.82` | Retorno metálico e resolução suave |
| `UI_Currency_Update.wav` | Shop / HUD | Contador de Aurum | Atualização numérica de saldo | `0.65` | Tique metálico curto |
| `UI_Map_Open.wav` | WorldMap | Ecrã World Map | Abrir artefacto cartográfico | `0.82` | Abertura solene de pergaminho/pedra |
| `UI_Map_Close.wav` | WorldMap | Ecrã World Map | Fechar mapa | `0.78` | Fecho contido |
| `UI_Map_Move.wav` | WorldMap | Rosa dos Ventos (N/S/E/O) | Pan direcional do mapa | `0.65` | Deslize tátil curto (não representa passos) |
| `UI_Map_Region_Select.wav` | WorldMap | Regiões do mapa | Selecionar região no mapa | `0.75` | Ressonância grave de pedra e bronze |
| `UI_Map_Marker_Select.wav` | WorldMap | Marcadores & Kim | Selecionar marcador | `0.75` | Sino cristalino preciso |
| `UI_Map_Objective_Update.wav` | WorldMap | Objetivo Principal | Atualização de objetivo no mapa | `0.85` | Farol sonoro solene |
| `UI_Loading_Start.wav` | LoadingScreen | Ecrã Loading Screen | Início do carregamento | `0.60` | Subtil; não compete com música |
| `UI_Loading_Complete.wav` | LoadingScreen | Ecrã Loading Screen | Progresso atinge 100% | `0.65` | Resolução suave antes da transição |
| `UI_Transition_Close_Start.wav` | TransitionCanvas | Cortina The Veins (Fechar) | Início de `CloseTransition` | `0.80` | Propagação orgânico-eletrónica das veias douradas (1.25s) |
| `UI_Transition_Close_Complete.wav` | TransitionCanvas | Cortina The Veins (Fechar) | Entrada em `ClosedHold` (100%) | `0.75` | Selo profundo de cobertura total |
| `UI_Transition_Open_Start.wav` | TransitionCanvas | Cortina The Veins (Abrir) | Início de `OpenTransition` | `0.78` | Retração inversa das veias revelando a cena (1.15s) |
| `UI_Transition_Open_Complete.wav` | TransitionCanvas | Cortina The Veins (Abrir) | Conclusão de `OpenTransition` | `0.70` | Dissipação cristalina leve |
