# INTEGRATION_GUIDE — Integração num Projeto Unity 6.5 Existente

Este guia explica como ligar o UI Kit **MolimoByLulucaGameDev** aos sistemas reais do jogo principal (vida, energia, inventário persistente, estatísticas de Kim e economia).

---

## 1. Substituir Dados de Demonstração por Dados Reais

Na cena de produção, **remova** o componente `MolimoDemoControls` e **deixe o campo `demoDatabase` vazio** no `MolimoUIManager` para que os módulos não sejam populados com itens de teste no `Awake()`.

Em vez disso, crie um pequeno script ponte (ex.: `GameToMolimoUIBridge`) no seu projeto que inicialize os controladores após carregar o save do jogador:

```csharp
using MolimoByLulucaGameDev;
using UnityEngine;

public class GameToMolimoUIBridge : MonoBehaviour
{
    [SerializeField] private MolimoUIManager uiManager;
    [SerializeField] private MolimoHudController hud;
    [SerializeField] private MolimoEquipmentController equipment;

    private void Start()
    {
        uiManager.SetAurum(PlayerSave.CurrentAurum);
        hud.SetVitality(PlayerStats.CurrentHp, PlayerStats.MaxHp);
        hud.SetEnergy(PlayerStats.CurrentEnergy, PlayerStats.MaxEnergy);
        hud.SetRegion(WorldArea.CurrentName, WorldArea.CurrentSector);
    }
}
```

---

## 2. Ligar o Equipamento às Estatísticas Reais de Kim

Implemente a interface `IKimStatsProvider` no controlador de estatísticas de Kim e registe-o no arranque:

```csharp
using MolimoByLulucaGameDev;
using UnityEngine;

public class KimStatsAdapter : MonoBehaviour, IKimStatsProvider
{
    [SerializeField] private MolimoEquipmentController equipmentController;

    private void Start()
    {
        equipmentController.RegisterStatsProvider(this);
    }

    public GuardianStatSnapshot GetBaseStats()
    {
        return new GuardianStatSnapshot
        {
            attack = 12,
            defense = 10,
            resonance = 8,
            agilityMultiplier = 1.0f
        };
    }

    public void ApplyEquipmentModifiers(GuardianStatSnapshot totalStats)
    {
        // Aplique totalStats.attack, totalStats.defense, totalStats.resonance
        // e totalStats.agilityMultiplier ao sistema de combate de Kim.
    }
}
```

---

## 3. Ligar o HUD ao Sistema de Combate

- Chame `hudController.SetVitality(hp, maxHp)` sempre que Kim sofrer dano ou se curar. O HUD alterna automaticamente entre **Musgo Oliva** (normal) e **Terracota Argila** (crítico $\le 25\%$).
- Chame `hudController.SetEnergy(energy, maxEnergy)` ao gastar ou regenerar Luz Ancestral.
- Chame `hudController.SetCondition("EM GUARDA", MolimoPalette.ChampagneGold)` ou `ApplyHudState(...)` ao entrar em combate ou zona segura.

---

## 4. Controlar "As Veias do Reino" Dinamicamente

Para ajustar ou desligar o padrão dourado em menus ou cutscenes:

```csharp
uiManager.SetVeinsEnabled(true); // Ativa ou desativa todas as instâncias no Canvas
```

Ou controle painéis específicos diretamente via `VeinsPatternController.SetOpacity(0.08f)`.
