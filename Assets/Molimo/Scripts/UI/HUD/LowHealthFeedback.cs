using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// LowHealthFeedback — "Alerta com Fade por Perigo".
    ///
    /// Diretor modular do alerta de HP baixo: calcula um nível de PERIGO (0-1)
    /// e alimenta os sistemas que já existem (vinheta + batimento do
    /// PlayerHealthVignetteController via SetDangerLevel, e a respiração ofegante
    /// opcional deste próprio componente).
    ///
    /// Regras:
    ///   1. HP <= Low Health Threshold (25%)  → o alerta pode ativar.
    ///   2. Em perigo = tomou dano há menos de Safe Window OU está perto do Boss
    ///      (distância XZ <= Boss Danger Radius). Enquanto em perigo, o nível
    ///      sobe com fade-in rápido (~0.5 s) — batimento + vinheta a fundo.
    ///   3. Fugir / afastar-se (janela expira e longe do Boss) → o nível desce
    ///      com fade-out suave e lento: batimento silencia, vinheta recua —
    ///      a vida NÃO regenera (isto é só feedback, não toca no HP).
    ///   4. Ainda com HP crítico fora de perigo → respiração ofegante sutil
    ///      (opcional) mantém a tensão sem cansar.
    ///   5. Voltar a tomar dano / aproximar-se do Boss → fade-in de novo,
    ///      sem cortes secos (tudo é MoveTowards/Lerp contínuo).
    ///
    /// SETUP (resumo): coloca este componente no MESMO GameObject do
    /// PlayerHealthVignetteController (Canvas do HUD). As referências
    /// auto-resolvem; a única atribuição manual recomendada é a
    /// Breathing Source (loop 2D). Ver o guia no fim do ficheiro.
    /// </summary>
    [DisallowMultipleComponent]
    public class LowHealthFeedback : MonoBehaviour
    {
        // ---------------------------------------------------------------
        // REFERÊNCIAS
        // ---------------------------------------------------------------

        [Header("Referências (auto-resolvidas se ficarem vazias)")]
        [Tooltip("PlayerHealth da Kim. Vazio = procurado na cena.")]
        [SerializeField] private PlayerHealth health;

        [Tooltip("Controlador da vinheta + batimento. Vazio = procurado na cena. " +
                 "O nível de perigo é entregue via SetDangerLevel() — NADA é duplicado.")]
        [SerializeField] private PlayerHealthVignetteController vignetteController;

        // ---------------------------------------------------------------
        // REGRAS DE PERIGO
        // ---------------------------------------------------------------

        [Header("Limiar de HP crítico")]
        [Tooltip("Abaixo desta fração de vida (0.25 = 25%) o alerta pode ativar.")]
        [SerializeField, Range(0.01f, 1f)] private float lowHealthThreshold = 0.25f;

        [Header("Janela de segurança pós-dano")]
        [Tooltip("Segundos SEM tomar dano para o perigo 'expirar' (4-5 s recomendado).")]
        [SerializeField, Min(0.5f)] private float safeWindowAfterDamage = 4.5f;

        [Header("Perigo por distância do Boss (OPCIONAL — OFF por defeito)")]
        [Tooltip("ON: também conta como perigo estar perto do Boss. OFF por defeito — " +
                 "a Player TEM de estar colada ao Boss para atacar, portanto a distância " +
                 "mantinha o coração a bater em loop infinito. O critério principal é " +
                 "a janela pós-dano.")]
        [SerializeField] private bool useBossDistanceDanger = false;
        [Tooltip("Transform do Boss. Vazio = usa o ZakarBossController da cena automaticamente.")]
        [SerializeField] private Transform bossTarget;
        [Tooltip("Distância XZ ao Boss que conta como 'em perigo' (só se useBossDistanceDanger = ON).")]
        [SerializeField, Min(0.5f)] private float bossDangerRadius = 3.5f;

        // ---------------------------------------------------------------
        // FADES
        // ---------------------------------------------------------------

        [Header("Fades do nível de perigo")]
        [Tooltip("Velocidade do fade-IN (quanto maior, mais rápido). 2 = ~0.5 s.")]
        [SerializeField, Min(0.05f)] private float fadeInSpeed = 2f;
        [Tooltip("Velocidade do fade-OUT — suave e lento para não cansar. 0.6 = ~1.7 s.")]
        [SerializeField, Min(0.05f)] private float fadeOutSpeed = 0.6f;

        // ---------------------------------------------------------------
        // RESPIRAÇÃO OFEGANTE (opcional — fora de perigo, HP crítico)
        // ---------------------------------------------------------------

        [Header("Respiração ofegante (opcional)")]
        [Tooltip("AudioSource em LOOP (2D) com o som de respiração. Vazio = sem respiração. " +
                 "Toca só quando o HP está crítico E o perigo já esvaneceu (tensão sem batimento).")]
        [SerializeField] private AudioSource breathingSource;
        [Tooltip("Volume máximo da respiração (bem baixo — é 'sussurro', não alarme).")]
        [SerializeField, Range(0f, 1f)] private float breathingMaxVolume = 0.35f;
        [Tooltip("Velocidade do fade da respiração (volume por segundo).")]
        [SerializeField, Min(0.05f)] private float breathingFadeSpeed = 0.8f;
        [Tooltip("Nível de perigo abaixo do qual a respiração pode soar (acima disso o batimento domina).")]
        [SerializeField, Range(0.05f, 1f)] private float breathingWhileDangerBelow = 0.5f;

        // ---------------------------------------------------------------
        // ESTADO RUNTIME
        // ---------------------------------------------------------------

        private float dangerLevel;          // 0..1 — nível de perigo suavizado
        private float timeSinceDamage = 999f;
        private float hpRatio = 1f;
        private bool  dying;

        /// <summary>Nível de perigo atual (0 = seguro, 1 = alerta total). Útil para HUD/áudio externos.</summary>
        public float DangerLevel => dangerLevel;
        /// <summary>True quando o HP está abaixo do limiar crítico (independente do perigo).</summary>
        public bool IsHpCritical => hpRatio <= lowHealthThreshold;

        // ---------------------------------------------------------------
        // CICLO
        // ---------------------------------------------------------------

        private void Awake()
        {
            if (!Application.isPlaying) return;

            if (health == null) health = FindAnyObjectByType<PlayerHealth>();
            if (health == null)
            {
                Debug.LogError("[LowHealthFeedback] PlayerHealth não encontrado na cena!", this);
                enabled = false;
                return;
            }

            if (vignetteController == null)
            {
                vignetteController = FindAnyObjectByType<PlayerHealthVignetteController>();
                if (vignetteController == null)
                    Debug.LogWarning("[LowHealthFeedback] PlayerHealthVignetteController não encontrado — o gate de perigo não vai chegar à vinheta/batimento. Coloca este componente no mesmo GameObject do HUD.", this);
            }
            if (bossTarget == null)
            {
                ZakarBossController boss = FindAnyObjectByType<ZakarBossController>();
                if (boss != null) bossTarget = boss.transform;
            }

            SetupBreathingSource();

            hpRatio = health.MaxHealth > 0f ? Mathf.Clamp01(health.CurrentHealth / health.MaxHealth) : 1f;

            // API pública também é alimentada pelos eventos da própria PlayerHealth —
            // quem usar o componente "à mão" (chamando UpdateHealth/OnPlayerDamaged)
            // funciona igual, porque os eventos só atualizam os mesmos valores.
            health.OnDamaged += HandleDamaged;
            health.OnHealthChanged += HandleHealthChanged;
            health.OnDeath += HandleDeath;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnDamaged -= HandleDamaged;
                health.OnHealthChanged -= HandleHealthChanged;
                health.OnDeath -= HandleDeath;
            }
        }

        private void Update()
        {
            if (health == null) return;

            timeSinceDamage += Time.deltaTime;

            // --- Regra do perigo (só com HP crítico) ---
            bool inDanger = false;
            if (!dying && hpRatio <= lowHealthThreshold)
            {
                // PERIGO = levou um hit há pouco tempo. Ponto: enquanto a Player
                // está a bater no Boss ela está SEMPRE a <3.5 m dele — a distância
                // como gatilho mantinha o coração em loop infinito. Por isso a
                // distância é opcional (useBossDistanceDanger, OFF por defeito).
                bool recentlyHit = timeSinceDamage < safeWindowAfterDamage;
                bool nearBoss = useBossDistanceDanger && bossTarget != null && health != null &&
                                FlatDistance(bossTarget.position, health.transform.position) <= bossDangerRadius;
                inDanger = recentlyHit || nearBoss;
            }

            // --- Fade suave (nunca corte seco): in rápido, out lento ---
            float target = inDanger ? 1f : 0f;
            float speed = target > dangerLevel ? fadeInSpeed : fadeOutSpeed;
            dangerLevel = Mathf.MoveTowards(dangerLevel, target, speed * Time.deltaTime);
            dangerLevel = Mathf.Clamp01(dangerLevel);

            // --- Entrega aos sistemas existentes ---
            if (vignetteController != null)
                vignetteController.SetDangerLevel(dangerLevel);

            UpdateBreathing();
        }

        // ---------------------------------------------------------------
        // API PÚBLICA (chamável por outros sistemas, ex.: HUD/combate)
        // ---------------------------------------------------------------

        /// <summary>Atualiza o HP monitorizado. Já é chamado automaticamente pelo
        /// evento OnHealthChanged — só precisas disto se dirigires o componente à mão.</summary>
        public void UpdateHealth(float current, float max)
        {
            hpRatio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        /// <summary>Marca "dano agora": reinicia a janela de segurança e faz o perigo
        /// voltar a subir. Já é chamado automaticamente pelo evento OnDamaged.</summary>
        public void OnPlayerDamaged()
        {
            timeSinceDamage = 0f;
        }

        /// <summary>Redefine o Boss alvo (ex.: novo encontro).</summary>
        public void SetBossTarget(Transform target)
        {
            bossTarget = target;
        }

        /// <summary>Corta o alerta com fade (morte/reset) — sem cortes secos.</summary>
        public void FadeOutAll()
        {
            dying = true;
        }

        // ---------------------------------------------------------------
        // INTERNO
        // ---------------------------------------------------------------

        private void HandleDamaged(float amount) => OnPlayerDamaged();
        private void HandleHealthChanged(float current, float max) => UpdateHealth(current, max);

        private void HandleDeath()
        {
            dying = true; // Update deixa o dangerLevel descer em fade até 0
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private void SetupBreathingSource()
        {
            if (breathingSource == null) return;
            breathingSource.playOnAwake = false;
            breathingSource.loop = true;
            breathingSource.spatialBlend = 0f; // 2D — é feedback de estado, não som de mundo
            breathingSource.volume = 0f;
        }

        private void UpdateBreathing()
        {
            if (breathingSource == null) return;

            // Respira só quando: HP crítico, vivo, e o perigo já esvaneceu
            // (enquanto o batimento domina, a respiração fica em silêncio).
            bool wantBreathing = !dying && hpRatio <= lowHealthThreshold && dangerLevel < breathingWhileDangerBelow;
            float targetVolume = wantBreathing ? breathingMaxVolume : 0f;

            float newVolume = Mathf.MoveTowards(breathingSource.volume, targetVolume, breathingFadeSpeed * Time.deltaTime);
            breathingSource.volume = newVolume;

            if (newVolume > 0.001f && !breathingSource.isPlaying)
                breathingSource.Play();
            else if (newVolume <= 0.001f && breathingSource.isPlaying)
                breathingSource.Stop(); // já está inaudível (volume 0) — sem corte audível
        }

        // ===============================================================
        // GUIA RÁPIDO DE SETUP (Inspector)
        // ===============================================================
        //
        // 1. HUD → seleciona o GameObject que tem o PlayerHealthVignetteController
        //    (Canvas do HUD) e clica "Add Component" → Low Health Feedback.
        // 2. Referências (auto-resolvidas, só confirma):
        //       - Health: PlayerHealth da Kim.
        //       - Vignette Controller: o PlayerHealthVignetteController do mesmo objeto.
        //       - Boss Target: deixa VAZIO → apanha o Zakar da cena sozinho.
        // 3. Respiração (opcional): cria um AudioSource no mesmo objeto (ou filho do
        //    Canvas), marca LOOP, arrasta o clip de respiração ofegante e liga-o em
        //    "Breathing Source". Volume máximo sugerido: 0.3-0.4.
        // 4. Ajusta no Inspector: Low Health Threshold (0.25), Safe Window (4.5 s),
        //    Boss Danger Radius (8 m), Fade In (2 ≈ 0.5 s), Fade Out (0.6 ≈ 1.7 s).
        // 5. NADA mais: o PlayerHealthVignetteController continua dono da vinheta e
        //    do batimento — este componente só diz "quanto perigo há agora".
        //
        // API para outros scripts:
        //   feedback.UpdateHealth(current, max);  // dirigir à mão (opcional)
        //   feedback.OnPlayerDamaged();           // marcar dano (opcional)
        //   feedback.DangerLevel;                 // 0..1 para HUD/áudio externos
        // ===============================================================
    }
}
