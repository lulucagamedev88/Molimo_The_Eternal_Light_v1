# AUDIO_REFERENCE — Especificações Técnicas & Arquitetura C#

## 1. Formato dos Ficheiros WAV Exportados

- **Sample Rate:** `48,000 Hz` (`48 kHz`)
- **Profundidade de Bits:** `24-bit PCM` (sem compressão)
- **Canais:** Mono para toques pontuais (`Hover`, `Click`, `Select`, `Map_Move`, alertas curtos); Estéreo para aberturas, confirmações e transições atmosféricas (`Menu_Open`, `Special_Ready`, `TransitionCanvas`, etc.)
- **Normalização & Segurança:** Pico máximo calibrado a `-1.8 dBFS` (`~0.80`), fade-in de `3 ms` e fade-out de `8 ms` para garantir zero clipping e zero cliques digitais.

---

## 2. Arquitetura de Scripts (`MolimoByLulucaGameDev`)

- `UIAudioEnums.cs` — Define `UIAudioCategory` (10 categorias) e `UISoundId` (46 identificadores oficiais).
- `UIAudioLibrary.cs` — `ScriptableObject` com dicionário indexado por `UISoundId`, volumes individuais, variação subtil de pitch (`pitchVariance`), `cooldownSeconds` e `maxSimultaneousVoices`.
- `UIAudioManager.cs` — Singleton persistente com pool de 8 `AudioSource`, prevenção dedicada de spam em `UI_Button_Hover` (`0.065s`) e saída encaminhada para `AudioMixerGroup` (`UI`).
- `UIAudioSettings.cs` — Controlo de volume geral e volume de efeitos UI em `PlayerPrefs` com conversão logarítmica para decibéis no `AudioMixer`.
- `UIAudioButtonBinder.cs` — Componente `IPointerEnterHandler` / `IPointerClickHandler` / `ISelectHandler` para ligação direta em botões uGUI.
- `MolimoAudioSetupWindow.cs` — Ferramenta de Editor (`Molimo > Audio`) para automatizar definições de importação, criação de `UIAudioLibrary.asset` e geração de `UIAudioManager.prefab`.
