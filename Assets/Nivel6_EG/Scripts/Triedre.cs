using System;
using UnityEngine;

namespace EETAC.EG
{
    // Projecta la peça als tres plans i comprova que coincideixi amb les vistes dibuixades.
    public class Triedre : MonoBehaviour
    {
        const float U = 0.1f, Mig = 4 * U;
        static readonly Vector3 Objectiu = new Vector3(0.6f, 0.4f, 0.5f);

        [SerializeField] float altBase = 0.813f;
        [SerializeField] Material ombra;
        [SerializeField] Material ombraBona;
        [SerializeField] GameObject[] llums; // planta, alçat, perfil

        PecaPerfil peca;
        bool resolt;

        public event Action Resolt;
        public event Action<int> VistaBona;
        readonly bool[] bones = new bool[3];

        // Cantó de la peça: una unitat des de cada pla de referència
        Vector3 Canto => new Vector3(-Mig + U, altBase + U, -Mig + U);
        public Vector3 Centre => transform.TransformPoint(Canto + Objectiu / 2);

        public bool Apunta(Ray raig, float maxim)
        {
            var local = new Ray(transform.InverseTransformPoint(raig.origin), transform.InverseTransformDirection(raig.direction));
            var zona = new Bounds(new Vector3(0, altBase + Mig, 0), Vector3.one * (2 * Mig - 0.02f));
            if (zona.Contains(local.origin)) return false;
            return !resolt && zona.IntersectRay(local, out float d) && d < maxim;
        }

        public void Colloca(PecaPerfil p, Quaternion rot, float escala)
        {
            peca = p;
            Transform t = p.transform;
            t.rotation = transform.rotation * AQuarts(Quaternion.Inverse(transform.rotation) * rot);

            // Ha de cabre dins del tríedre, i s'ajusta si gairebé fa 60
            Vector3 caixa = p.Agafable.Caixa.size;
            escala = Mathf.Min(escala, 6.8f * U / Mathf.Max(caixa.x, caixa.y, caixa.z));
            if (Mathf.Abs(escala * PecaPerfil.Llarg - Objectiu.x) < 0.045f) escala = Objectiu.x / PecaPerfil.Llarg;
            p.Agafable.Escala = p.Agafable.LimitaEscala(escala);
            Recol();
        }

        public void Treu() => peca = null;
        public bool Te(PecaPerfil p) => peca == p;

        void Recol()
        {
            Vector3 m = MidaLocal();
            // El darrere queda fix perquè en extruir creixi cap al jugador
            float z = Canto.z + Objectiu.z - m.z / 2;
            peca.transform.position = transform.TransformPoint(new Vector3(Canto.x + m.x / 2, Canto.y + m.y / 2, z));
        }

        Quaternion RotLocal => Quaternion.Inverse(transform.rotation) * peca.transform.rotation;

        Vector3 MidaLocal()
        {
            Vector3 v = RotLocal * peca.Mida;
            return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }

        static Quaternion AQuarts(Quaternion q)
        {
            Vector3 f = EixProper(q * Vector3.forward);
            Vector3 u = q * Vector3.up;
            u -= Vector3.Project(u, f);
            return Quaternion.LookRotation(f, EixProper(u));
        }

        static Vector3 EixProper(Vector3 v)
        {
            Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
            if (a.x >= a.y && a.x >= a.z) return new Vector3(Mathf.Sign(v.x), 0, 0);
            return a.y >= a.z ? new Vector3(0, Mathf.Sign(v.y), 0) : new Vector3(0, 0, Mathf.Sign(v.z));
        }

        void LateUpdate()
        {
            if (peca == null)
            {
                for (int i = 0; i < 3; i++) Marca(i, false);
                return;
            }

            if (!resolt) Recol();
            Vector3 m = MidaLocal();
            bool dret = Quaternion.Angle(RotLocal, Quaternion.identity) < 1f;
            bool x = Mathf.Abs(m.x - Objectiu.x) < 0.02f, y = Mathf.Abs(m.y - Objectiu.y) < 0.02f, z = Mathf.Abs(m.z - Objectiu.z) < 0.02f;
            Marca(0, dret && x && z);
            Marca(1, dret && x && y);
            Marca(2, dret && y && z);

            Projecta(0, new Vector3(1, 0, 1), new Vector3(0, altBase + 0.004f, 0));
            Projecta(1, new Vector3(1, 1, 0), new Vector3(0, 0, Mig - 0.005f));
            Projecta(2, new Vector3(0, 1, 1), new Vector3(Mig - 0.005f, 0, 0));

            if (!resolt && bones[0] && bones[1] && bones[2] && !peca.Agafable.Agafat && !peca.Estirant)
            {
                resolt = true;
                peca.Agafable.Bloquejat = true;
                Resolt?.Invoke();
            }
        }

        void Marca(int i, bool be)
        {
            if (be && !bones[i]) VistaBona?.Invoke(i);
            bones[i] = be;
            if (llums[i].activeSelf != be) llums[i].SetActive(be);
        }

        void Projecta(int i, Vector3 queda, Vector3 pla)
        {
            Matrix4x4 aplana = Matrix4x4.TRS(pla, Quaternion.identity, queda);
            Matrix4x4 m = transform.localToWorldMatrix * aplana * transform.worldToLocalMatrix * peca.transform.localToWorldMatrix;
            var rp = new RenderParams(bones[i] ? ombraBona : ombra)
            {
                worldBounds = new Bounds(transform.position + Vector3.up, Vector3.one * 3f),
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off
            };
            Graphics.RenderMesh(rp, peca.Malla, 0, m);
        }
    }
}
