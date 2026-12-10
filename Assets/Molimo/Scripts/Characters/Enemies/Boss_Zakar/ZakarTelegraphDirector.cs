using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Telegraphs visuais do Zakar com Object Pooling. Um único prefab (ex.: Quad com material
    /// unlit transparente) serve anéis, zonas e linhas: o código posiciona, escala e roda no plano XZ.
    /// Cada indicador devolve-se ao pool quando o tempo acaba — zero alocação durante o combate.
    /// </summary>
    public class ZakarTelegraphDirector : MonoBehaviour
    {
        [Header("prefab do indicador")]
        [Tooltip("Prefab deitado no chão (ex.: Quad com material transparente). É escalado/rodado por código.")]
        [SerializeField] private GameObject indicatorPrefab;

        [Tooltip("Altura acima do solo onde os indicadores ficam (evita z-fighting).")]
        [SerializeField] private float groundOffset = 0.05f;

        [Header("pool")]
        [Tooltip("Tamanho inicial do pool (cresce automaticamente se precisar).")]
        [SerializeField] private int initialPoolSize = 16;

        [Tooltip("Fade-out no último terço do tempo (requer material com _Color).")]
        [SerializeField] private bool fadeOut = true;

        [Tooltip("Cor padrão dos telegraphs de ataque normal.")]
        [SerializeField] private Color defaultColor = new Color(1f, 0.25f, 0.15f, 0.55f);

        [Tooltip("Cor padrão dos telegraphs de combo (mais perigo = cor mais forte).")]
        [SerializeField] private Color comboColor = new Color(0.85f, 0.1f, 0.5f, 0.7f);

        private readonly Queue<GameObject> pool = new Queue<GameObject>();
        private Transform container;

        public Color DefaultColor => defaultColor;
        public Color ComboColor => comboColor;

        private void Awake()
        {
            container = new GameObject("TelegraphPool").transform;
            container.SetParent(transform, false);
            for (int i = 0; i < Mathf.Max(4, initialPoolSize); i++)
                pool.Enqueue(CreateIndicator());
        }

        /// <summary>Zona circular no chão (disc).</summary>
        public void ShowDisc(Vector3 center, float diameter, float duration, Color color)
        {
            ShowAt(center, diameter, diameter, 0f, duration, color);
        }

        public void ShowDisc(Vector3 center, float diameter, float duration)
        {
            ShowDisc(center, diameter, duration, defaultColor);
        }

        /// <summary>Linha de corte/dash de "from" a "to" com a largura indicada.</summary>
        public void ShowLine(Vector3 from, Vector3 to, float width, float duration, Color color)
        {
            Vector3 flat = ZakarCombatUtility.Flat(to - from);
            float length = flat.magnitude;
            if (length < 0.05f)
            {
                ShowDisc(from, width, duration, color);
                return;
            }

            float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            ShowAt((from + to) * 0.5f, width, length, yaw, duration, color);
        }

        public void ShowLine(Vector3 from, Vector3 to, float width, float duration)
        {
            ShowLine(from, to, width, duration, defaultColor);
        }

        /// <summary>Padrão geométrico completo — um indicador por ponto (círculo, estrela, hexágono...).</summary>
        public void ShowPattern(IReadOnlyList<Vector3> points, float pointDiameter, float duration, Color color)
        {
            for (int i = 0; i < points.Count; i++)
                ShowAt(points[i], pointDiameter, pointDiameter, 0f, duration, color);
        }

        public void ShowPattern(IReadOnlyList<Vector3> points, float pointDiameter, float duration)
        {
            ShowPattern(points, pointDiameter, duration, defaultColor);
        }

        private void ShowAt(Vector3 position, float scaleX, float scaleZ, float yawDeg, float duration, Color color)
        {
            if (indicatorPrefab == null || duration <= 0f) return;

            GameObject go = Rent();
            go.transform.SetPositionAndRotation(
                new Vector3(position.x, position.y + groundOffset, position.z),
                Quaternion.Euler(90f, yawDeg, 0f));
            go.transform.localScale = new Vector3(Mathf.Max(0.01f, scaleX), Mathf.Max(0.01f, scaleZ), 1f);

            if (go.TryGetComponent(out Renderer renderer))
                renderer.material.color = color;

            StartCoroutine(ReturnLater(go, duration));
        }

        private IEnumerator ReturnLater(GameObject go, float duration)
        {
            Renderer renderer = go.TryGetComponent(out Renderer r) ? r : null;
            float elapsed = 0f;
            float fadeStart = fadeOut ? duration * (2f / 3f) : float.MaxValue;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (renderer != null && elapsed >= fadeStart)
                {
                    float t = (elapsed - fadeStart) / Mathf.Max(0.001f, duration - fadeStart);
                    Color c = renderer.material.color;
                    c.a = Mathf.Lerp(c.a, 0f, t);
                    renderer.material.color = c;
                }
                yield return null;
            }

            Return(go);
        }

        private GameObject Rent()
        {
            if (pool.Count == 0) pool.Enqueue(CreateIndicator());
            GameObject go = pool.Dequeue();
            go.SetActive(true);
            return go;
        }

        private void Return(GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            pool.Enqueue(go);
        }

        private GameObject CreateIndicator()
        {
            GameObject go = indicatorPrefab != null ? Instantiate(indicatorPrefab, container) : new GameObject("Telegraph", typeof(MeshRenderer));
            go.transform.SetParent(container, false);
            go.SetActive(false);
            return go;
        }
    }
}
