# RELATÓRIO GERAL — Molimo: A Luz Eterna
**Documento de continuidade** — lê este ficheiro ANTES de qualquer alteração. Última atualização: auditoria completa de 2026-12-12, após commit do utilizador `1718c72` (`molimo_upate_102712122026`).

---

## 1. O PROJETO

- **Developer**: Rodrigo Vando Luluca (Luluca GameDev) — developer solo.
- **Jogo**: ação/sci-fi linear por níveis, top-down 3D estilizado com estética pixel art (sem outline, sem sprites 2D planos).
- **Stack**: Unity 6.5 (6000.5.0f1), URP 17.5.0, Cinemachine 3.1.7, New Input System 1.19.0.
- **Repo**: `lulucagamedev88/Molimo_The_Eternal_Light_v1` (GitHub).

### Regras obrigatórias (NÃO violar)
1. **Namespace** `MolimoByLulucaGameDev` em todos os scripts (única exceção válida: `InputSystem_Actions.cs`, auto-gerado).
2. Companion chama-se **`MolimoAI`** (nunca `FriendAI`).
3. **Prologue**: sem texto de UI no ecrã nem prompts de interação.
4. Estrutura de pastas: `Assets/Molimo/` com `Art/` (inclui `Animations/`, `Models/`, `Prefabs/`), `Audio/`, `Data/`, `Fonts/`, `Prefabs/`, `Presets/`, `Scenes/`, `Scripts/`, `Settings/`, `Shaders/`. **Editor** em `Assets/Editor`. **Nota**: a regra antiga `_Core/`, `UI/`, `Animations/` no topo não corresponde à realidade — o HUD vive em `Scripts/UI/HUD`.
5. Commits em **PT-PT descritivos**.
6. **Uma única branch de trabalho**: `molimo_edition_2026`, com o **PR #106** aberto (→ main). Updates publicados **in-place no PR** (o utilizador faz Pull). Nunca criar novas branches de tarefa.
7. Updates do utilizador: commits com nome `molimo_update_HHMMDDMMYYYY` (nota: o último saiu com typo `molimo_upate_`). **Antes de editar, confirmar a leitura do commit mais recente do utilizador** (`git pull --ff-only` e verificar se os nossos fileIDs/componentes sobreviveram).
8. Dano ao Player: **100% via `EnemyWeaponHitbox`** (GUID `442dd8430e3553149a914be0aceb3ed2`; `BeginSwing()`/`EndSwing()`, evento `Hit` dispara sempre que liga, block ou não).

---

## 2. ESTADO ATUAL (auditado a 2026-12-12)

- Branch `molimo_edition_2026` @ **`1718c72`** — working tree limpa, pushed, PR #106 → main **OPEN**.
- `main` @ `1a6c853` (recebeu merges dos PRs #107/#108 — consolidação do WeaponHitBox).
- PR **#109** (vibe/weapon-hitbox-cleanup-b4dea2) **OPEN mas redundante**: adiciona um `EditorBuildSettings.asset` VAZIO a main; a branch `molimo_edition_2026` já tem o ficheiro correto **com as 4 cenas** (Prologue, Core, Level_01, Level_02, todas enabled). **Ação: fechar o #109 sem merge.**
- Dimensão: **106 scripts C#, ~29.360 linhas** em `Assets/Molimo/Scripts/` (o Kankropt foi totalmente removido).
- Últimos commits do utilizador integrados: `ef09940`/`cca1a83` (drops progressivos no knockdown do Player: 1.º knockdown = só espada) e `1718c72` (update Editor).

### Kankropt — REMOVIDO
Assets, prefabs, animações e scripts (`KankroptAI/KankroptController.cs`) apagados; **zero referências** em cenas/prefabs. Remoção limpa ✅.

---

## 3. AUDITORIA 2026-12-12 (estado `1718c72`)

### ✅ Conformidade verificada
- Namespace `MolimoByLulucaGameDev`: 106/106 scripts próprios ✅.
- `MolimoAI`: existe (`Scripts/Characters/Companion_Molimo/AI/MolimoAI.cs`); zero refs a `FriendAI` ✅.
- Prologue: sem UI text; apenas input `WasPressedThisFrame` (não é prompt visual) ✅.
- `EnemyWeaponHitbox` GUID íntegro e ativo nos prefabs (Zakar, clones, Satanon) ✅.
- Repo leve: pack ~16,8 MiB, 2.793 ficheiros, ThirdParty ignorado exceto UnityAssets, sem segredos ✅.
- Sem classes duplicadas top-level; sem `Camera.main` em `Update`; só 4 usos de `Find*` ✅.
- Metas íntegras: sem `.meta` órfãs, sem ficheiros sem `.meta` (exceto `.megaignore`) ✅.
- Kankropt removido sem referências pendentes ✅.
- EditorBuildSettings: as 4 cenas registadas e enabled ✅ (nesta branch).

### 🔴 Problemas encontrados (por prioridade)

**P1 — `ZakarTelegraphDirector.indicatorPrefab` mal ligado na Level_01 (regressão do update `1718c72`)**
- Em `Level_01.unity`, o componente `ZakarTelegraphDirector` (`fileID 1506334073`, GO `1444086805`) tem agora `indicatorPrefab: {fileID: 8221010530508933066, guid: 2906299fb5f382e4da6341d860d542e2}` — isso aponta para o **root GameObject "stripped" do modelo Zakar.fbx** dentro do ZakarClone.prefab, NÃO para o `Indicator.prefab` (guid `f068796c49d402b448b557078fbe24f0`).
- Efeito: cada telegraph (TwinRush/CloneSiege/ataques fortes) instancia o **modelo 3D inteiro do Zakar** no chão em vez do quad indicador.
- Antes do update o campo estava vazio (fallback criava um quad branco genérico).
- **Correção (1 drag no Inspector)**: no GO do boss na Level_01, `ZakarTelegraphDirector > Indicator Prefab` → arrastar `Assets/Molimo/Prefabs/Characters/Enemy/Prefab_Zakar/Indicator.prefab`. (Ou correção via edição YAML.)

**P2 — Cenas de crash-recovery commitadas**
- `Assets/_Recovery/0.unity` (~54k linhas) e `1.unity` (~95k linhas) — snapshots de recuperação de crash da Unity. Não são cenas do jogo, só referem o prefab antigo, e poluem o projeto (a Unity importa-as como cenas).
- **Ação**: apagar `Assets/_Recovery/` (+ metas) do repo.

**P3 — Backup manual de prefab**
- `Assets/Molimo/Prefabs/Characters/Enemy/Prefab_Zakar/ZakarClone___.prefab` — cópia do ZakarClone ANTIGO (guid `3308d801ac4d68447ac06dda271fd6ee`), não usada por nenhuma cena do jogo (só pela recovery scene). O git já é o backup.
- **Ação**: apagar (confirmar antes com o utilizador).

**P4 — Limpeza menor**
- `Assets/Molimo/.megaignore` (ferramenta MEGA cloud) versionado — remover.
- 262 chamadas `Debug.Log/Warning/Error` nos scripts — limpar/envolver em `[Conditional]` antes de builds de teste.
- Próximos commits do utilizador: atenção ao nome `molimo_update_HHMMDDMMYYYY` (o último saiu `molimo_upate_`).

---

## 4. ARQUITETURA DO ZAKAR (estado final)

### Scripts (`Assets/Molimo/Scripts/Characters/Enemies/Boss_Zakar/`)
- **`ZakarBossController.cs`** — único script do boss (+ `ZakarFacingMode` enum, `ZakarCombatUtility` internal, **`ZakarAttackSetup`** [Serializable]). Implementa `IDamageable, IEnemyHealthUI`. Tudo no FixedUpdate.
  - **Ataques em LISTA configurável** (`attacks: List<ZakarAttackSetup>`): `enabled` + `triggerName` + `cooldown` + `range`. Padrão: Attack_01/Attack_02 (2.5 s, 3.2 m), Combo_01/Combo_02 (4 s, 3.6 m), Combo_All OFF (opcional).
  - Ataques fortes: Telegraphs + TwinRush (24 m/s, 0.4 s, cooldown 8 s, range 3.5–9 m) + CloneSiege (cooldown 18 s, threshold 70% de vida).
  - Ghost Trail determinístico no dash: `ghostTrail.SpawnGhostNow()` a cada 0.03 s dentro do passo de física.
  - Sons: `hitImpactSounds`/`hurtVoiceSounds`/`commandVoiceSounds`/`attackSwooshSounds`/`twinRushSounds`/`summonSounds`.
  - VFX/loot: `bloodHitVfx`, `vfxDied`, `lootDropper`.
- **`ZakarAnimationEventRelay.cs`** — ponte Animation Events → hitboxes + som: `HitEnable/HitDisable`, `KickEnable/KickDisable`, `AttackEnd`, `PlaySwooshSound()` (2 overloads).
- **`ZakarCloneSiege.cs`** — cerco cíclico: centro fixo, slots círculo, ciclo um-por-um (telegraph 0.5 s → investida A→B 24 m/s ininterrupta com hitbox aberta), freeze do Player durante o lunge (`frozenBrain.SetFrozen`), safety unfreeze em `ReturnAll()`. Campo `clonePrefab` é do tipo **`ZakarClone`** (componente).
- **`ZakarClone.cs`** — clone do pool: `telegraphTrigger "Kick"`, `strikeTriggers ["Attack_01","DashAtack","Kick"]` (aleatório por golpe), hitbox → `TriggerKnockdown()` no Player. O prefab novo tem **3x `EnemyWeaponHitbox`** (25 dano, layer 8) + GhostTrail + ShadowController + CinemachineImpulseSource.
- **`ZakarTelegraphDirector.cs`** — pool de indicadores; `ShowDisc/ShowLine/ShowPattern`; campo `indicatorPrefab` (ver **P1** acima — mal ligado).
- **`ZakarGeometricPattern.cs`** — formas dos slots (Circle/Star/Hexagon/Diamond/Spiral).
- **`GUIA_SETUP_ZAKAR.txt`** — guia completo em 12 secções (SEMPRE atualizar após mudanças).
- **`ZakarBossHealthBarUI.cs`** (em `Scripts/UI/HUD`) — barra do boss na Core.

### Animator (`ZakarAnimController.controller`)
- Parâmetros: Velocity(float), Walk(bool), **Triggers**: Hurt, Death, Command, Attack_01, Attack_02, Combo_01, Combo_02, Combo_All, Kick, TwinRush, CloneSiege, DashAtack.
- Estados: Z_Idle (default), Z_Walk, Z_Hurt, Z_Death, Z_Command, Z_Attack_01, Z_Attack_02 (placeholder = Z_Attack_01), Z_Combo_01/Z_Combo_02 (placeholder = Z_Combo_All), Z_Kick, Z_Dash, Z_CloneSiege (placeholder = Z_Command).
- Transições AnyState por trigger (sem exit time); saídas para Z_Idle por exit time 0.875.

### Prefabs do Zakar (`Assets/Molimo/Prefabs/Characters/Enemy/Prefab_Zakar/`) — ATUALIZADO em `1718c72`
- **`ZakarClone.prefab`** — **NOVO guid `2906299fb5f382e4da6341d860d542e2`**; **componente ZakarClone fileID `211371667171186229`**. É este que a Level_01 referencia (correto ✅).
- **`ZakarClone___.prefab`** — backup do prefab ANTIGO (guid `3308d801ac4d68447ac06dda271fd6ee`, componente fileID `4690890192536724956`). Não usado (ver P3).
- **`Indicator.prefab`** (guid `f068796c49d402b448b557078fbe24f0`) — Quad + M_Index.mat para telegraphs. É este que deve estar no `indicatorPrefab` (ver P1).
- **NUNCA referenciar GOs "stripped"** de prefabs-variantes de FBX em campos de cena — a referência não resolve (foi a causa dos clones invisíveis; corrigido apontando ao componente). O P1 é exatamente este erro a repetir-se.

### Cena Level_01 — componentes no boss (GO raiz `1444086805`)
ZakarBossController `1444086808` (ghostTrail `1444086811`, telegraphs `1444086904`, cloneSiege `1444086905`, lootDropper `1444086903`), Rigidbody `1444086809` (constraints 80), GhostTrail `1444086811` (meshRenderers `[]` = auto-resolve; container = Enemy_VFX_Container `1651224857`), SphereCollider kick `1444086900` + EnemyWeaponHitbox kick `1444086901`, ZakarAnimationEventRelay `1444086902` (swordHitbox `2109981532`), ZakarTelegraphDirector `1506334073` (**indicatorPrefab mal ligado — P1**), ZakarCloneSiege (clonePrefab → novo ZakarClone ✅).

---

## 5. PLAYER — APIs relevantes para os inimigos
- `PlayerBrain.Instance` (registo estático no OnEnable/OnDisable) — resolução cross-scene (Core↔Level_xx).
- `TriggerKnockdown()` / `EndKnockdown()` — knockdown com safety. **Novo em `ef09940`/`cca1a83`: drops progressivos no knockdown — o 1.º knockdown larga só a espada; os seguintes largam equipamento progressivamente.**
- **`SetFrozen(bool)`** — freeze total (input + Rigidbody + `animator.speed`); descongelar respeita knockdown/wake-up; `EndMovementLock` tem guard `isFrozen`.
- `SetMovementInputLocked(bool)` — público, com guard de unlock.
- Tags: o Player na Core usa a tag **"Molimo"** (fallback "Player").
- Facing retro 8/6/2 do Player: tabelas em `ZakarCombatUtility` (movimento é sempre 8 direções).
- WeaponHitBox consolidado (PRs #107/#108): trail + clash + eventos de animação num único componente do Player.

---

## 6. CONVENÇÕES TÉCNICAS CRÍTICAS (lições já pagas)

1. **Edição YAML de cena/animator/prefab via python** (split em `--- !u!<class> &<fileID>`); GOs stripped não têm `m_Component`; componentes novos = docs próprios com `m_PrefabInstance: {fileID: 0}`.
2. **Física de inimigos**: tudo no **FixedUpdate**; `animator.applyRootMotion = false` forçado; Y da velocity com `Mathf.Min(v.y, 0f)`; fallback kinematic MovePosition.
3. **AnimatorConditionMode**: 1=Bool true, 2=Bool false, 3=Float Greater, 4=Float Less; Trigger = m_Type 9; spelling `m_EventTreshold`.
4. **Sons**: `SoundData` (ScriptableObject, GUID script `ffc5232cefc1853499de407589595565`) + AudioSource 3D auto-criada; assets em `Assets/Molimo/Data/SoundData/SD_Characters/SD_Enemy/SD_SFX_Zakar/` e `SD_SFX_Weapon/`.
5. **VFX (padrão Satanon)**: instanciar SEM parent; `VFXAutoDestroy` (`Assets/Molimo/Scripts/World/VFX/`) ou `IVfxPlayback`; loop OFF forçado.
6. **Animation Events nos .anim**: bloco `m_Events` com `functionName`; `objectReferenceParameter` aceita SoundData.
7. **Janela Animator aberta + git pull = NRE** no `ParameterControllerView` → Reimport do controller.
8. **Verificar sempre** após updates do utilizador: fileIDs/componentes nossos na Level_01, eventos nos clips reeditados, e wiring de campos prefab (o P1 nasceu de um update destes).
9. Validar sempre: braces/parens dos scripts, unicidade de fileIDs, guids dos metas, refs na cena — antes do commit.
10. **Build**: `ProjectSettings/EditorBuildSettings.asset` tem as 4 cenas (Prologue → Core → Level_01 → Level_02), todas enabled.

---

## 7. PENDÊNCIAS / PRÓXIMOS PASSOS

### Imediatos (desta auditoria)
1. **Corrigir o P1** — `indicatorPrefab` do `ZakarTelegraphDirector` na Level_01 → `Indicator.prefab` (drag manual do utilizador OU correção YAML nossa).
2. **Limpar P2/P3/P4** — apagar `Assets/_Recovery/`, `ZakarClone___.prefab`, `.megaignore`.
3. **Fechar o PR #109** (redundante — o EditorBuildSettings correto já está no PR #106).

### Mãos do utilizador (manuais, avisados no GUIA)
4. **BoxCollider trigger na lâmina da espada** do Zakar (a hitbox no osso sem collider não tem volume).
5. **Criar os clips novos** `Z_Attack_02.anim` / `Z_Combo_01.anim` / `Z_Combo_02.anim` e arrastar aos estados placeholder; idealmente clip próprio para Z_CloneSiege (hoje usa Z_Command).
6. Timing dos Animation Events nos clips (valores normalizados = estimativas).

### Na fila (sugeridos)
7. **Fases/vida por limite** (ex.: enfurecer <50%) — nunca implementado.
8. **Áudios restantes**: sons de impacto dos telegraphs/dash no ambiente; revisão geral de mixagem.
9. **Merge do PR #106 → main** (quando o utilizador pedir) — antecede o passo 10.
10. **Auditoria de performance URP** (jogo pesado fora de 16:9 — player escorrega): oferta antiga, não resolvida.
11. Verificar SoundData próprios para os eventos swoosh dos novos clips (hoje apontam ao `sd_sfx_zak_swoosh_01`).
12. Limpeza de `Debug.Log` (262 ocorrências) antes de builds de teste.

---

## 8. FLUXO DE TRABALHO ACORDADO
1. Ler `RELATORIO_GERAL.md` + `GUIA_SETUP_ZAKAR.txt` + últimos commits do utilizador.
2. `git pull --ff-only` na `molimo_edition_2026`; confirmar working tree limpa.
3. Investigar ANTES de editar (padrão: causa raiz primeiro — todos os grandes fixes foram de causa raiz).
4. Editar; validar (braces/parens, YAML, fileIDs); atualizar o GUIA; **commit PT-PT descritivo**; push para `molimo_edition_2026` (PR #106 in-place).
5. Reportar: o que mudou, o que é manual para o utilizador, e propor o próximo passo.
