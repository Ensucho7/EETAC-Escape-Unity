using UnityEngine;

namespace EETAC.EG
{
    // L'aula està estirada com una habitació d'Ames: des de l'ull de qui és a la porta es
    // veu com una aula normal, però com més al fons, més lluny i més gran és tot.
    // La projecció manté rectes les rectes i verticals les verticals.
    public static class AulaAmes
    {
        public static readonly Vector3 Ull = new Vector3(7.5f, 1.67f, -2.35f);
        static readonly Vector3 A = new Vector3(-0.035f, 0, -0.042f);

        // Quantes vegades més lluny i més gran és un punt de l'aula original
        public static float Factor(Vector3 p) => 1f / (1f - Vector3.Dot(A, p - Ull));

        public static Vector3 Deforma(Vector3 p) => Ull + (p - Ull) * Factor(p);

        public static Vector3 Desfa(Vector3 p) => Ull + (p - Ull) / (1f + Vector3.Dot(A, p - Ull));

        // Direcció d'un vector petit situat al punt p
        public static Vector3 DeformaVector(Vector3 p, Vector3 v)
        {
            float f = Factor(p);
            return v * f + (p - Ull) * (f * f * Vector3.Dot(A, v));
        }

        // Alçada del terra a la planta deformada
        public static float Terra(float x, float z) => Ull.y - Ull.y * (1f + Vector3.Dot(A, new Vector3(x, Ull.y, z) - Ull));
    }
}
