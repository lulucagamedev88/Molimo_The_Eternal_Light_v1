using System.Collections;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// VFX de sangue pixel art: burst de gotas one-shot + mancha que fica no chão.
    /// A mancha nasce onde as gotas caem (raycast para baixo) e o prefab inteiro
    /// se destrói passado o tempo total (10s por omissão), com fade curto no fim.
    /// </summary>
    public class BloodStainVFX : MonoBehaviour, IVfxPlayback
    {
        [Header("Lifetime")]
        [Tooltip("Tempo total de vida do VFX (gotas + mancha) antes de ser destruído.")]
        [SerializeField, Min(1f)] private float totalLifetime = 10f;

        [Tooltip("Espera antes de colocar a mancha (as gotas caem primeiro).")]
        [SerializeField, Min(0f)] private float stainDelay = 0.35f;

        [Tooltip("Duração do fade da mancha no fim da vida (0 = desaparece sem fade).")]
        [SerializeField, Min(0f)] private float fadeDuration = 0.75f;

        [Header("Ground Stain")]
        [Tooltip("Transform da mancha (quad). Se nulo, procura um filho chamado 'BloodStain'.")]
        [SerializeField] private Transform stain;

        [Tooltip("Distância máxima do raycast para baixo à procura do chão.")]
        [SerializeField, Min(0.1f)] private float maxGroundDistance = 4f;

        [Tooltip("Offset acima do chão para evitar z-fighting.")]
        [SerializeField, Min(0f)] private float groundOffset = 0.02f;

        [Tooltip("Camadas consideradas como chão pelo raycast.")]
        [SerializeField] private LayerMask groundMask = ~0;

        [Tooltip("Escala aleatória da mancha (mín/máx) para variar entre hits.")]
        [SerializeField, Min(0.1f)] private float stainScaleMin = 0.7f;
        [SerializeField, Min(0.1f)] private float stainScaleMax = 1.15f;

        private static readonly int StainColorId = Shader.PropertyToID("_BaseColor");

        private MaterialPropertyBlock stainPropertyBlock;
        private Renderer stainRenderer;
        private Vector3 stainBaseScale;
        private Color stainBaseColor;
        private bool played;

        private void Awake()
        {
            stainPropertyBlock = new MaterialPropertyBlock();
            ResolveStain();
        }

        private void Start()
        {
            if (!played)
                Play();
        }

        public void Play()
        {
            if (played) return;
            played = true;

            ParticleSystem[] systems = GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                systems[i].Play(true);
            }

            StartCoroutine(SpawnStainAndExpire());
        }

        private IEnumerator SpawnStainAndExpire()
        {
            if (stainDelay > 0f)
                yield return new WaitForSeconds(stainDelay);

            if (stain != null && Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down,
                    out RaycastHit hit, maxGroundDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                stain.SetPositionAndRotation(
                    hit.point + hit.normal * groundOffset,
                    Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(90f, 0f, 0f));

                float scale = Random.Range(stainScaleMin, stainScaleMax);
                stain.localScale = stainBaseScale * scale;

                stain.gameObject.SetActive(true);
            }

            float visibleTime = totalLifetime - stainDelay - fadeDuration;
            if (visibleTime > 0f)
                yield return new WaitForSeconds(visibleTime);

            if (fadeDuration > 0f && stain != null && stainRenderer != null)
                yield return FadeStain();

            Destroy(gameObject);
        }

        private IEnumerator FadeStain()
        {
            stainRenderer.GetPropertyBlock(stainPropertyBlock);
            Color faded = stainBaseColor;

            for (float elapsed = 0f; elapsed < fadeDuration; elapsed += Time.deltaTime)
            {
                faded.a = stainBaseColor.a * (1f - Mathf.Clamp01(elapsed / fadeDuration));
                stainPropertyBlock.SetColor(StainColorId, faded);
                stainRenderer.SetPropertyBlock(stainPropertyBlock);
                yield return null;
            }
        }

        private void ResolveStain()
        {
            if (stain == null)
            {
                Transform child = transform.Find("BloodStain");
                if (child != null)
                    stain = child;
            }

            if (stain == null) return;

            stainBaseScale = stain.localScale;
            stainRenderer = stain.GetComponentInChildren<Renderer>();
            stainBaseColor = Color.white;

            if (stainRenderer != null && stainRenderer.sharedMaterial != null &&
                stainRenderer.sharedMaterial.HasProperty(StainColorId))
                stainBaseColor = stainRenderer.sharedMaterial.GetColor(StainColorId);
        }
    }
}
