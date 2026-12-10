using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Aplica a explosão aos fragmentos (debris) e destrói-os ao fim de lifeTime.
    /// Os prefabs de debris guardavam este componente com o GUID de um script
    /// perdido na reorganização do projeto — sem ele os debris nunca eram destruídos.
    /// </summary>
    public class DebrisExplosion : MonoBehaviour
    {
        [Header("settings of explosion")]
        [SerializeField] private float explosionForce = 10f;
        [SerializeField] private float explosionRadius = 3f;
        [SerializeField] private float upwardModifier = 1.5f;

        [Header("settings of time")]
        [SerializeField] private float lifeTime = 20f;

        private void Start()
        {
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb == null) rb = GetComponentInChildren<Rigidbody>();

            if (rb != null)
                rb.AddExplosionForce(explosionForce, transform.position, explosionRadius, upwardModifier, ForceMode.Impulse);

            Destroy(gameObject, lifeTime);
        }
    }
}
