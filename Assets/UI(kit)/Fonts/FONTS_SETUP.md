# Configuração de Fontes — MOLIMO (TextMeshPro)

O protótipo web oficial alinhado à prancha **Desolate Royal Fantasy** utiliza três famílias tipográficas com suporte completo a acentuação portuguesa (`á, é, í, ó, ú, ã, õ, ç`):

1. **Cinzel** (Regular 400, SemiBold 600, Bold 700) — Títulos principais (`MOLIMO`), subtítulos (`A LUZ ETERNA`), abas chanfradas (`HUD`, `MENU PRINCIPAL`, `INVENTÁRIO`, `EQUIPAMENTO`, `LOJA`, `MAPA`, `DIÁLOGO`) e rótulos de botões.
2. **Plus Jakarta Sans** (Regular 400, Medium 500, SemiBold 600) — Descrições de itens, diálogos e textos secundários legíveis sobre fundo escuro.
3. **JetBrains Mono** (Regular 400, SemiBold 600) — Contadores tabulares (`120/120`, `1.450`, preços, temporizadores de save e coordenadas).

*(Opcional para o teclado virtual retro `ENTER NAME`: `Pixelify Sans` pode ser mantida se desejado.)*

## Como importar para a Unity 6.5

1. Descarregue os ficheiros `.ttf` oficiais (Google Fonts — licença SIL Open Font License) e coloque-os nesta pasta `Assets/MOLIMO/UI/Fonts/`.
2. Na Unity 6.5, clique com o botão direito em cada `.ttf` > `Create > TextMeshPro > Font Asset`.
3. Em **Generation Settings**, utilize `SDFAA` (Signed Distance Field) para **Cinzel** e **Plus Jakarta Sans** garantirem traços finos nítidos em 1080p e 21:9 ultrawide.
4. Atribua o `TMP_FontAsset` de **Cinzel** como fonte principal dos cabeçalhos, botões e abas chanfradas em `TMP Settings` ou nos objetos `TextMeshProUGUI` dos prefabs.
