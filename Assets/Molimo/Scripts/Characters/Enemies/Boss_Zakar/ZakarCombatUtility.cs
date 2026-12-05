using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Utilitários de combate do Zakar — partilhados pelo boss e pelos clones de cerco.
    /// Dano ao player é aplicado por zona (OverlapSphere + PlayerHealth), igual ao resto dos inimigos.
    /// </summary>
    internal static class ZakarCombatUtility
    {
        private static readonly Collider[] Buffer = new Collider[8];

        public static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            return Flat(a - b).magnitude;
        }

        // Estilo retro: mesmo snap de 8 direções do Satanon (tabela idêntica).
        private static readonly Vector3[] EightDirections =
        {
            new Vector3(0f, 0f, 1f),
            new Vector3(1f, 0f, 1f).normalized,
            new Vector3(1f, 0f, 0f),
            new Vector3(1f, 0f, -1f).normalized,
            new Vector3(0f, 0f, -1f),
            new Vector3(-1f, 0f, -1f).normalized,
            new Vector3(-1f, 0f, 0f),
            new Vector3(-1f, 0f, 1f).normalized
        };

        /// <summary>Encaixa qualquer direção XZ na grade de 8 direções do jogo (N, NE, E, SE, S, SO, O, NO).</summary>
        public static Vector3 SnapToEightDirections(Vector3 direction)
        {
            Vector3 flat = Flat(direction);
            if (flat.sqrMagnitude < 0.0001f) return Vector3.zero;

            float angle = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            int index = Mathf.RoundToInt(angle / 45f);
            index = ((index % 8) + 8) % 8;
            return EightDirections[index];
        }

        /// <summary>Distância do ponto ao segmento AB (plano XZ) — usada pelos cortes em linha dos clones.</summary>
        public static float DistancePointToSegmentXZ(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 p = Flat(point);
            Vector3 ab = Flat(b - a);
            float lengthSq = ab.sqrMagnitude;
            if (lengthSq < 0.0001f) return FlatDistance(p, a);

            float t = Mathf.Clamp01(Vector3.Dot(Flat(p - a), ab) / lengthSq);
            return FlatDistance(p, a + ab * t);
        }

        /// <summary>
        /// Aplica dano ao PlayerHealth dentro do raio (plano XZ). Devolve true se acertou alguém.
        /// O hitbox real é a zona do telegraph no momento do impacto — esquiva é posicional, justa e legível.
        /// isHeavy: true = mesmo em block causa Knockdown (dano reduzido); false = block anula o golpe.
        /// </summary>
        public static bool DamagePlayerNear(Vector3 point, float radius, float damage, GameObject source, int playerMask, bool isHeavy = false)
        {
            if (damage <= 0f) return false;

            int count = Physics.OverlapSphereNonAlloc(point, radius, Buffer, playerMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                PlayerHealth health = Buffer[i] != null ? Buffer[i].GetComponentInParent<PlayerHealth>() : null;
                if (health == null) continue;

                bool wasBlocking = health.IsBlocking;
                health.TakeDamage(damage, source, isHeavy);

                // Impacto no escudo (VFX/SFX/shake) quando o golpe é bloqueado — o Zakar
                // não usa EnemyWeaponHitbox, por isso o feedback é disparado aqui.
                if (wasBlocking && health.GetComponentInChildren<ShieldFeedbackController>() is ShieldFeedbackController shield)
                    shield.PlayBlockedImpact(point);

                return true;
            }
            return false;
        }
    }
}
