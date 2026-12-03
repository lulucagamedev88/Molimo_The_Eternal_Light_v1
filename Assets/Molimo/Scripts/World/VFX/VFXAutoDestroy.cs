using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Destrói o GameObject do VFX quando a animação de partículas termina.
    /// Pensado para VFX de morte (ex.: almas a voar para o céu): o prefab é instanciado
    /// SEM parent no mundo, sobrevive à destruição do inimigo e limpa-se sozinho.
    /// </summary>
    public class VFXAutoDestroy : MonoBehaviour
    {
        [Header("Cleanup Settings")]
        [Tooltip("Tempo extra depois de a última partícula morrer (buffer de segurança).")]
        [SerializeField, Min(0f)] private float extraLifetime = 0.5f;

        [Tooltip("Fallback (segundos) usado quando o prefab não tem nenhum ParticleSystem " +
                 "ou quando algum deles está em loop (duração indeterminada).")]
        [SerializeField, Min(0.1f)] private float fallbackDuration = 6f;

        /// <summary>Duração total estimada (partículas + buffer). Válida após o Awake.</summary>
        public float LifetimeSeconds { get; private set; }

        private void Awake()
        {
            LifetimeSeconds = EstimateLifetime(gameObject, fallbackDuration) + extraLifetime;
        }

        private void OnEnable()
        {
            Destroy(gameObject, LifetimeSeconds);
        }

        /// <summary>Toca todos os ParticleSystems (replay limpo e idempotente — evita duplo play).</summary>
        public void Play()
        {
            ParticleSystem[] systems = GetComponentsInChildren<ParticleSystem>(true);

            for (int i = 0; i < systems.Length; i++)
            {
                systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                systems[i].Play(true);
            }
        }

        /// <summary>Duração estimada da animação de partículas do prefab (sem buffer). Estático para
        /// o inimigo poder agendar a própria destruição no mesmo instante em que o VFX é criado.</summary>
        public static float EstimateLifetime(GameObject vfxRoot, float fallback)
        {
            if (vfxRoot == null) return fallback;

            ParticleSystem[] systems = vfxRoot.GetComponentsInChildren<ParticleSystem>(true);
            if (systems == null || systems.Length == 0) return fallback;

            float longest = 0f;

            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem.MainModule main = systems[i].main;

                // Looping nunca "acaba" — usa o fallback para o VFX não ficar eternamente na cena.
                if (main.looping) return fallback;

                float startLifetime = Mathf.Max(main.startLifetime.constantMin, main.startLifetime.constantMax);
                longest = Mathf.Max(longest, main.duration + startLifetime);
            }

            return longest;
        }
    }
}
