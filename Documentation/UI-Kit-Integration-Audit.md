# Molimo UI Kit — Integration Audit

## Scope
Prepare the UI Kit repository for a controlled integration into the Unity 6.5 game project. This branch is isolated from `main`.

## Repositories inspected
- Game: `lulucagamedev88/Molimo_The_Eternal_Light_v1`
- UI Kit: `lulucagamedev88/UI-Kit`

## Confirmed project constraints
- Game project targets Unity `6.5.0f1`.
- Game package manifest already includes Input System `1.19.0`, TextMeshPro `1.3.0`, and UGUI `2.5.0`.
- Existing HUD controller: `Assets/Molimo/Scripts/UI/HUD/PlayerStatsHUDController.cs`.
- Existing HUD subscribes to the real `PlayerHealth` events for health, stamina and heal reserve, and reads `MolimoHealthContainer`.
- Preserve existing health/stamina/combat/gameplay systems; the kit must be an adapter/presentation layer, not a replacement.

## Integration hazards found in the UI Kit
1. `MolimoGameFlowBuilder.RootPath` is `Assets/MOLIMO/UI`; the game convention is `Assets/Molimo`. Normalize to `Assets/Molimo/UI` before using any builder or validator.
2. `BuildAllScenesAndRegisterBuildProfiles()` rebuilds five scenes and replaces the build-scene list with MainMenu, PlayerRegistration, Cutscene, GameplayUI and UITest. Do not run this method in the game project.
3. `BuildAllFlowPrefabs()` reconstructs shared prefabs. Do not run wholesale until its output paths and references have been reviewed.
4. The generated session manager assigns `GameplayUI` as both gameplay scene and first level scene. This is a demo flow and must be connected to the actual Molimo level flow before use.
5. HUD demonstration code contains simulated values/states. Replace the demo data source with a bridge to the game's actual PlayerHealth/MolimoHealthContainer events.
6. Kit scripts use Unity Input System namespaces; the game's manifest already includes the package. Still validate active input handling and avoid introducing duplicate input managers/actions.

## Safe integration strategy
- Import the kit under `Assets/Molimo/UI`, preserving its asset GUIDs and accompanying `.meta` files.
- Keep kit demo scenes isolated and out of the game's Build Profiles.
- Keep the current gameplay scenes and scene registration intact.
- Add an explicit runtime adapter from real game stats to the new HUD. No hard-coded demo values in production.
- Integrate menu/cutscene/session components only after mapping them to the existing scene flow.
- Validate all serialized asset references, GUIDs, script compilation and runtime behaviour in Unity 6.5 before merging.

## Validation status
This document records a repository/API audit only. Unity Editor compilation, scene loading, input testing and runtime validation have not been run in this environment. The branch is not yet a completed UI Kit integration and must not be merged as if it were.
