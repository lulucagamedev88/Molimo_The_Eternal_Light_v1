# UI_ARCHITECTURE — Arquitetura Modular e Comunicação

Visão estrutural do UI Kit **MOLIMO — A Luz Eterna** na Unity 6.5.

---

## 1. Princípio Arquitetural

Cada módulo (`HUD`, `Inventory`, `Equipment`, `Shop`) é um **Prefab autónomo** com o seu próprio controlador e vista, comunicando por **eventos C#** através do `MolimoUIManager` sem acoplamento direto a scripts de combate ou movimentação do jogo principal.

```text
                    +------------------------+
                    |   MolimoDemoDatabase   | (ScriptableObject)
                    +-----------+------------+
                                | (apenas na cena demo)
                                v
+------------------+    +-------+--------+    +---------------------+
| MolimoHudCtrl    |<---| MolimoUIManager|--->| MolimoShopCtrl      |
+------------------+    +---+--------+---+    +----------+----------+
                            |        |                   |
                            v        v                   v
            +---------------+--+  +--+------------------+----+
            |MolimoInventoryCtrl|  |MolimoEquipmentController |
            +------------------+  +-------------+------------+
                                                |
                                                v
                                       [ IKimStatsProvider ]
```

---

## 2. Hierarquia de Camadas nos Painéis (Z-Order)

Dentro de cada painel (`Molimo_HUD`, `Molimo_Inventory`, `Molimo_Equipment`, `Molimo_Shop`, `Molimo_ConfirmationModal`):

1. **Camada 0 — Fundo Sólido & Moldura 9-Slice:** `Image` principal do painel (`panel_ancestral_bg` ou `panel_royal_bg`).
2. **Camada 1 — Veias do Reino (`VeinsPatternController`):** `RawImage` filho colocado no início da hierarquia (`SetAsFirstSibling`), `raycastTarget = false`, opacidade entre `5%` e `10%`, mantendo a gravação atrás de todo o conteúdo.
3. **Camada 2 — Sub-painéis Escuros:** Câmaras rebaixadas (`panel_chamber_dark`, `panel_inspector_inset`) com o seu próprio `VeinsPatternController` opcional em opacidade reduzida (`5.5%–8%`).
4. **Camada 3 — Conteúdo Funcional:** Slots, ícones, barras segmentadas, botões e textos `TextMeshPro`.
5. **Camada 4 — Sobreposições Globais:** `Molimo_ConfirmationModal` e `Molimo_Tooltip` acima dos painéis ativos.

---

## 3. Fluxos de Dados Entre Módulos

- **Equipar a partir do Inventário:**
  1. `MolimoInventoryController` dispara `OnItemEquipRequested(item)`.
  2. `MolimoUIManager` solicita `equipmentController.EquipItem(item)`.
  3. O item anteriormente equipado regressa ao inventário via `inventoryController.AddItem(previousItem, 1)`.
  4. `MolimoEquipmentController` dispara `OnActiveWeaponChanged(weapon, shield)` e o `MolimoHudController` atualiza o dock inferior do HUD.
- **Consumir Item no Inventário:**
  1. `MolimoInventoryController` remove 1 unidade e dispara `OnItemConsumed(item)`.
  2. `MolimoUIManager` encaminha a recuperação de Vitalidade/Energia para o HUD (ou, em produção, para o componente de vida real de Kim).
- **Compra / Venda na Loja:**
  1. `MolimoShopController` valida saldo/estoque e abre `MolimoConfirmationModal`.
  2. Após confirmação, debita/credita Aurum em `MolimoUIManager` e atualiza inventário + saldo no HUD automaticamente.
