# LOADING_SCREEN_INTEGRATION — Unity 6.5 (`MolimoByLulucaGameDev`)

- `LoadingScreenController.cs` + `MolimoLoadingScreenController.cs` (`Scripts/Loading/`).
- Utiliza `SceneManager.LoadSceneAsync` com `allowSceneActivation = false` até `progress >= 0.9f`, interpolando suavemente de `0%` a `100%` (20 segmentos em Ouro Champanhe `#E8CD8A` sobre Basalto).
- Exibe o nome do jogador e o nível de destino do Save Slot ativo.
- **Totalmente silencioso:** Zero sons ao iniciar, durante o progresso ou ao concluir o carregamento.
