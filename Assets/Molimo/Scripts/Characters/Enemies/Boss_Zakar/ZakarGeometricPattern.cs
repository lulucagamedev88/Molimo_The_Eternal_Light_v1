using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>Formas geométricas disponíveis para padrões do Zakar (telegraphs, cerco de clones e volleys).</summary>
    public enum ZakarPatternShape
    {
        Circle,
        Star,
        Hexagon,
        Diamond,
        Spiral
    }

    /// <summary>
    /// Geração de padrões geométricos/rítmicos do Zakar (círculo, estrela, hexágono, diamante, espiral e linha).
    /// Estático e puramente matemático — nenhum estado de cena. Todos os pontos saem no plano XZ com o Y
    /// do centro, prontos para telegraphs e zonas de impacto.
    /// </summary>
    public static class ZakarGeometricPattern
    {
        public static Vector3[] Circle(Vector3 center, float radius, int count, float startAngleDeg = 0f)
        {
            return Polygon(center, radius, Mathf.Max(3, count), startAngleDeg);
        }

        public static Vector3[] Polygon(Vector3 center, float radius, int sides, float startAngleDeg = 0f)
        {
            sides = Mathf.Max(3, sides);
            Vector3[] points = new Vector3[sides];
            float step = 360f / sides;
            for (int i = 0; i < sides; i++)
                points[i] = At(center, radius, startAngleDeg + step * i);
            return points;
        }

        /// <summary>Estrela de N pontas: pontos alternando raio externo e interno (innerRatio).</summary>
        public static Vector3[] Star(Vector3 center, float radius, int points, float innerRatio, float startAngleDeg = 0f)
        {
            int count = Mathf.Max(6, points * 2);
            Vector3[] result = new Vector3[count];
            float step = 360f / count;
            for (int i = 0; i < count; i++)
            {
                float r = (i % 2 == 0) ? radius : radius * Mathf.Clamp01(innerRatio);
                result[i] = At(center, r, startAngleDeg + step * i);
            }
            return result;
        }

        /// <summary>Espiral de radiusStart a radiusEnd ao longo de arcTotalDeg graus.</summary>
        public static Vector3[] Spiral(Vector3 center, float radiusStart, float radiusEnd, float arcTotalDeg, int count, float startAngleDeg = 0f)
        {
            count = Mathf.Max(2, count);
            Vector3[] result = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                result[i] = At(center, Mathf.Lerp(radiusStart, radiusEnd, t), startAngleDeg + arcTotalDeg * t);
            }
            return result;
        }

        public static Vector3[] Line(Vector3 from, Vector3 to, int count)
        {
            count = Mathf.Max(2, count);
            Vector3[] result = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector3 p = Vector3.Lerp(from, to, t);
                p.y = from.y;
                result[i] = p;
            }
            return result;
        }

        /// <summary>Fábrica única usada pelo boss e pelo cerco de clones — mantém os defaults num só sítio.</summary>
        public static Vector3[] Build(ZakarPatternShape shape, Vector3 center, float radius, int count, float startAngleDeg,
            float innerRatio = 0.45f, float spiralArcDeg = 540f)
        {
            switch (shape)
            {
                case ZakarPatternShape.Star:
                    return Star(center, radius, Mathf.Max(3, count), innerRatio, startAngleDeg);
                case ZakarPatternShape.Hexagon:
                    return Polygon(center, radius, 6, startAngleDeg);
                case ZakarPatternShape.Diamond:
                    return Polygon(center, radius, 4, startAngleDeg);
                case ZakarPatternShape.Spiral:
                    return Spiral(center, radius * 0.35f, radius, spiralArcDeg, Mathf.Max(3, count), startAngleDeg);
                default:
                    return Circle(center, radius, count, startAngleDeg);
            }
        }

        /// <summary>Ponto no plano XZ (0° = +Z, crescente no sentido horário visto de cima).</summary>
        private static Vector3 At(Vector3 center, float radius, float angleDeg)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            return new Vector3(center.x + Mathf.Sin(rad) * radius, center.y, center.z + Mathf.Cos(rad) * radius);
        }
    }
}
