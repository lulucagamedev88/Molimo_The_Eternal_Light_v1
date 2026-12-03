# MOLIMO — A Luz Eterna · Official UI Sound Kit (`Unity 6.5`)

Biblioteca sonora oficial do UI Kit de **MOLIMO — A Luz Eterna** (`MolimoByLulucaGameDev`), concebida dentro da estética **Royal Fantasy Futurism**: ressonâncias douradas subtis, impactos acústicos de madeira e pedra, sinos cristalinos graves e pulsos eletrónicos orgânicos.

---

## Conteúdo Efetivamente Entregue

- **46 Ficheiros de Áudio WAV Reais** (`48 kHz`, `24-bit PCM`, normalizados sem clipping e sem silêncio excessivo):
  - `Audio/Buttons/` (4 WAVs)
  - `Audio/Navigation/` (3 WAVs)
  - `Audio/Menus/` (6 WAVs)
  - `Audio/HUD/` (6 WAVs)
  - `Audio/Inventory/` (6 WAVs)
  - `Audio/Equipment/` (3 WAVs)
  - `Audio/Shop/` (6 WAVs)
  - `Audio/WorldMap/` (6 WAVs)
  - `Audio/LoadingScreen/` (2 WAVs)
  - `Audio/TransitionCanvas/` (4 WAVs)
- **Scripts C# Compiláveis (`namespace MolimoByLulucaGameDev`)**:
  - `Unity/Scripts/UIAudioEnums.cs`
  - `Unity/Scripts/UIAudioLibrary.cs`
  - `Unity/Scripts/UIAudioManager.cs`
  - `Unity/Scripts/UIAudioSettings.cs`
  - `Unity/Scripts/UIAudioButtonBinder.cs`
  - `Unity/Scripts/Editor/MolimoAudioSetupWindow.cs`
- **Documentação Técnica Completa (`Documentation/`)**:
  - `SETUP_GUIDE.md` (Guia passo a passo em 12 secções para Unity 6.5)
  - `AUDIO_MAPPING.md` (Tabela completa dos 46 efeitos)
  - `AUDIO_REFERENCE.md` (Especificações técnicas e API C#)
  - `TROUBLESHOOTING.md`

---

## Limitações Transparentes (Ambiente Fora do Unity Editor)

Porque este pacote foi produzido fora do Unity Editor:
- Os ficheiros binários nativos do Unity Editor (`*.mixer`, `UIAudioLibrary.asset` e `UIAudioManager.prefab`) **não são gerados fora da Unity** e não foram substituídos por ficheiros vazios.
- Em contrapartida, o script `Unity/Scripts/Editor/MolimoAudioSetupWindow.cs` cria automaticamente o `UIAudioLibrary.asset` povoado com os 46 WAVs e o prefab `UIAudioManager.prefab` em 1 clique dentro do menu `Molimo > Audio` da Unity 6.5, e `Unity/AudioMixer/README_AUDIOMIXER.md` orienta a criação dos 4 grupos (`Master`, `Music`, `SFX`, `UI`).
