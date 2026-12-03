# TROUBLESHOOTING — Resolução de Problemas (`MOLIMO_UI_SoundKit`)

### 1. Os sons não tocam no Unity Editor
- Confirme que existe uma instância ativa do prefab `UIAudioManager` na cena e que o campo `Audio Library` aponta para `UIAudioLibrary.asset`.
- Verifique se o `AudioListener` da câmara principal está ativo e se `AudioSettings.UiAudioEnabled` está `true`.

### 2. O som de `UI_Button_Hover` repete demasiado rápido ao mover o rato
- Ajuste `hoverMinIntervalSeconds` no `UIAudioManager` (padrão `0.065s`; pode subir para `0.09s` em grelhas densas).

### 3. Os sliders de Settings não alteram o volume da UI
- Confirme que os parâmetros **Volume** dos grupos **Master** e **UI** no `Molimo_AudioMixer` foram expostos para script exatamente com os nomes `MasterVolume` e `UIVolume`.

### 4. Cortes ou latência na primeira reprodução de um clique
- Selecione os WAVs em `Audio/Buttons/`, `Audio/Navigation/` e `Audio/Inventory/` e confirme que `Load Type` está em **Decompress On Load** (ou execute `Molimo > Audio > 1. Configurar Importação dos 46 WAVs`).
