using System.Collections.Generic;
using UnityEngine;

namespace EETAC.EG
{
    // Perfil en L que es pot extruir estirant les fletxes, com en un programa de CAD.
    [RequireComponent(typeof(Agafable))]
    public class PecaPerfil : MonoBehaviour
    {
        // Mides en metres amb escala 1
        public const float Llarg = 0.6f, Alt = 0.4f, Columna = 0.2f, Base = 0.15f;
        const float FonsMin = 0.02f, FonsMax = 1.5f, Pas = 0.05f;

        [SerializeField] Transform fletxaDavant;
        [SerializeField] Transform fletxaDarrere;
        [SerializeField] BoxCollider caixaBase;
        [SerializeField] BoxCollider caixaColumna;
        [SerializeField] float fons = 0.03f;

        Mesh malla;
        Agafable agafable;
        Camera cam;

        public Agafable Agafable => agafable;
        public Mesh Malla => malla;
        public bool Estirant { get; set; }
        // Mida real en metres: llargada, alçada i fondària
        public Vector3 Mida => new Vector3(Llarg, Alt, fons) * agafable.Escala;

        void Awake()
        {
            agafable = GetComponent<Agafable>();
            malla = new Mesh { name = "Perfil" };
            Reconstrueix();
            GetComponent<MeshFilter>().sharedMesh = malla;
        }

        void OnDestroy() => Destroy(malla);

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            bool visibles = agafable.JaAgafat && !agafable.Agafat && !agafable.Bloquejat;
            Fletxa(fletxaDavant, 1, visibles);
            Fletxa(fletxaDarrere, -1, visibles);
        }

        void Fletxa(Transform f, int costat, bool visible)
        {
            f.gameObject.SetActive(visible);
            if (!visible) return;
            float mida = Mathf.Clamp(Vector3.Distance(cam.transform.position, transform.position) * 0.12f, 0.12f, 0.45f);
            f.localScale = Vector3.one * (mida / agafable.Escala);
            f.localPosition = CentreCara(costat);
        }

        public Vector3 CentreCara(int costat) => new Vector3(0.12f - Llarg / 2, 0.1f - Alt / 2, fons / 2 * costat);

        public int CostatDe(Transform t) => t.IsChildOf(fletxaDavant) ? 1 : t.IsChildOf(fletxaDarrere) ? -1 : 0;

        // Canvia la fondària real i deixa quieta la cara oposada
        public void Extrueix(float real, int costat)
        {
            real = Mathf.Clamp(real, FonsMin, FonsMax);
            if (real > Pas * 0.6f) real = Mathf.Max(Pas, Mathf.Round(real / Pas) * Pas);
            float nou = real / agafable.Escala;
            if (Mathf.Approximately(nou, fons)) return;
            transform.position += transform.forward * ((nou - fons) * 0.5f * agafable.Escala * costat);
            fons = nou;
            Reconstrueix();
        }

        void Reconstrueix()
        {
            var contorn = new[]
            {
                new Vector2(0, 0), new Vector2(Llarg, 0), new Vector2(Llarg, Base),
                new Vector2(Columna, Base), new Vector2(Columna, Alt), new Vector2(0, Alt)
            };
            var centre = new Vector2(Llarg, Alt) / 2;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            float z = fons / 2;

            for (int i = 0; i < contorn.Length; i++)
            {
                Vector2 a = contorn[i] - centre, b = contorn[(i + 1) % contorn.Length] - centre, d = (b - a).normalized;
                Quad(v, n, t, new Vector3(a.x, a.y, -z), new Vector3(b.x, b.y, -z), new Vector3(b.x, b.y, z), new Vector3(a.x, a.y, z), new Vector3(d.y, -d.x, 0));
            }
            foreach (int s in new[] { -1, 1 })
            {
                Cara(v, n, t, 0, 0, Llarg, Base, z * s, s, centre);
                Cara(v, n, t, 0, Base, Columna, Alt, z * s, s, centre);
            }

            malla.Clear();
            malla.SetVertices(v);
            malla.SetNormals(n);
            malla.SetTriangles(t, 0);
            malla.RecalculateBounds();

            caixaBase.center = new Vector3(0, Base / 2 - centre.y, 0);
            caixaBase.size = new Vector3(Llarg, Base, fons);
            caixaColumna.center = new Vector3(Columna / 2 - centre.x, 0, 0);
            caixaColumna.size = new Vector3(Columna, Alt, fons);
            agafable.Actualitza(malla);
        }

        static void Cara(List<Vector3> v, List<Vector3> n, List<int> t, float x0, float y0, float x1, float y1, float z, int s, Vector2 c)
        {
            Quad(v, n, t, new Vector3(x0 - c.x, y0 - c.y, z), new Vector3(x1 - c.x, y0 - c.y, z), new Vector3(x1 - c.x, y1 - c.y, z), new Vector3(x0 - c.x, y1 - c.y, z), Vector3.forward * s);
        }

        static void Quad(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int k = 0; k < 4; k++) n.Add(normal);
            bool gira = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0;
            t.AddRange(gira ? new[] { i, i + 2, i + 1, i, i + 3, i + 2 } : new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
    }
}
