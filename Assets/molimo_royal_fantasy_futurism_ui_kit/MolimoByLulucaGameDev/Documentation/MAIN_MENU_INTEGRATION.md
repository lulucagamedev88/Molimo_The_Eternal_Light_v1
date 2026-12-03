# MAIN_MENU_INTEGRATION — Guia de Integração em Unity 6.5 (`MolimoByLulucaGameDev`)

Este documento descreve como montar o **Main Menu** oficial de **MOLIMO — A Luz Eterna** em **Unity 6.5 (uGUI + TextMeshPro)** usando os recursos gráficos PNG e os scripts C# fornecidos.

> **Nota de transparência:** Os sprites PNG individuais, metadados de 9-slice, scripts C# e protótipo Web interativo foram gerados e validados fora do Unity Editor. Os prefabs e a cena final do Main Menu devem ser montados diretamente no Unity Editor conforme os passos abaixo.

---

## 1. Organização dos Ficheiros Exportados

```text
Assets/MolimoByLulucaGameDev/
├── Art/UI/
│   ├── Veins/veins_kingdom_tile.png       (Fundo repetível Repeat em Obsidiana/Basalto)
│   └── MainMenu/
│       ├── menu_logo_crest.png            (48×32 · Simple, PPU 16)
│       ├── menu_title_divider.png         (96×10 · Sliced 24,0,24,0)
│       ├── menu_btn_normal.png            (48×18 · Sliced 6,4,6,4)
│       ├── menu_btn_hover.png             (48×18 · Sliced 6,4,6,4)
│       ├── menu_btn_pressed.png           (48×18 · Sliced 6,4,6,4)
│       ├── menu_btn_disabled.png          (48×18 · Sliced 6,4,6,4)
│       ├── menu_panel_bg.png              (40×40 · Sliced 10,10,10,10)
│       ├── menu_slider_track.png          (24×8  · Sliced 3,2,3,2)
│       ├── menu_slider_fill.png           (8×6   · Sliced 2,2,2,2)
│       ├── menu_toggle_off.png            (14×14 · Sliced 3,3,3,3)
│       └── menu_toggle_on.png             (14×14 · Sliced 3,3,3,3)
└── Scripts/MainMenu/
    ├── MolimoMainMenuController.cs
    ├── MolimoSettingsPanel.cs
    ├── MolimoCreditsPanel.cs
    └── MolimoQuitConfirmModal.cs
```

---

## 2. Configuração de Canvas & Responsividade (`16:9` e `21:9`)

1. Crie um `Canvas` (`Screen Space - Overlay`) com `Canvas Scaler`:
   - `UI Scale Mode`: **Scale With Screen Size**
   - `Reference Resolution`: `1920 × 1080`
   - `Screen Match Mode`: **Match Width Or Height** (`Match = 0.5`)
   - `Reference Pixels Per Unit`: `64` (escala `4×` nítida para sprites a `16 PPU`).
2. **Background:** Adicione um painel base em Obsidiana/Basalto (`#110F0D` / `#14110E`) com um `RawImage` full-stretch utilizando `veins_kingdom_tile.png` via `VeinsPatternController` (`opacity = 0.09–0.10`, `enableTiling = true`) para que o padrão *As Veias do Reino* se repita à escala pixel art exata em `1920×1080`, `2560×1080` e `3440×1440` sem esticar. Adicione uma vinheta escura subtil atrás da coluna central para preservar a legibilidade.
3. **Área Segura do Menu:** Crie um `RectTransform` centralizado com largura máxima de `960–1100 px` e margens mínimas de `48 px` em todos os lados. O logótipo (**MOLIMO — A LUZ ETERNA**) deve ter `Preserve Aspect` ativado para nunca esticar em `21:9`.

---

## 3. Hierarquia Recomendada (uGUI + TextMeshPro)

1. **`MainMenu_Root`** (`MolimoMainMenuController`)
   - `LogoLockup`: `menu_logo_crest.png` (`192×128`), `MOLIMO` (TMP `Pixelify Sans`, Marfim `#F4EFE4`), `A LUZ ETERNA` (Ouro Champanhe `#E8CD8A`) e `menu_title_divider.png`.
   - `MainButtonsContainer` (`VerticalLayoutGroup`, espaçamento `12 px`):
     - `Btn_NewGame` (`NEW GAME`)
     - `Btn_Continue` (`CONTINUE` — controlado por `SetSaveAvailable(bool)`)
     - `Btn_Settings` (`SETTINGS`)
     - `Btn_Credits` (`CREDITS`)
     - `Btn_QuitGame` (`QUIT GAME`)
     - Configure `Transition: Sprite Swap` nos 5 botões usando `menu_btn_normal / hover / pressed / disabled`.
2. **`SettingsPanel`** (`MolimoSettingsPanel`, fundo `menu_panel_bg.png` + `VeinsPatternController` a `7%` de opacidade):
   - Secção **VIDEO**: `TMP_Dropdown` Resolução, `Toggle` Fullscreen/Windowed, `Toggle` VSync.
   - Secção **AUDIO**: `Slider` Master, Music e SFX com `menu_slider_track.png` e `menu_slider_fill.png`.
   - Secção **GAMEPLAY**: `TMP_Dropdown` Language.
   - Rodapé: botões `APPLY` e `BACK`.
3. **`CreditsPanel`** (`MolimoCreditsPanel`, fundo `menu_panel_bg.png` + `VeinsPatternController` a `7%` de opacidade):
   - Campos ligados no Inspector: `Game Title`, `Game Developer` (`Luluca GameDev`), `Programming`, `Art Direction`, `Music & Sound`, `Special Thanks` + botão `BACK`.
4. **`QuitConfirmModal`** (`MolimoQuitConfirmModal`, overlay escuro + `menu_panel_bg.png`):
   - Texto `"Are you sure you want to quit?"` e botões `YES` / `NO`.
