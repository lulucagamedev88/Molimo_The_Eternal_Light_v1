# TRANSITION_CANVAS_INTEGRATION — Guia de Integração em Unity 6.5 (`MolimoByLulucaGameDev`)

Este documento descreve o componente independente **Transition Canvas — The Veins**, responsável pelas transições visuais entre cenas, áreas, menus e ecrãs de carregamento de **MOLIMO — A Luz Eterna**.

> **Nota de transparência:** A demonstração interativa na aplicação é um protótipo Web funcional. Os scripts C# em `Scripts/Transitions/` estão estruturados para Unity 6.5 (uGUI), mas não foram compilados nem instanciados num projeto Unity Editor ativo.

---

## 1. Reutilização Exclusiva da Textura Aprovada

- **Sem nova textura:** este componente reutiliza integralmente `Art/UI/Veins/veins_kingdom_tile.png` (`320 × 200 px`, `Filter Mode: Point`, `Wrap Mode: Repeat`).
- Preserva exatamente as linhas, quadrados e retângulos interligados originais de *As Veias do Reino*, sobre fundo escuro em Obsidiana (`#110F0D`) ou Castanho Escuro.

---

## 2. Organização dos Ficheiros

```text
Assets/MolimoByLulucaGameDev/
├── Art/UI/Veins/
│   └── veins_kingdom_tile.png                 (Reutilizado — zero texturas duplicadas)
└── Scripts/Transitions/
    ├── MolimoTransitionEnums.cs               (Fases, direções e parâmetros configuráveis)
    └── MolimoTransitionCanvasController.cs    (Overlay de ecrã inteiro acima de toda a UI)
```

---

## 3. Montagem em Unity 6.5

1. Crie um GameObject raiz dedicado `Molimo_Transition_Canvas` com `Canvas` (`Screen Space - Overlay`, `Sorting Order = 32000`) e `CanvasScaler` (`Scale With Screen Size`, `1920 × 1080`, Match `0.5`).
2. Adicione três camadas filhas full-stretch (`Anchor 0..1`):
   - `DarkCurtain` (`Image`, cor configurável em Obsidiana `#110F0D` / Castanho Escuro)
   - `Veins_Primary` (`RawImage`, `veins_kingdom_tile.png`, `raycastTarget = false`)
   - `Veins_SecondaryDensity` (`RawImage`, `veins_kingdom_tile.png` com deslocamento UV para densificação progressiva)
3. Associe `MolimoTransitionCanvasController` e execute por código antes e depois da mudança de cena:
   ```csharp
   transitionController.PlayFullTransition(() => LoadTargetSceneAsync("NomeDaCena"));
   ```
4. A transição permanece no estado `ClosedHold` (cobertura total a 100%) até a corrotina de preparação concluir, garantindo que a próxima cena nunca é revelada antes de estar pronta.
5. **Resoluções (`1920×1080`, `2560×1080`, `3440×1440`):** `UpdateUvTiling()` recalcula o `uvRect` proporcionalmente à largura do ecrã para manter a pixel art nítida e sem esticamento em `16:9` e `21:9`.
