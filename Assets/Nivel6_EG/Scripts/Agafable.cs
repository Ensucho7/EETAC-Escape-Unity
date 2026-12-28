using System.Collections.Generic;
using UnityEngine;

namespace EETAC.EG
{
    // Objecte que es pot agafar i que canvia de mida amb la perspectiva.
    [RequireComponent(typeof(Rigidbody))]
    public class Agafable : MonoBehaviour
    {
        [SerializeField] float midaMin = 0.08f;
        [SerializeField] float midaMax = 2.6f;
        [Tooltip("Només es pot agafar si es mira des de més amunt")]
        [SerializeField] bool nomesDesDeDalt;

        Rigidbody cos;
        Collider[] xocs;
        Vector3 posInicial, escalaInicial;
        Quaternion rotInicial;

        public bool Agafat { get; private set; }
        public bool JaAgafat { get; private set; }
        public bool Bloquejat { get; set; }
        public Vector3[] Punts { get; private set; }
        public Bounds Caixa { get; private set; }
        public float Escala { get => transform.localScale.x; set => transform.localScale = Vector3.one * value; }

        void Awake()
        {
            cos = GetComponent<Rigidbody>();
            Fixa();
            posInicial = transform.position;
            rotInicial = transform.rotation;
            escalaInicial = transform.localScale;
            Actualitza(GetComponent<MeshFilter>().sharedMesh);
        }

        void FixedUpdate()
        {
            if (transform.position.y < -8f) Reinicia();
        }

        // Punts de la superfície que es fan servir per saber on toca l'objecte
        public void Actualitza(Mesh malla)
        {
            Vector3[] v = malla.vertices;
            int[] t = malla.triangles;
            var punts = new HashSet<Vector3>();
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                punts.Add(a); punts.Add(b); punts.Add(c);
                punts.Add((a + b) / 2); punts.Add((b + c) / 2); punts.Add((c + a) / 2);
                punts.Add((a + b + c) / 3);
            }
            Punts = new Vector3[punts.Count];
            punts.CopyTo(Punts);
            Caixa = malla.bounds;
            xocs = GetComponentsInChildren<Collider>(true);
        }

        public bool EsPotAgafar(Vector3 ull)
        {
            if (Bloquejat || Agafat) return false;
            return !nomesDesDeDalt || JaAgafat || ull.y > transform.position.y + 0.02f;
        }

        public float LimitaEscala(float s)
        {
            float gran = Mathf.Max(Caixa.size.x, Caixa.size.y, Caixa.size.z);
            return Mathf.Clamp(s, midaMin / gran, midaMax / gran);
        }

        public void Agafa()
        {
            Agafat = JaAgafat = true;
            Fixa();
            Xocs(false);
        }

        public void Deixa(bool cau)
        {
            Agafat = false;
            Xocs(true);
            if (cau) Solta(); else Fixa();
        }

        public void Fixa()
        {
            if (!cos.isKinematic) { cos.linearVelocity = Vector3.zero; cos.angularVelocity = Vector3.zero; }
            cos.isKinematic = true;
            // A la mà el mou la càmera: la interpolació de la física el faria anar endarrerit
            cos.interpolation = RigidbodyInterpolation.None;
        }

        public void Solta()
        {
            float v = Caixa.size.x * Caixa.size.y * Caixa.size.z * Escala * Escala * Escala;
            cos.mass = Mathf.Clamp(v * 400f, 0.5f, 800f);
            cos.isKinematic = false;
            cos.interpolation = RigidbodyInterpolation.Interpolate;
            cos.WakeUp();
        }

        void Xocs(bool actius)
        {
            foreach (Collider c in xocs) if (!c.isTrigger) c.enabled = actius;
        }

        void Reinicia()
        {
            Fixa();
            transform.SetPositionAndRotation(posInicial, rotInicial);
            transform.localScale = escalaInicial;
        }
    }
}
