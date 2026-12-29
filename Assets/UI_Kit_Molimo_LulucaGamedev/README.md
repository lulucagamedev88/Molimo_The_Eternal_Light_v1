# UI_Kit_Molimo_LulucaGamedev (Unity 6.5)

Pacote oficial e exclusivo da **nova versão atualizada (v2)** do UI Kit de **MOLIMO — A Luz Eterna** (`MolimoByLulucaGameDev`).

**Não contém ficheiros de versões antigas.** As antigas cenas `GameplayUI.unity` e `UITest.unity` (que tinham o HUD antigo), os botões `btn_minimal_*` e o retrato duplicado foram totalmente removidos.

## Conteúdo Exato do Pacote
- **106 sprites PNG** (crisp RGBA, incluindo os novos botões Sci-Fi e barras do HUD compacto)
- **11 clips `.anim` + 2 Animator Controllers**
- **71 scripts C#** (namespace `MolimoByLulucaGameDev` / `.Editor`)
- **15 prefabs** (todos os botões já ligados ao novo visual Sci-Fi via GUID)
- **3 cenas** (`MainMenu.unity`, `PlayerRegistration.unity`, `Cutscene.unity`)
- **3 WAVs oficiais** (`UI_Select.wav`, `UI_Enter.wav`, `UI_Exit.wav`)
- **282 ficheiros `.meta`** (282 GUIDs únicos, 0 duplicados)

## O que inclui este upgrade
1. **HUD Compacto (236×58 px · Top-Left):**
   - Apenas **Retrato (44×44 px)**, **Barra de Vida Rubi**, **Stamina** e **XP + Nível (`NV.X`)**.
   - Removidos: *Estado*, *Espada / Égide / Seiva*, *Luz da Guardiã* e *Região / Aurum*.
   - **Diálogo** começa **oculto** (`ShowDialogue()` / `HideDialogue()` sob demanda).
2. **Animação de Esgotamento da Barra de Vida (`MolimoHealthDrainBar.cs` + `HUD_HealthBar_Drain.anim`):**
   - Queda frontal rubi em **150ms** (ease-out cúbico).
   - Flash curto de impacto (**120ms**).
   - Rasto escuro (`#4A1212`) mantém posição durante **360ms** e drena suavemente ao longo de **500ms** (ease-out).
   - Pulso crítico discreto quando vida ≤ 25%.
3. **Botões Sci-Fi Uniformizados (`MolimoSciFiButtonAnimator.cs` + `Art/Buttons/btn_scifi_*.png`):**
   - Recorte retangular assimétrico oficial (idêntico a **"Validar Pacote"**): **superior esquerdo e inferior direito cortados (9px); superior direito e inferior esquerdo retos**.
   - Varrimento luminoso diagonal (**420ms**), scanline sutil, barra vertical de lock à esquerda e deslocamento horizontal suave do texto (`+6px`) ao selecionar/passar o rato, retraindo de forma limpa ao deselecionar.
4. **Marca de água discreta (`MolimoWatermark.cs`):**
   - **"Luluca GameDev 2027"** no canto inferior direito do Menu Principal (alinhada à direita, opacidade discreta).
5. **Áudio Consolidado (`Audio/`):**
   - Apenas os 3 WAVs oficiais: `UI_Select.wav`, `UI_Enter.wav` e `UI_Exit.wav`. Zero áudio em transições *The Veins*.

## Instalação no Unity 6.5
1. Extraia a pasta **`UI_Kit_Molimo_LulucaGamedev`** para **`Assets/UI_Kit_Molimo_LulucaGamedev/`** no seu projeto Unity 6.5.
2. Preserve todos os ficheiros `.meta` para manter referências e GUIDs.
3. Certifique-se de que **Input System** (`UnityEngine.InputSystem`) e **TextMeshPro** estão instalados (*Active Input Handling = Input System Package (New)*).
4. No menu superior do Unity Editor execute:
   - `Molimo > UI Kit v2 > 1. Aplicar Importação Crisp nos Sprites`
   - `Molimo > UI Kit v2 > 2. Gerar Prefab do HUD Compacto`
   - `Molimo > UI Kit v2 > 3. Validar GUIDs & Integridade`
