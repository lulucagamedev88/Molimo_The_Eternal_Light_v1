using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// LowHealthFeedback — pulsar de HP crítico por TEMPO desde o último hit.
    ///
    /// Regras (SEM qualquer lógica de distância ao inimigo):
    ///   1. ATIVAÇÃO IMEDIATA: hit recebido com HP <= criticalThreshold (25%) →
    ///      o pulsar (vinheta + batimento) sobe JÁ ao máximo.
    ///   2. Manter: outro hit reinicia a contagem e mantém o pulsar no máximo
    ///      (a vida está no limite).
    ///   3. EXPIRAÇÃO: sem novos hits durante pulseDurationAfterHit (3 s) →
    ///      o pulsar desce com fade-out suave (Mathf.MoveTowards, sem corte seco).
    ///      A vida NÃO regenera — isto é só feedback.
    ///   4. REATIVAÇÃO: novo hit com HP ainda crítico → pulsar volta imediatamente.
    ///
    /// Integração: alimenta o PlayerHealthVignetteController existente via
    /// SetDangerLevel() — nada de vinheta/áudio duplicados. Os eventos do
    /// PlayerHealth (OnDamaged / OnHealthChanged / OnDeath) alimentam este
    /// componente automaticamente; os métodos públicos existem para dirigir à mão.
    /// </summary>
    [DisallowMultipleComponent]
    public class LowHealthFeedback : MonoBehaviour
    {
        // ---------------------------------------------------------------
        // REFERÊNCIAS (auto-resolvidas se ficarem vazias)
        // ---------------------------------------------------------------

        [Header("Referências (auto-resolvidas se ficarem vazias)")]
        [Tooltip("PlayerHealth da Kim. Vazio = procurado na cena.")]
        [SerializeField] private PlayerHealth health;

        [Tooltip("Controlador da vinheta + batimento. Vazio = procurado na cena. " +
                 "O nível do pulsar é entregue via SetDangerLevel() — NADA é duplicado.")]
        [SerializeField] private PlayerHealthVignetteController vignetteController;

        // ---------------------------------------------------------------
        // REGRAS DO PULSAR
        // ---------------------------------------------------------------

        [Header("Regras do pulsar")]
        [Tooltip("Fração de vida abaixo da qual o pulsar pode ativar (0.25 = 25%).")]
        [SerializeField, Range(0.01f, 1f)] private float criticalThreshold = 0.25f;

        [Tooltip("Segundos sem levar dano para o pulsar expirar (a partir do ÚLTIMO hit).")]
        [SerializeField, Min(0.5f)] private float pulseDurationAfterHit = 3f;

        [Tooltip("Velocidade do fade-OUT quando os segundos expiram (volume/intensidade por " +
                 "segundo). 0.6 = descida suave ~1.7 s, sem corte seco. A SUBIDA é imediata.")]
        [SerializeField, Min(0.05f)] private float fadeSpeed = 0.6f;

        // ---------------------------------------------------------------
        // RESPIRAÇÃO OFEGANTE (opcional — HP crítico fora do pulsar)
        // ---------------------------------------------------------------

        [Header("Respiração ofegante (opcional)")]
        [Tooltip("AudioSource em LOOP (2D) com som de respiração. Vazio = sem respiração. " +
                 "Toca só com HP crítico e pulsar já expirado (tensão sem cansar).")]
        [SerializeField] private AudioSource breathingSource;
        [Tooltip("Volume máximo da respiração (sussurro, não alarme).")]
        [SerializeField, Range(0f, 1f)] private float breathingMaxVolume = 0.35f;
        [Tooltip("Velocidade do fade da respiração (volume por segundo).")]
        [SerializeField, Min(0.05f)] private float breathingFadeSpeed = 0.8f;
        [Tooltip("Nível do pulsar abaixo do qual a respiração pode soar (durante o pulsar, o batimento domina).")]
        [SerializeField, Range(0.05f, 1f)] private float breathingWhilePulseBelow = 0.5f;

        // ---------------------------------------------------------------
        // ESTADO RUNTIME
        // ---------------------------------------------------------------

        private float pulseLevel;        // 0..1 — intensidade atual do pulsar
        private float timeSinceHit = 999f;
        private float hpRatio = 1f;
        private bool  dying;

        /// <summary>Intensidade atual do pulsar (0 = calado, 1 = a fundo).</summary>
        public float DangerLevel => pulseLevel;
        /// <summary>True quando o HP está abaixo do limiar crítico.</summary>
        public bool IsHpCritical => hpRatio <= criticalThreshold;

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
                    Debug.LogWarning("[LowHealthFeedback] PlayerHealthVignetteController não encontrado — o pulsar não vai chegar à vinheta/batimento.", this);
            }

            SetupBreathingSource();

            hpRatio = health.MaxHealth > 0f ? Mathf.Clamp01(health.CurrentHealth / health.MaxHealth) : 1f;

            // Eventos da PlayerHealth alimentam o componente automaticamente.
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

            timeSinceHit += Time.deltaTime;

            // Pulsar ativo = HP crítico E ainda dentro da janela desde o último hit.
            bool pulseActive = !dying && hpRatio <= criticalThreshold && timeSinceHit < pulseDurationAfterHit;

            if (pulseActive)
            {
                // ATIVAÇÃO IMEDIATA: no hit o pulsar sobe já ao máximo (sem subida lenta).
                pulseLevel = 1f;
            }
            else if (pulseLevel > 0f)
            {
                // EXPIRAÇÃO: descida suave, sem corte seco.
                pulseLevel = Mathf.MoveTowards(pulseLevel, 0f, fadeSpeed * Time.deltaTime);
            }

            if (vignetteController != null)
                vignetteController.SetDangerLevel(pulseLevel);

            UpdateBreathing();
        }

        // ---------------------------------------------------------------
        // API PÚBLICA (já chamada automaticamente pelos eventos do PlayerHealth)
        // ---------------------------------------------------------------

        /// <summary>Atualiza o HP monitorizado (chamado pelo evento OnHealthChanged;
        /// disponível para dirigir o componente à mão).</summary>
        public void UpdateHealth(float current, float max)
        {
            hpRatio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        /// <summary>Regista um hit: reinicia a contagem e liga o pulsar IMEDIATAMENTE
        /// se o HP estiver crítico (chamado pelo evento OnDamaged).</summary>
        public void OnPlayerDamaged()
        {
            timeSinceHit = 0f;
            if (!dying && hpRatio <= criticalThreshold)
            {
                pulseLevel = 1f; // ativação imediata — sem subida lenta

                // Atualiza o controlador no próprio evento de dano, sem esperar
                // pela ordem de execução do Update entre os dois componentes.
                if (vignetteController != null)
                    vignetteController.SetDangerLevel(pulseLevel);
            }
        }

        /// <summary>Alias de OnPlayerDamaged para outros sistemas.</summary>
        public void RegisterHit() => OnPlayerDamaged();

        /// <summary>Desliga o pulsar com fade (morte/reset) — sem cortes secos.</summary>
        public void FadeOutAll()
        {
            dying = true;
        }

        // ---------------------------------------------------------------
        // INTERNO
        // ---------------------------------------------------------------

        private void HandleDamaged(float amount)
        {
            // PlayerHealth atualiza CurrentHealth antes de disparar OnDamaged.
            // Ler o valor diretamente evita avaliar o HP antigo (OnHealthChanged
            // é emitido depois de OnDamaged em TakeDamage).
            if (health != null)
                UpdateHealth(health.CurrentHealth, health.MaxHealth);

            OnPlayerDamaged();
        }

        private void HandleHealthChanged(float current, float max)
        {
            UpdateHealth(current, max);

            // Permite reativar o feedback depois de revive/reset.
            if (current > 0f && dying)
            {
                dying = false;
                timeSinceHit = 999f;
                pulseLevel = 0f;
            }
        }

        private void HandleDeath()
        {
            dying = true; // o Update desce o pulsLevel em fade até 0
        }

        private void SetupBreathingSource()
        {
            if (breathingSource == null) return;
            breathingSource.playOnAwake = false;
            breathingSource.loop = true;
            breathingSource.spatialBlend = 0f; // 2D — feedback de estado, não som de mundo
            breathingSource.volume = 0f;
        }

        private void UpdateBreathing()
        {
            if (breathingSource == null) return;

            // Respira só com HP crítico, viva e pulsar já esvanecido
            // (enquanto o batimento domina, a respiração fica em silêncio).
            bool wantBreathing = !dying && hpRatio <= criticalThreshold && pulseLevel < breathingWhilePulseBelow;
            float targetVolume = wantBreathing ? breathingMaxVolume : 0f;

            float newVolume = Mathf.MoveTowards(breathingSource.volume, targetVolume, breathingFadeSpeed * Time.deltaTime);
            breathingSource.volume = newVolume;

            if (newVolume > 0.001f && !breathingSource.isPlaying)
                breathingSource.Play();
            else if (newVolume <= 0.001f && breathingSource.isPlaying)
                breathingSource.Stop(); // já está inaudível (volume 0) — sem corte audível
        }

        // ===============================================================
        // GUIA RÁPIDO (Inspector)
        // ===============================================================
        //
        // 1. HUD → GameObject do PlayerHealthVignetteController → Add Component →
        //    Low Health Feedback (se ainda não estiver; o controller também o
        //    adiciona sozinho em Play).
        // 2. Referências auto-resolvem (Health + Vignette Controller). NADA de
        //    Boss/Transform para arrastar — a distância foi removida por design.
        // 3. Respiração (opcional): AudioSource em LOOP 2D com o clip de respiração
        //    ofegante → arrasta para "Breathing Source". Volume sugerido 0.3-0.4.
        // 4. Ajusta: Critical Threshold (0.25), Pulse Duration After Hit (3 s),
        //    Fade Speed (0.6 = saída suave ~1.7 s).
        //
        // Chamadas públicas (opcional — os eventos do PlayerHealth já fazem tudo):
        //   feedback.UpdateHealth(current, max);   // dirigir o HP à mão
        //   feedback.OnPlayerDamaged();            // = RegisterHit()
        //   feedback.DangerLevel;                  // 0..1 para HUD/áudio externos
        // ===============================================================
    }
}
