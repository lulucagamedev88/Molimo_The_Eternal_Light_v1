# LOADING_SCREEN_INTEGRATION — Guia de Integração em Unity 6.5 (`MolimoByLulucaGameDev`)

Este documento descreve como montar a **Loading Screen** oficial de **MOLIMO — A Luz Eterna** em **Unity 6.5 (uGUI + TextMeshPro)** reutilizando o sistema visual do UI Kit.

> **Nota de transparência:** Os sprites PNG individuais, metadados de 9-slice, o script `MolimoLoadingScreenController.cs` e o protótipo Web interativo foram preparados fora do Unity Editor. A montagem dos prefabs e a ligação ao `SceneManager.LoadSceneAsync` devem ser feitas no Unity Editor.

---

## 1. Organização dos Ficheiros Exportados

```text
Assets/MolimoByLulucaGameDev/
├── Art/UI/
│   ├── Veins/veins_kingdom_tile.png              (Fundo escuro em Obsidiana + Veias)
│   ├── MainMenu/menu_logo_crest.png              (Reutilizado no cabeçalho)
│   ├── MainMenu/menu_title_divider.png           (Reutilizado abaixo do título)
│   └── LoadingScreen/
│       ├── loading_bar_frame.png                 (48×14 · Sliced 8,4,8,4)
│       ├── loading_bar_fill_champagne.png        (8×6  · Sliced 2,2,2,2)
│       ├── loading_bar_segment_bg.png            (8×6  · Sliced 2,2,2,2)
│       └── loading_tip_bg.png                    (32×18 · Sliced 6,4,6,4)
└── Scripts/LoadingScreen/
    └── MolimoLoadingScreenController.cs
```

---

## 2. Montagem & Responsividade (`16:9` e `21:9`)

1. **Canvas:** `Scale With Screen Size` (`1920 × 1080`, Match `0.5`, `Reference PPU = 64`).
2. **Background:** Base sólida em Obsidiana (`#110F0D`) + `RawImage` full-stretch com `veins_kingdom_tile.png` via `VeinsPatternController` (`opacity = 0.09`, `enableTiling = true`). Para movimento subtil opcional, anime lentamente `tileOffset` sem esticar os UV nem adicionar brilho neon.
3. **Logótipo (Zona Superior/Central):** Reutilize `menu_logo_crest.png` (`Preserve Aspect`), `MOLIMO` / `A LUZ ETERNA` e `menu_title_divider.png`.
4. **Barra de Carregamento:** `Image (Sliced)` com `loading_bar_frame.png` (largura `620 px`, altura `28 px`), contendo um `HorizontalLayoutGroup` de 20 segmentos (`loading_bar_fill_champagne.png` / `loading_bar_segment_bg.png`), `LOADING...` à esquerda e `0%–100%` (`tabular-nums`) à direita.
5. **Gameplay Tip (Opcional):** `Image (Sliced)` com `loading_tip_bg.png` na margem segura inferior, controlado por `SetTipText(string)` e `SetTipVisible(bool)`.
6. **Ligação futura ao carregamento assíncrono:** Atualize `SetProgress(Mathf.Clamp01(asyncOp.progress / 0.9f))` durante a corrotina de `SceneManager.LoadSceneAsync`.
