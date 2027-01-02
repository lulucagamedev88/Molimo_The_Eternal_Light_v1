# Configuração de Fontes — MOLIMO (TextMeshPro · Unity 6.5)

O sistema de UI oficial do **MOLIMO** já inclui **todas as 8 fontes oficiais (SIL Open Font License)** em `Assets/UI_Kit/Fonts/`:

1. **Cinzel** (`Cinzel-Regular.ttf`, `Cinzel-SemiBold.ttf`, `Cinzel-Bold.ttf`) — Títulos de janelas (`DEFINIÇÕES`, `PAUSA`, `INSERIR NOME`, `CRÉDITOS`), abas chanfradas, labels de navegação e botões.
2. **Plus Jakarta Sans** (`PlusJakartaSans-Regular.ttf`, `PlusJakartaSans-SemiBold.ttf`, `PlusJakartaSans-Bold.ttf`) — Descrições de itens, legendas de cutscene, diálogos, avisos e textos informativos.
3. **JetBrains Mono** (`JetBrainsMono-Regular.ttf`, `JetBrainsMono-Bold.ttf`) — Leituras numéricas tabulares (`1920x1080`, `1.00x`, `85%`, `0 / 16`, `1.450 AURUM`, `SEC-01`, `1.8s / 12s`, teclas de comando).

## Aplicação Automática em Runtime e Editor

- Os 8 ficheiros `.ttf` estão ligados ao `UIKitAssetCatalog` em `UIKit_CoreSystems.prefab`.
- O `UIKitFontManager` cria `TMP_FontAsset` dinâmicos em runtime (`AtlasPopulationMode.Dynamic`) com suporte completo a acentuação portuguesa (`á, é, í, ó, ú, ã, õ, ç`) e aplica automaticamente a família tipográfica certa a cada `TextMeshProUGUI` e `TMP_InputField` ao carregar qualquer cena ou abrir o Pause Menu.
- Se desejar gerar assets SDF estáticos no projeto Unity, pode também usar `Right-Click > Create > TextMeshPro > Font Asset` nos ficheiros `.ttf` desta pasta usando `SDFAA`.
