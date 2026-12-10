# RELATÓRIO GERAL — Molimo: A Luz Eterna
**Documento de continuidade** — lê este ficheiro ANTES de qualquer alteração. Última atualização: após commit `406afa2`.

---

## 1. O PROJETO

- **Developer**: Rodrigo Vando Luluca (Luluca GameDev) — developer solo.
- **Jogo**: ação/sci-fi linear por níveis, top-down 3D estilizado com estética pixel art (sem outline, sem sprites 2D planos).
- **Stack**: Unity 6.5 (6000.5.0f1), URP 17.5.0, Cinemachine 3.1.7.
- **Repo**: `lulucagamedev88/Molimo_The_Eternal_Light_v1` (GitHub).

### Regras obrigatórias (NÃO violar)
1. **Namespace** `MolimoByLulucaGameDev` em todos os scripts.
2. Companion chama-se **`MolimoAI`** (nunca `FriendAI`).
3. **Prologue**: sem texto de UI no ecrã nem prompts de interação.
4. Estrutura de pastas: `Assets/Molimo/` com `_Core/`, `Animations/`, `Art/`, `Audio/`, `Data/`, `Editor/`, `Scenes/`, `Scripts/`, `UI/`.
5. Commits em **PT-PT descritivos**.
6. **Uma única branch de trabalho**: `molimo_edition_2026`, com o **PR #106** aberto (→ main). Updates publicados **in-place no PR** (o utilizador faz Pull). Nunca criar novas branches de tarefa.
7. Updates do utilizador: commits com nome `molimo_update_HHMMDDMMYYYY`. **Antes de editar, confirmar a leitura do commit mais recente do utilizador** (ele trabalha no Editor em paralelo — fazer `git pull --ff-only` e verificar se os nossos fileIDs/componentes sobreviveram).
8. Dano ao Player: **100% via `EnemyWeaponHitbox`** (GUID `442dd8430e3553149a914be0aceb3ed2`; `BeginSwing()`/`EndSwing()`, evento `Hit` dispara sempre que liga, block ou não).

---

## 2. ESTADO ATUAL

- Branch `molimo_edition_2026` @ `406afa2` — working tree limpa, pushed.
- PR #106 → main: **OPEN** (merge quando o utilizador pedir).
- Dimensão: **108 scripts C#, ~31.300 linhas**.
- Último commit do utilizador integrado: `molimo_update_104608122026` (`5a2b8c5`).

---

## 3. TRABALHOS ENTREGUES (cronologia)

### Infra / geral
| Tema | Resultado | PR / Commit |
|---|---|---|
| Vistoria inicial | 97 scripts ~29.100 linhas mapeados | ✅ |
| Cleanup | Build Settings, metas órfãs, pacotes (mobile adiado) | PR #96 merged |
| Dash Attack da Kim | Só com "Sprint + Attack" | PR #97 |
| Cinemachine Impulse cross-scene | Causa raiz: **Camera residual na vcam CCMainCamera**; pontes/relays depois removidos pelo utilizador | PRs #98/#99/#101 |
| Satanon | Dissolve na morte + sangue em hits + fix loop do sangue | PRs #102/#103 |
| Blood pixel art | `VFX_Blood_Pixel.prefab` + `BloodStainVFX.cs` + `IVfxPlayback` | ✅ |
| Branches | Consolidado tudo em `molimo_edition_2026`; apagadas 9 remotas + 8 locais | ✅ |
| Player | DashAttack **totalmente removido** (código + Animator) + **rotação retro 8/6/2** | `5b0da7b` |

### Campanha ZAKAR (boss) — completa até agora
1. **Auditoria** ✅ — relatório entregue (FSM, 5 ataques, fases, 3 problemas críticos).
2. **RESET COMPLETO** ✅ — controlador reescrito de zero, animator reconstruído (`ZakarAnimController.controller`), scripts antigos apagados, GUIA reescrito.
3. **Locomoção** ✅ — círculo único (fora persegue / dentro parado), **física no FixedUpdate + `applyRootMotion=false` forçado** (causa raiz: root motion implícito dos clips humanoides sobrescrevia a velocity do Rigidbody), suavização temporal por janelas (MoveStartDelay 0.25 / MoveStopDelay 0.35 / DirectionSmoothSpeed 8).
4. **Passo 2 — vida/dano + barra** ✅ — `IDamageable`+`IEnemyHealthUI`, maxHealth 500, triggers Hurt/Death, `ZakarBossHealthBarUI` (fade por perímetro 12 m, na Core).
5. **Passo 3 — sons + Command** ✅ — padrão Satanon (`SoundData` + AudioSource 3D auto-criada); fase Command (capangas primeiro, Zakar aguarda parado).
6. **Passo 4 — combate** ✅ — `ZakarAnimationEventRelay` (HitEnable/HitDisable/KickEnable/KickDisable/AttackEnd), janelas de dano por Animation Events nos clips.
7. **Passo 5 — sangue/morte/loot** ✅ — `PlayBloodHitVFX` (padrão Satanon, sem parent), morte → `VFX_Zakar_Dissolve` + destruição via `VFXAutoDestroy` (~6.5 s) + `LootDropper`/`LootTable_Zakar` (só HP 100%). Eventos no Z_Death (PlayDeathVFX @0 s, Play @4.5 s).
8. **Passo 6 — ataques direcionados + fortes** ✅ — KnockbackReceiver cross-scene (`PlayerBrain.Instance` estático), **Telegraphs** (`ZakarTelegraphDirector`, pool de Quads), **TwinRush** (investida com telegraph, estado Z_Dash), **CloneSiege** (cerco de clones, estado Z_CloneSiege).
9. **CloneSiege refinado** ✅ — centro do cerco FIXO (clones nunca seguem o Player, olham só para o centro), golpe = investida A→B rápida ininterrupta, **Player congelado durante cada investida** (`PlayerBrain.SetFrozen`: input + Rigidbody + `animator.speed=0`), knockdown se ligar.
10. **Ajustes finais** ✅ — `attackFaceSpeed` removido (ataques usam o `turnSpeed` do facing retro 8/6/2), TwinRush 24 m/s / 0.4 s, clones: telegraph 0.5 s / investida 24 m/s, prefabs `Indicator.prefab` + `ZakarClone.prefab` ligados na Level_01.
11. **Sons de combate + Ghost Trail** ✅ — `sd_sfx_zak_swoosh_01` / `sd_sfx_zak_dash_01` / `sd_sfx_zak_summon_01` (pasta `SD_SFX_Zakar`), Ghost Trail no dash (causa raiz do "sem ghost": array `meshRenderers` com 2 entradas nulas bloqueava o auto-resolve).
12. **Último refinamento (`406afa2`)** ✅ — ver secção 5.

---

## 4. ARQUITETURA DO ZAKAR (estado final)

### Scripts (`Assets/Molimo/Scripts/Characters/Enemies/Boss_Zakar/`)
- **`ZakarBossController.cs`** — único script do boss (+ `ZakarFacingMode` enum, `ZakarCombatUtility` internal, **`ZakarAttackSetup`** [Serializable]). Implementa `IDamageable, IEnemyHealthUI`. Tudo no FixedUpdate.
  - **Ataques em LISTA configurável** (`attacks: List<ZakarAttackSetup>`): cada entrada = `enabled` + `triggerName` + `cooldown` + `range`. Padrão: Attack_01/Attack_02 (2.5 s, 3.2 m), Combo_01/Combo_02 (4 s, 3.6 m), **Combo_All OFF (opcional)**. Kick saiu do pool do boss (é dos clones) — repor = acrescentar entrada "Kick".
  - Ataques fortes: Telegraphs + TwinRush (24 m/s, 0.4 s, cooldown 8 s, range 3.5–9 m) + CloneSiege (cooldown 18 s, threshold 70% de vida).
  - Ghost Trail determinístico no dash: `ghostTrail.SpawnGhostNow()` a cada 0.03 s **dentro do passo de física**.
  - Sons: `hitImpactSounds`/`hurtVoiceSounds`/`commandVoiceSounds`/`attackSwooshSounds`/`twinRushSounds`/`summonSounds`.
  - VFX/loot: `bloodHitVfx`, `vfxDied`, `lootDropper`.
- **`ZakarAnimationEventRelay.cs`** — ponte Animation Events → hitboxes + som: `HitEnable/HitDisable`, `KickEnable/KickDisable`, `AttackEnd`, **`PlaySwooshSound()`** (2 overloads: com SoundData no objectReferenceParameter / sem parâmetro).
- **`ZakarCloneSiege.cs`** — cerco cíclico: centro fixo, slots círculo, ciclo um-por-um (telegraph 0.5 s → investida A→B 24 m/s ininterrupta com hitbox aberta), **freeze do Player durante o lunge** (`frozenBrain.SetFrozen`), safety unfreeze em `ReturnAll()`.
- **`ZakarClone.cs`** — clone do pool: `telegraphTrigger "Kick"`, **`strikeTriggers ["Attack_01","DashAtack","Kick"]` (aleatório por golpe)**, hitbox → `TriggerKnockdown()` no Player.
- **`ZakarTelegraphDirector.cs`** — pool de indicadores (Quad no chão); `ShowDisc/ShowLine/ShowPattern`.
- **`ZakarGeometricPattern.cs`** — formas dos slots (Circle/Star/Hexagon/Diamond/Spiral).
- **`GUIA_SETUP_ZAKAR.txt`** — guia completo em 12 secções (SEMPLE atualizar após mudanças).
- **`ZakarBossHealthBarUI.cs`** (em Scripts/UI/HUD) — barra do boss na Core.

### Animator (`ZakarAnimController.controller`)
- Parâmetros: Velocity(float), Walk(bool), **Triggers**: Hurt, Death, Command, Attack_01, **Attack_02**, **Combo_01**, **Combo_02**, Combo_All, Kick, TwinRush, CloneSiege, **DashAtack**.
- Estados: Z_Idle (default), Z_Walk, Z_Hurt, Z_Death, Z_Command, Z_Attack_01, **Z_Attack_02** (placeholder = Z_Attack_01), **Z_Combo_01/Z_Combo_02** (placeholder = Z_Combo_All), Z_Kick, Z_Dash, Z_CloneSiege (placeholder = Z_Command).
- Transições AnyState por trigger (sem exit time); saídas para Z_Idle por exit time 0.875.

### Prefabs do Zakar (`Assets/Molimo/Prefabs/Characters/Enemy/Prefab_Zakar/`)
- **`ZakarClone.prefab`** (guid `3308d801ac4d68447ac06dda271fd6ee`) — variante do FBX do Zakar; **componente ZakarClone no GO raiz (fileID `4690890192536724956`)**; HitBox_Kick com EnemyWeaponHitbox.
- **`Indicator.prefab`** (guid `f068796c49d402b448b557078fbe24f0`) — Quad + M_Index.mat para telegraphs.
- **NUNCA referenciar GOs "stripped"** de prefabs-variantes de FBX em campos de cena — a referência não resolve (foi a causa dos clones invisíveis; corrigido apontando ao componente).

### Cena Level_01 — componentes no boss (GO raiz `1444086805`)
ZakarBossController `1444086808` (ghostTrail `1444086811`, telegraphs `1444086904`, cloneSiege `1444086905`, lootDropper `1444086903`), Rigidbody `1444086809` (constraints 80), GhostTrail `1444086811` (**meshRenderers vazio `[]` = auto-resolve**; container = Enemy_VFX_Container `1651224857`), SphereCollider kick `1444086900` + EnemyWeaponHitbox kick `1444086901`, ZakarAnimationEventRelay `1444086902` (swordHitbox `2109981532` — hitbox no osso da espada, colocada pelo utilizador).

---

## 5. PLAYER — APIs relevantes para os inimigos
- `PlayerBrain.Instance` (registo estático no OnEnable/OnDisable) — resolução cross-scene (Core↔Level_xx).
- `TriggerKnockdown()` / `EndKnockdown()` — knockdown com safety.
- **`SetFrozen(bool)`** — freeze total (input + Rigidbody + `animator.speed`); descongelar respeita knockdown/wake-up; `EndMovementLock` tem guard `isFrozen`.
- `SetMovementInputLocked(bool)` — público, com guard de unlock.
- Tags: o Player na Core usa a tag **"Molimo"** (fallback "Player").
- Facing retro 8/6/2 do Player: tabelas em `ZakarCombatUtility` (movimento é sempre 8 direções).

---

## 6. CONVENÇÕES TÉCNICAS CRÍTICAS (lições já pagas)

1. **Edição YAML de cena/animator/prefab via python** (split em `--- !u!<class> &<fileID>`); GOs stripped não têm `m_Component`; componentes novos = docs próprios com `m_PrefabInstance: {fileID: 0}`. fileIDs já usados no animator: `-7301558823410275201..212` e **`-7301558823410275205..210, 213..216`** (última ronda).
2. **Física de inimigos**: tudo no **FixedUpdate**; `animator.applyRootMotion = false` forçado; Y da velocity com `Mathf.Min(v.y, 0f)`; fallback kinematic MovePosition.
3. **AnimatorConditionMode**: 1=Bool true, 2=Bool false, 3=Float Greater, 4=Float Less; Trigger = m_Type 9; spelling `m_EventTreshold`.
4. **Sons**: `SoundData` (ScriptableObject, GUID script `ffc5232cefc1853499de407589595565`) + AudioSource 3D auto-criada; assets em `Assets/Molimo/Data/SoundData/SD_Characters/SD_Enemy/SD_SFX_Zakar/`.
5. **VFX (padrão Satanon)**: instanciar SEM parent; `VFXAutoDestroy` (Assets/Molimo/Scripts/World/VFX/) ou `IVfxPlayback`; loop OFF forçado.
6. **Animation Events nos .anim**: bloco `m_Events` com `functionName`, `objectReferenceParameter` aceita SoundData.
7. **Janela Animator aberta + git pull = NRE** no `ParameterControllerView` → Reimport do controller.
8. **Verificar sempre** após updates do utilizador: fileIDs/componentes nossos na Level_01, eventos nos clips reeditados.
9. Validar sempre: braces/parens dos scripts, unicidade de fileIDs, guids dos metas, refs na cena — antes do commit.

---

## 7. PENDÊNCIAS / PRÓXIMOS PASSOS

### Mãos do utilizador (manuais, avisados no GUIA)
1. **BoxCollider trigger na lâmina da espada** do Zakar (a hitbox no osso sem collider não tem volume).
2. **Criar os clips novos** `Z_Attack_02.anim` / `Z_Combo_01.anim` / `Z_Combo_02.anim` e arrastar aos estados placeholder; idealmente criar clip próprio para Z_CloneSiege (hoje usa Z_Command).
3. Timing dos Animation Events nos clips (valores normalizados = estimativas).

### Na fila (sugeridos)
4. **Fases/vida por limite** (ex.: enfurecer <50%) — nunca implementado.
5. **Áudios restantes**: sons de impacto dos telegraphs/dash no ambiente; revisão geral de mixagem.
6. **Merge do PR #106 → main** (quando o utilizador pedir).
7. **Auditoria de performance URP** (jogo pesado fora de 16:9 — player escorrega): oferta antiga, não resolvida.
8. Verificar que o utilizador criou/precisa de SoundData próprios para os eventos swoosh dos novos clips (hoje apontam ao `sd_sfx_zak_swoosh_01`).

---

## 8. FLUXO DE TRABALHO ACORDADO
1. Ler `RELATORIO_GERAL.md` + `GUIA_SETUP_ZAKAR.txt` + últimos commits do utilizador.
2. `git pull --ff-only` na `molimo_edition_2026`; confirmar working tree limpa.
3. Investigar ANTES de editar (padrão: causa raiz primeiro — todos os grandes fixes foram de causa raiz).
4. Editar; validar (braces/parens, YAML, fileIDs); atualizar o GUIA; **commit PT-PT descritivo**; push para `molimo_edition_2026` (PR #106 in-place).
5. Reportar: o que mudou, o que é manual para o utilizador, e propor o próximo passo.
