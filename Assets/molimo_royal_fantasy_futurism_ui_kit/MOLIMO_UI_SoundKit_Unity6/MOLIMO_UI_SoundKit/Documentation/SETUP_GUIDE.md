# SETUP_GUIDE — Integração do UI Sound Kit no Unity 6.5 (`MolimoByLulucaGameDev`)

Guia oficial de instalação e configuração da biblioteca sonora da interface de **MOLIMO — A Luz Eterna** em **Unity 6.5**.

---

## 1. Como importar a pasta para um projeto Unity 6.5

1. Extraia o arquivo `MOLIMO_UI_SoundKit_Unity6.zip`.
2. Copie a pasta `MOLIMO_UI_SoundKit/` inteira para dentro do diretório `Assets/` do seu projeto Unity 6.5 (`Assets/MOLIMO_UI_SoundKit/`).
3. Aguarde a compilação automática dos scripts em `Assets/MOLIMO_UI_SoundKit/Unity/Scripts/`.

---

## 2. Onde colocar os ficheiros de áudio

Mantenha os 46 ficheiros `.wav` organizados nas 10 subpastas temáticas em `Assets/MOLIMO_UI_SoundKit/Audio/`:
- `Buttons/`, `Navigation/`, `Menus/`, `HUD/`, `Inventory/`, `Equipment/`, `Shop/`, `WorldMap/`, `LoadingScreen/` e `TransitionCanvas/`.

---

## 3. Configurações recomendadas de importação de áudio

Para manter a resposta instantânea na interface e evitar latência:
- **Efeitos curtos (`Buttons`, `Navigation`, `Menus`, `HUD`, `Inventory`, `Equipment`, `Shop`, `WorldMap`):**
  - `Load Type`: **Decompress On Load**
  - `Compression Format`: **PCM**
- **Efeitos atmosféricos mais longos (`TransitionCanvas` e `LoadingScreen`):**
  - `Load Type`: **Compressed In Memory**
  - `Compression Format`: **PCM** ou **Vorbis (Qualidade 100%)**
- Pode aplicar estas definições automaticamente a todos os 46 WAVs através do menu do Unity Editor:
  `Molimo > Audio > 1. Configurar Importação dos 46 WAVs`

---

## 4. Como criar e configurar o Audio Mixer

O binário `.mixer` deve ser criado diretamente no Unity Editor:
1. Clique com o botão direito em `Assets/MOLIMO_UI_SoundKit/Unity/AudioMixer/` → **Create > Audio Mixer** e nomeie `Molimo_AudioMixer`.
2. Abra a janela **Audio Mixer** e, abaixo de **Master**, crie os 3 subgrupos obrigatórios:
   - `Music`
   - `SFX`
   - `UI`
3. Selecione o grupo **Master**, clique com o botão direito em **Volume** no Inspector e escolha **Expose 'Volume (of Master)' to script** → renomeie o parâmetro exposto para `MasterVolume`.
4. Selecione o grupo **UI**, exponha **Volume** e renomeie o parâmetro para `UIVolume`.

---

## 5. Como configurar o `UIAudioManager`

1. Execute no menu superior da Unity: `Molimo > Audio > 3. Criar Prefab UIAudioManager`.
2. Abra `Assets/MOLIMO_UI_SoundKit/Unity/Prefabs/UIAudioManager.prefab`.
3. No componente `UIAudioManager`, atribua o grupo **UI** do `Molimo_AudioMixer` ao campo `Ui Mixer Group`.
4. No componente `UIAudioSettings`, atribua `Molimo_AudioMixer` ao campo `Target Mixer` (`MasterVolume` e `UIVolume`).
5. Coloque o prefab `UIAudioManager` na sua cena inicial (possui `DontDestroyOnLoad` ativo por omissão).

---

## 6. Como registar os efeitos na `UIAudioLibrary`

Execute no menu do Unity Editor:
`Molimo > Audio > 2. Criar UIAudioLibrary.asset e Povoar WAVs`

O script `MolimoAudioSetupWindow` localiza todos os 46 ficheiros `.wav`, mapeia cada nome ao respetivo `UISoundId`, define a categoria e o volume padrão e guarda em `Unity/ScriptableObjects/UIAudioLibrary.asset`.

---

## 7. Como associar cada som aos botões e componentes

Para qualquer `Button` ou `Selectable` uGUI sem escrever código adicional:
1. Selecione o botão no Hierarchy.
2. Adicione o componente `UIAudioButtonBinder` (`Add Component > MolimoByLulucaGameDev > UIAudioButtonBinder`).
3. Escolha os identificadores no Inspector (`Hover Sound`, `Click Sound`, `Disabled Sound`, `Selected Sound`).

---

## 8. Como reproduzir sons por código

Utilize `UIAudioManager.Instance?.Play(UISoundId)` a partir de qualquer controlador do UI Kit:

```csharp
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    public class ExemploIntegracaoAudioUI : MonoBehaviour
    {
        public void AoAbrirMapa()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Map_Open);
        }

        public void AoConfirmarCompra(bool sucesso)
        {
            UIAudioManager.Instance?.Play(
                sucesso ? UISoundId.UI_Purchase : UISoundId.UI_Purchase_Failed
            );
        }

        public void AoIniciarTransicaoVeins()
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Transition_Close_Start);
        }
    }
}
```

---

## 9. Como configurar os volumes

Ligue os sliders do ecrã **Settings** diretamente a `UIAudioSettings`:

```csharp
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    public class ExemploLigacaoSlidersAudio : MonoBehaviour
    {
        [SerializeField] private UIAudioSettings audioSettings;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider uiSlider;
        [SerializeField] private Toggle uiMuteToggle;

        private void Start()
        {
            if (masterSlider != null)
                masterSlider.onValueChanged.AddListener(v => audioSettings.SetMasterUiVolume(v));

            if (uiSlider != null)
                uiSlider.onValueChanged.AddListener(v => audioSettings.SetUiEffectsVolume(v));

            if (uiMuteToggle != null)
                uiMuteToggle.onValueChanged.AddListener(enabled => audioSettings.SetUiAudioEnabled(enabled));
        }
    }
}
```

---

## 10. Como evitar sons duplicados e sobreposição excessiva

- **Hover Throttle:** `UIAudioManager` impõe `hoverMinIntervalSeconds` (`0.065s` por defeito), impedindo rajadas ao percorrer grelhas de inventário ou loja rapidamente.
- **Cooldown por ID:** cada entrada na `UIAudioLibrary` possui `cooldownSeconds` (ex.: `0.04s` ou `0.35s` para `UI_Health_Low` / `UI_Stamina_Low`, evitando disparo contínuo por ponto de vida/stamina).
- **Pool de Vozes e Limite Simultâneo:** `maxSimultaneousVoices` limita quantas cópias do mesmo som tocam em simultâneo sobre um pool de 8 `AudioSource` dedicados.

---

## 11. Como testar todos os efeitos no Unity

1. Abra uma cena com `UIAudioManager` instanciado.
2. Crie um objeto temporário com um botão ou script de teste que percorra `Enum.GetValues(typeof(UISoundId))` com uma tecla de atalho no modo **Play**, ou inspecione os 46 WAVs diretamente no Audio Preview do Inspector do Unity.
3. Confirme na janela **Audio Mixer** que o medidor do grupo **UI** responde às reproduções e ao slider `UIVolume`.

---

## 12. Como adicionar novos efeitos futuramente

1. Exporte o novo `.wav` (`48 kHz`, `24-bit PCM`) para a subpasta correspondente em `Audio/`.
2. Adicione o novo identificador ao enum `UISoundId` em `UIAudioEnums.cs`.
3. Execute `Molimo > Audio > 2. Criar UIAudioLibrary.asset e Povoar WAVs` (ou adicione a entrada manualmente no Inspector da `UIAudioLibrary`).
