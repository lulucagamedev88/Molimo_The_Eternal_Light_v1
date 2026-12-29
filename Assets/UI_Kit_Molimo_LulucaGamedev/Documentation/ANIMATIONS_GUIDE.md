# Guia de Animações — UI_Kit_Molimo_LulucaGamedev

| Animação | Ficheiro | Duração | Comportamento |
| --- | --- | --- | --- |
| Esgotamento da Vida | `HUD_HealthBar_Drain.anim` + `MolimoHealthDrainBar.cs` | 150ms + 360ms hold + 500ms drain | Frente cai em 150ms com flash de impacto (120ms); rasto `#4A1212` aguarda 360ms e esgota com ease-out cúbico |
| Pulso Crítico Vida | `HUD_HealthBar_CriticalPulse.anim` | 1.2s loop | Pulso discreto na moldura e barra quando Vida <= 25% |
| Recuperação Stamina | `HUD_StaminaBar_Recover.anim` + `MolimoStaminaBar.cs` | 650ms tick | Brilho sutil e preenchimento progressivo |
| Subida de Nível XP | `HUD_XPBar_LevelUp.anim` + `MolimoXPBar.cs` | 550ms | Flash dourado ao completar a barra de XP |
| Botão Sci-Fi Select | `UI_Button_SciFi_Select.anim` + `MolimoSciFiButtonAnimator.cs` | 420ms sweep / 200ms rail | Varrimento diagonal, scanline fade-in, lock rail à esquerda, nudge `+6px` e chevron |
| Botão Sci-Fi Deselect | `UI_Button_SciFi_Deselect.anim` | 180ms | Retração limpa do lock rail, scanline e texto |
| Botão Sci-Fi Press | `UI_Button_SciFi_Press.anim` | 120ms | Micro-press vertical (-1.5px) |
| Diálogo Sob Demanda | `UI_Dialogue_FadeToggle.anim` | 220ms | Oculto por padrão; fade+slide apenas quando chamado |
