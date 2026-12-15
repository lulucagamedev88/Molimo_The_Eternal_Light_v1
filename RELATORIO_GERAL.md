# RELATÓRIO GERAL — Molimo: A Luz Eterna
**Documento de continuidade** — lê este ficheiro ANTES de qualquer alteração. Última atualização: **auditoria extrema de 2026-12-12 + correções aplicadas**, após commit do utilizador `1718c72` (`molimo_upate_102712122026`).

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

## 3. AUDITORIA EXTREMA 2026-12-12 (estado `1718c72`) + CORREÇÕES APLICADAS

### ✅ Verificações que passaram limpas
- **`.meta` (1.470 ficheiros)**: 0 guids duplicados, 0 guids inválidos, 0 metas órfãs, 0 ficheiros sem meta, todas as pastas com folder-meta.
- **18.285 referências guid+fileID** validadas em cenas/prefabs/anims/mats.
- Scripts: braces/parens equilibrados; namespace 106/106; sem `Camera.main` em `Update`.
- `manifest.json` ↔ `packages-lock.json` consistentes; PC/Mobile RPAssets existem e ligados; layers ok (`m_Bits: 8` = layer "Player", alvo correto das hitboxes); EditorBuildSettings com as 4 cenas.
- Falsos positivos descartados: guids built-in, scripts URP/ugui/TMP/Cinemachine nos Volume Profiles e Renderer Assets (`a79441f3`=UniversalAdditionalCameraData, `dc42784c`=GraphicRaycaster, `0cd44c`=CanvasScaler), fileIDs de FBX binários e de prefabs aninhados.

### 🔴 Problemas reais encontrados
1. **Material renomeado fora da Unity** (`f58b084`): `M_Shadow Variant.mat` (guid `c638d15f...`) → `BG/M_Floor_01.mat` (guid `7e6c46c5...`) e `M_Tree_BG.mat` → `BG/M_Butte_01.mat` — cenas com refs ao guid antigo.
2. **Assets movidos para `Assets/ThirdParty/` (ignorado) ou apagados, com refs vivas**: LLC_VFX_Rain (~150 refs), `Tree_BG_01.prefab` (42 refs), sprites Clouds (~44 refs), `SlashMesh_00.fbx`/NamuFX (11 refs), meshes de ambiente (~100 refs), textura nunca versionada (`98c3d568` em 3 materiais VFX).
3. **Script `SimplifiedDynamicBone` (AtivusStudio) nunca versionado** — 15 componentes com dados serializados (Core 6, Level_01 3, `ZakarClone.prefab` 3). Funciona na máquina do utilizador; **falta num clone fresco**. NÃO criar stub (conflito de classe na máquina dele).
4. **Renderer Features em falta no repo**: `SilhouetteFeature`/`SilhouetteRendererFeature` (`MolimoByRodrigoLuluca`) referenciados por `PC_Renderer`, `PC_Renderer_Silhouette`, `Mobile_Renderer` — só `ClearDepthFeature.cs` está versionado.

### ✅ CORREÇÕES APLICADAS (nesta ronda)
- **204 refs re-wired**: guid `c638d15f...` → `7e6c46c5...` (M_Floor_01.mat) em Level_01 + Prologue (cadeia de renome validada no git).
- **P1 corrigido**: `ZakarTelegraphDirector.indicatorPrefab` na Level_01 → `Indicator.prefab` (root `1738992347367744274`, guid `f068796c...`).
- **Limpezas**: apagados `Assets/_Recovery/` (2 cenas de crash-recovery, ~150k linhas), `ZakarClone___.prefab` (+meta) e `.megaignore`.
- **Instância obsoleta de `Tree_BG_01.prefab` removida das cenas** (Level_01 + Prologue): o prefab-fonte era o FBX reaproveitado como `Kankropt.fbx` e apagado no cleanup — era 1 "Missing Prefab" por cena. Decisão: remover as instâncias (não ressuscitar o modelo). Remoção validada (0 refs penduradas, 0 filhos dangling).
- **Decisão consciente**: NÃO re-wire das sprites Clouds → `Tex_Floor_01` (foi substituição de conteúdo, não renome; restaurar do git se as nuvens voltarem).

### ⚠️ Fica pendente (decisão do utilizador)
- **Política ThirdParty**: versionar ou não os packs usados (LLC_VFX_Rain, NamuFX, SimplifiedDynamicBone) — até lá, **o repo não é auto-suficiente num clone fresco**.
- **`SilhouetteFeature`/`SilhouetteRendererFeature`**: copiar os .cs (+ metas com os guids atuais!) para `Assets/Molimo/Scripts/Core/Camera/Silhoutte/` e commitar.
- **Sprites Clouds** (~44 refs, `m_Sprite`): restaurar do histórico (`git checkout f58b084^ -- <path>`) ou limpar as refs — decisão do utilizador (as texturas foram substituídas pela nova BG em `f58b084`).
- **PR #109**: fechar (redundante).

---

## 3.a AUDITORIA COMPLETA 2026-12-12 (primeira ronda)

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

### 🔴 Problemas da primeira ronda — RESOLVIDOS na auditoria extrema (ver secção 3)
P1 (indicatorPrefab), P2 (_Recovery), P3 (ZakarClone___) e P4 (.megaignore) foram corrigidos. Restam: 262 chamadas `Debug.Log` a limpar antes de builds de teste; atenção ao nome dos commits `molimo_update_HHMMDDMMYYYY`.

---

## 4. ARQUITETURA DO ZAKAR (estado final)

### Scripts (`Assets/Molimo/Scripts/Characters/Enemies/Boss_Zakar/`)
- **`ZakarBossController.cs`** — único script do boss (+ `ZakarFacingMode` enum, `ZakarCombatUtility` internal, **`ZakarAttackSetup`** [Serializable]). Implementa `IDamageable, IEnemyHealthUI`. Tudo no FixedUpdate.
  - **Ataques em LISTA configurável** (`attacks: List<ZakarAttackSetup>`): `enabled` + `triggerName` + `cooldown` + `range`. Padrão: Attack_01/Attack_02 (2.5 s, 3.2 m), Attack_03/Combo_02 (4 s, 3.6 m), Combo_All OFF (opcional).
  - Ataques fortes: Telegraphs + TwinRush (24 m/s, 0.4 s, cooldown 8 s, range 3.5–9 m) + CloneSiege (cooldown 18 s, threshold 70% de vida).
  - Ghost Trail determinístico no dash: `ghostTrail.SpawnGhostNow()` a cada 0.03 s dentro do passo de física.
  - Sons: `hitImpactSounds`/`hurtVoiceSounds`/`commandVoiceSounds`/`attackSwooshSounds`/`twinRushSounds`/`summonSounds`.
  - VFX/loot: `bloodHitVfx`, `vfxDied`, `lootDropper`.
- **`ZakarAnimationEventRelay.cs`** — ponte Animation Events → hitboxes + som: `HitEnable/HitDisable`, `KickEnable/KickDisable`, `AttackEnd`, `PlaySwooshSound()` (2 overloads).
- **`ZakarCloneSiege.cs`** — cerco cíclico: centro fixo, slots círculo, ciclo um-por-um (telegraph 0.5 s → investida A→B 24 m/s ininterrupta com hitbox aberta). Na branch de refactor, o Player mantém controlo e pode esquivar-se; o centro de ataque permanece ancorado à posição capturada na invocação. Campo `clonePrefab` é do tipo **`ZakarClone`** (componente).
- **`ZakarClone.cs`** — clone do pool: `telegraphTrigger "Kick"`, `strikeTriggers ["Attack_01","DashAtack","Kick"]` (aleatório por golpe), hitbox → `TriggerKnockdown()` no Player. O prefab novo tem **3x `EnemyWeaponHitbox`** (25 dano, layer 8) + GhostTrail + ShadowController + CinemachineImpulseSource.
- **`ZakarTelegraphDirector.cs`** — pool de indicadores; `ShowDisc/ShowLine/ShowPattern`; campo `indicatorPrefab` → `Indicator.prefab` (corrigido na auditoria extrema).
- **`ZakarGeometricPattern.cs`** — formas dos slots (Circle/Star/Hexagon/Diamond/Spiral).
- **`GUIA_SETUP_ZAKAR.txt`** — guia completo em 12 secções (SEMPRE atualizar após mudanças).
- **`ZakarBossHealthBarUI.cs`** (em `Scripts/UI/HUD`) — barra do boss na Core.

### Animator (`ZakarAnimController.controller`)
- Parâmetros: Velocity(float), Walk(bool), **Triggers**: Hurt, Death, Command, Attack_01, Attack_02, Attack_03, Combo_02, Combo_All, Kick, TwinRush, CloneSiege, DashAtack.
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

### Sistema de som da Kim (`d3e1a17` → commit de som) — INSTALADO
- **Conclusão da investigação**: os AnimationEvents já estavam TODOS nos clips usados pelo `Player_Base_Controller.controller` (Voice nos `K_Attack01/02` + `K_Combo01_1..4`, Step na locomoção, Block/Respawn/Hurt/Death) — **nenhum evento novo foi necessário**.
- O único gap era wiring na cena: `PlayerSoundController` na Core (GO `976523132`) tinha `voiceSounds: []` e `respawnSounds: []` — os eventos tocavam em silêncio. Corrigido: `voiceSounds` = 5× `old/sd_voice_combate_player_01..05.asset`; `respawnSounds` = `old/sd_respawn_player_01.asset` (todos com clip atribuído, verificado).
- Restante já ligado de antes: step/stepGrass/jump/roll/block/climb/hurt/death/heal; `WeaponHitBox.swingSounds`/`swordImpactSounds` ligados (swing via evento `PlaySwingSound` nos clips; `clashSounds: []` é escolha atual do utilizador — o clash passa pelo SwordImpact).

- **Migração de som concluída (`old/` apagada)**: novos SoundData criados — `SD_SFX_Heal/` (NOVA pasta): `sd_player_heal_01..03` (healpell_01..03, vol 0.05 pitch 1.2) e `sd_player_charge_energy_01..03` (SoulEnergy01..03, vol 0.1); `SD_SFX_Voice/`: `sd_player_voice_combat_01/02` (sfx_female_grunt_01/09, vol 0.1 pitch 1.3) e `sd_player_respawn_01`; `SD_SFX_Foley/`: `sd_player_climb_01`. Climb e respawn moveram-se com `git mv` (guids preservados — respawnSounds/climbSounds na cena nem precisaram de re-wire). Re-wired: `healSounds`/`readyToHealSounds` (Core+Prologue, 3 variações cada), `voiceSounds` (Core, 2 variações) e o evento `PlaySoundCategory` no `Combat_Attack3.anim`. Nota: a variedade de voz de combate baixou de 5 para 2 (só há 2 grunts femininos versionados — o clip do climb antigo (`fcbb5c4d...`) nunca foi versionado; se o som de climb estiver mudo num clone fresco, é isso).
- **Pendência menor pré-existente (não é do som)**: `CinemachineImpulseListener` na Core (linha ~78294) tem `m_SecondaryNoise: {guid: 69ce8388f6785dd4c8c39915efece2f4}` sem asset no repo — perfil de noise do Cinemachine introduzido no `27b31824`. Verificar no Editor: se mostrar Missing, atribuir um perfil ou limpar o campo.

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

### Imediatos (da auditoria extrema)
1. **Versionar scripts em falta**: `SilhouetteFeature`/`SilhouetteRendererFeature` (do Utilizador, na máquina dele) e decidir política para `SimplifiedDynamicBone` + packs ThirdParty — até lá o repo não é auto-suficiente.
2. **Sprites Clouds (~44 refs)**: restaurar do histórico ou limpar refs.
3. ~~Fechar o PR #109~~ — **FECHADO** (comentado; o EditorBuildSettings correto já está no PR #106).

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


---

## 4.a REFACTOR DO ZAKAR — branch `refactor/zakar-combat-rework`

Estado da intervenção: alterações aplicadas diretamente nesta branch, criada a
partir de `molimo_edition_2026`. As branches de origem e `main` não foram
alteradas por esta intervenção.

### Correções aplicadas
- `ZakarBossController.OnDisable()`: cleanup centralizado e idempotente.
  Interrompe coroutines, devolve clones ao pool, aborta burrow, restaura
  colliders/Rigidbody, liberta a âncora, destrói o círculo de invocação,
  fecha hitboxes e limpa estados de ataque/reposicionamento.
- `ZakarCloneSiege`: o Player mantém movimento durante a invocação,
  emergência, telegraph e intervalos; o freeze horizontal só é aplicado durante
  a investida real de cada clone e é libertado no fim/interrupção do golpe.
- `ZakarClone.OnCloneHit()`: evita knockdown adicional quando o Player está a
  bloquear. Ataques pesados continuam a usar a regra central de
  `PlayerHealth.TakeDamage`.
- `EnemyWeaponHitbox`: colliders próprios cacheados no Awake e deteção auxiliar
  convertida para `Physics.OverlapBoxNonAlloc` com buffer reutilizável.
- `ZakarBossHealthBarUI`: resolução periódica do boss e subscrição única dos
  eventos, suportando carregamento posterior/substituição do boss entre cenas.
- `ZakarCloneSiege.OnDestroy()`: destrói o contentor de pool independente para
  impedir objetos órfãos ao descarregar a cena.

### Limites da validação
A revisão foi estática através do conteúdo do repositório. Não foi possível
executar Unity 6.5, compilar o projeto, testar Play Mode, validar Animation
Events ou observar colisões reais. Estes testes continuam obrigatórios antes
de integrar a branch na linha principal.


### Refinamento adicional — controlo, defesa direcional e Clash
- O freeze horizontal foi recolocado exclusivamente em `ZakarCloneSiege.StrikeRoutine`,
  depois do telegraph e imediatamente antes da investida. `ReturnAll()` e
  `OnDestroy()` também libertam o Player, evitando locks presos em interrupções.
- O primeiro atacante que atinge o Player durante uma janela de block determina
  a direção do escudo. Ataques seguintes só são bloqueados dentro do arco frontal
  configurado em `PlayerShieldController`; ataques vindos de trás deixam de ser
  tratados como bloqueados.
- `PlayerHealth.WasLastHitBlocked` comunica o resultado efetivo do último impacto.
  Feedback do escudo e supressão de knockdown adicional dos clones usam esse
  resultado, em vez de consultar apenas se o botão de block estava ativo.
- `EnemyHeavyAttack` passou a permitir definir se o ataque atual pode iniciar
  Clash. O Kick do Zakar usa `allowClash: false`, e os dois lados do sistema
  (Player e Enemy) rejeitam o contacto dessa hitbox para Clash.
