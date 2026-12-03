# Configuração de Fontes — MOLIMO (TextMeshPro)

O protótipo web aprovado utiliza duas famílias tipográficas principais com suporte completo a acentuação portuguesa (`á, é, í, ó, ú, ã, õ, ç`):

1. **Pixelify Sans** (Regular 400, SemiBold 600, Bold 700) — Títulos, cabeçalhos, botões, separadores e nomes de itens.
2. **JetBrains Mono** (Regular 400, SemiBold 600) — Contadores tabulares (`200/200`, `1.450 Aurum`, preços e tabelas de atributos).

## Como importar para a Unity 6.5

1. Descarregue os ficheiros `.ttf` oficiais (Google Fonts — licença SIL Open Font License) e coloque-os nesta pasta `Assets/MolimoByLulucaGameDev/Art/Fonts/`.
2. Na Unity 6.5, clique com o botão direito em cada `.ttf` > `Create > TextMeshPro > Font Asset`.
3. Para manter a nitidez **Pixel Art** em `Pixelify Sans`:
   - Abra o `TMP_FontAsset` gerado.
   - Em **Generation Settings**, utilize `Render Mode: RASTER_HINTED` (ou `SDF` com baixa suavização se necessitar de múltiplas escalas no mesmo asset).
   - Em **Atlas Texture**, defina `Filter Mode: Point` caso utilize modo Raster.
4. Atribua o `TMP_FontAsset` de `Pixelify Sans` como fonte predefinida em `TMP Settings` ou nos objetos `TextMeshProUGUI` dos prefabs.
