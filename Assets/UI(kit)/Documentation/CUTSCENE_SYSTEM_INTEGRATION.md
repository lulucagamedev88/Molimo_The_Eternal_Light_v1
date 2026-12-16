# MOLIMO — A LUZ ETERNA: Cutscene System Integration Guide (Unity 6.5)

## 1. Visão Geral
O **Cutscene System** substitui integralmente o antigo módulo visual de *Loading Screen* (sem barras de progresso ou percentagens visíveis), preservando o fluxo oficial:

`MainMenu` → `PlayerRegistration` → **`Cutscene`** → `GameplayUI`

## 2. Ficheiros do Módulo
- `Assets/MOLIMO/UI/Scripts/Cutscene/MolimoCutsceneDataSO.cs` — `ScriptableObject` configurável para Vídeo (`VideoClip`) ou Sequência de Imagens (`CutsceneSlideCue[]`), áudio próprio (`AudioClip`) e legendas (`CutsceneSubtitleCue[]`).
- `Assets/MOLIMO/UI/Scripts/Cutscene/MolimoCutsceneController.cs` — Controlador principal com suporte a Gamepad / Teclado / Rato, toggle de legendas (`On/Off`), botão `Skip` e `SceneManager.LoadSceneAsync` silencioso em background.
- `Assets/MOLIMO/UI/ScriptableObjects/MolimoCutsceneData.asset` — Asset padrão pré-configurado para substituição imediata no Inspector.
- `Assets/MOLIMO/UI/Prefabs/Cutscene/Molimo_CutsceneSystem.prefab` — Prefab completo uGUI `16:9` / `21:9` (`AspectRatioFitter`), `VideoPlayer`, `AudioSource` próprio, contentor de legendas, toggle `LEGENDAS` e botão `SKIP`.
- `Assets/MOLIMO/UI/Scenes/Cutscene/Cutscene.unity` — Scene oficial registada nos Build Profiles (`EditorBuildSettings.asset`).

## 3. Como Substituir o Vídeo ou Sequência de Imagens
1. Selecione `Assets/MOLIMO/UI/ScriptableObjects/MolimoCutsceneData.asset` no Project.
2. Em **Preferred Mode**, escolha:
   - `VideoClip`: atribua um `VideoClip` ao campo **Video Clip** e configure legendas temporizadas em **Video Subtitles**.
   - `ImageSequence`: adicione slides (`Sprite`, duração em segundos e texto de legenda) em **Image Sequence**.
3. Em **Cutscene Audio Clip**, atribua a faixa sonora da cutscene (reproduzida exclusivamente pelo `AudioSource` da cutscene; **nunca** interfere com as transições silenciosas de *The Veins*).

## 4. Transições e Carregamento Silencioso
- Ao iniciar a Scene `Cutscene`, o `MolimoCutsceneController` inicia `SceneManager.LoadSceneAsync("GameplayUI")` com `allowSceneActivation = false` nos bastidores.
- Quando a cutscene termina ou o jogador aciona **Skip** (`[B]` / `Esc` / clique em `SKIP`), o `LevelTransitionController` fecha suavemente o ecrã com **The Veins** (silencioso), ativa a Scene já pré-carregada e reabre em `GameplayUI`.
