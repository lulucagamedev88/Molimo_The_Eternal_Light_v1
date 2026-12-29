# TRANSITION_CANVAS_INTEGRATION — Unity 6.5 (`MolimoByLulucaGameDev`)

## Separação Estrita de Transições (Ambas Silenciosas)

1. **`UITransitionController.cs`** (`Scripts/Transitions/UITransitionController.cs`):
   - Executa **Fade Out / Fade In rápido** (`0.15s–0.20s`).
   - Utilizado exclusivamente para abertura/fecho de UI, Main Menu → Save Slots, Settings, Credits, Pause e modais.
   - **Zero áudio** durante transições.
2. **`LevelTransitionController.cs`** & **`MolimoTransitionCanvasController.cs`**:
   - Reutiliza exclusivamente `Art/Veins/veins_kingdom_tile.png` (*As Veias do Reino*).
   - Utilizado **exclusivamente** para carregamento e mudança de níveis de gameplay (`Cutscene` → `Gameplay` / troca de nível).
   - **Zero áudio** durante transições.
