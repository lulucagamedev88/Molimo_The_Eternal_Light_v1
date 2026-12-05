using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>Modo de facing do Zakar — mesma semântica do Satanon.</summary>
    public enum ZakarFacingMode
    {
        Directions8,
        Directions6,
        Directions2
    }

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

        // FACING: conjuntos de direções de olhar por modo (igual ao Satanon). O movimento usa sempre 8.
        private static readonly Vector3[] FacingDirections6 =
        {
            new Vector3(1f, 0f, 1f).normalized,
            new Vector3(1f, 0f, 0f),
            new Vector3(1f, 0f, -1f).normalized,
            new Vector3(-1f, 0f, -1f).normalized,
            new Vector3(-1f, 0f, 0f),
            new Vector3(-1f, 0f, 1f).normalized
        };

        private static readonly Vector3[] FacingDirections2 =
        {
            new Vector3(1f, 0f, 0f),
            new Vector3(-1f, 0f, 0f)
        };

        /// <summary>
        /// Encaixa uma direção XZ no modo de facing escolhido (igual ao Satanon):
        /// Directions8 = 45°; Directions6 = nunca olha N/S (cone vertical ±45° mantém o facing atual);
        /// Directions2 = só Este/Oeste (movimento vertical mantém o facing atual).
        /// </summary>
        public static Vector3 SnapToFacing(Vector3 direction, ZakarFacingMode mode, Vector3 currentFacing)
        {
            Vector3 flat = Flat(direction);
            if (flat.sqrMagnitude < 0.0001f) return currentFacing;
            flat.Normalize();

            switch (mode)
            {
                case ZakarFacingMode.Directions2:
                    if (Mathf.Abs(flat.x) < 0.01f) return currentFacing;
                    return flat.x > 0f ? FacingDirections2[0] : FacingDirections2[1];

                case ZakarFacingMode.Directions6:
                    float angle = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                    angle = (angle + 360f) % 360f;
                    if (angle <= 45f || angle >= 315f) return currentFacing;
                    if (angle > 135f && angle < 225f) return currentFacing;
                    return SnapToNearest(flat, FacingDirections6);

                default:
                    return SnapToEightDirections(flat);
            }
        }

        private static Vector3 SnapToNearest(Vector3 normalizedDirection, Vector3[] options)
        {
            float best = -2f;
            Vector3 bestVector = options[0];
            for (int i = 0; i < options.Length; i++)
            {
                float dot = Vector3.Dot(normalizedDirection, options[i]);
                if (dot > best)
                {
                    best = dot;
                    bestVector = options[i];
                }
            }
            return bestVector;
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
