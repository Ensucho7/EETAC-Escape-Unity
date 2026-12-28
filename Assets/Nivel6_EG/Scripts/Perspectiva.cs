using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EETAC.EG
{
    // Un toc agafa o deixa anar. El que s'agafa sempre es veu igual de gran:
    // s'allunya fins que toca alguna cosa i creix en la mateixa proporció.
    // Arrossegar una fletxa groga extrueix la peça.
    [DefaultExecutionOrder(-50)]
    public class Perspectiva : MonoBehaviour
    {
        const int Ratoli = -1, Cap = -2;

        [SerializeField] JugadorPrimeraPersona jugador;
        [SerializeField] Camera cam;
        [SerializeField] Triedre triedre;
        [SerializeField] RectTransform botoGira;
        [SerializeField] RectTransform botoTomba;
        [SerializeField] Text cotes;
        [SerializeField] Transform taca;
        [SerializeField] float distMinima = 0.45f;
        [SerializeField] float distMaxima = 60f;

        Agafable[] objectes;
        Transform[] taques, ancores;
        Agafable agafat;
        PecaPerfil peca;
        Quaternion rotRelativa;
        Vector3 desviacio;   // centre de l'objecte a distància 1, en coordenades de la càmera
        float midaAngular;   // escala dividida per la distància
        bool alTriedre;

        int dit = Cap;
        Vector2 inici;
        float instant;
        bool mogut;

        PecaPerfil estirada;
        int costat;
        float fonsInicial;
        Vector3 eixOrigen, eixDir;   // recta per on es mou la cara que s'estira
        float eixInici;
        bool eixDeCara;              // l'eix mira cap a la càmera: s'estira cap avall

        public Agafable Agafat => agafat;
        public event Action<string> So;
        // Retorna true si el toc ja l'ha fet servir algú altre
        public Func<Ray, bool> TocLliure;

        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable() => EnhancedTouchSupport.Disable();

        void Start()
        {
            // El cos del jugador no ha de tapar els raigs que surten de l'ull
            jugador.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            MostraBotons(false);

            objectes = FindObjectsByType<Agafable>(FindObjectsInactive.Exclude);
            taques = new Transform[objectes.Length];
            ancores = new Transform[objectes.Length];
            for (int i = 0; i < objectes.Length; i++)
            {
                taques[i] = Instantiate(taca, taca.parent);
                ancores[i] = new GameObject("Ancora").transform;
                ancores[i].SetParent(taca.parent, false);
                objectes[i].GetComponent<Renderer>().probeAnchor = ancores[i];
            }
        }

        void Update()
        {
            if (Touch.activeTouches.Count > 0)
            {
                foreach (Touch t in Touch.activeTouches)
                {
                    int id = t.finger.index;
                    if (t.phase == TouchPhase.Began) Comenca(id, t.screenPosition);
                    else if (t.phase == TouchPhase.Ended) Acaba(id, t.screenPosition);
                    else if (t.phase == TouchPhase.Canceled) Cancella(id);
                    else Mou(id, t.screenPosition);
                }
            }
            else if (Mouse.current != null)
            {
                Vector2 p = Mouse.current.position.ReadValue();
                if (Mouse.current.leftButton.wasPressedThisFrame) Comenca(Ratoli, p);
                else if (Mouse.current.leftButton.wasReleasedThisFrame) Acaba(Ratoli, p);
                else if (Mouse.current.leftButton.isPressed) Mou(Ratoli, p);
            }

            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.rKey.wasPressedThisFrame) Gira();
            if (k.tKey.wasPressedThisFrame) Tomba();
        }

        void Comenca(int id, Vector2 pos)
        {
            if (agafat != null)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(botoGira, pos)) { Gira(); return; }
                if (RectTransformUtility.RectangleContainsScreenPoint(botoTomba, pos)) { Tomba(); return; }
            }
            else if (estirada == null && ComencaEstirar(pos))
            {
                dit = id;
                inici = pos;
                return;
            }
            if (estirada != null) return;
            dit = id;
            inici = pos;
            instant = Time.unscaledTime;
            mogut = false;
        }

        void Mou(int id, Vector2 pos)
        {
            if (id != dit) return;
            if (estirada != null) Estira(pos);
            else if ((pos - inici).magnitude > Screen.height * 0.02f) mogut = true;
        }

        void Acaba(int id, Vector2 pos)
        {
            if (id != dit) return;
            Mou(id, pos);
            bool toc = estirada == null && !mogut && Time.unscaledTime - instant < 0.35f;
            Cancella(id);
            if (toc) Toca(pos);
        }

        void Cancella(int id)
        {
            if (id != dit) return;
            dit = Cap;
            if (estirada != null) DeixaEstirar();
        }

        void Toca(Vector2 pos)
        {
            if (agafat != null) { Deixa(); return; }
            Ray raig = cam.ScreenPointToRay(pos);
            if (TocLliure != null && TocLliure(raig)) return;

            Agafable a = Busca(raig, 0f);
            if (a == null) a = Busca(raig, 0.05f);
            if (a != null && a.EsPotAgafar(cam.transform.position)) Agafa(a);
        }

        Agafable Busca(Ray raig, float radi)
        {
            RaycastHit toc;
            bool hiHa = radi > 0
                ? Physics.SphereCast(raig, radi, out toc, distMaxima, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                : Physics.Raycast(raig, out toc, distMaxima, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return hiHa ? toc.collider.GetComponentInParent<Agafable>() : null;
        }

        // ---------- agafar i deixar
        void Agafa(Agafable a)
        {
            agafat = a;
            peca = a.GetComponent<PecaPerfil>();
            if (peca != null) triedre.Treu();
            Transform c = cam.transform;
            float d = Vector3.Distance(c.position, a.transform.position);
            midaAngular = a.Escala / d;
            desviacio = c.InverseTransformPoint(a.transform.position) / d;
            rotRelativa = Quaternion.Inverse(Gir()) * a.transform.rotation;
            a.Agafa();
            MostraBotons(true);
            So?.Invoke("agafa");
        }

        void Deixa()
        {
            SeparaDelJugador();
            agafat.Deixa(!alTriedre);
            So?.Invoke(alTriedre ? "encaixa" : "deixa");
            agafat = null;
            peca = null;
            alTriedre = false;
            MostraBotons(false);
        }

        void SeparaDelJugador()
        {
            if (alTriedre) return;
            var cos = jugador.GetComponent<CharacterController>();
            Bounds b = agafat.GetComponent<Renderer>().bounds;
            if (!b.Intersects(cos.bounds)) return;
            Vector3 endavant = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            for (int i = 0; i < 20 && b.Intersects(cos.bounds); i++)
            {
                agafat.transform.position += endavant * 0.05f;
                b.center += endavant * 0.05f;
            }
        }

        void Gira() => Rota(Quaternion.Euler(0, 90, 0));
        void Tomba() => Rota(Quaternion.Euler(-90, 0, 0));

        void Rota(Quaternion q)
        {
            if (agafat == null) return;
            rotRelativa = q * rotRelativa;
            So?.Invoke("gira");
        }

        Quaternion Gir() => Quaternion.Euler(0, cam.transform.eulerAngles.y, 0);

        void LateUpdate()
        {
            if (agafat != null) Sosten();
            if (peca != null) EscriuCotes(peca.Mida);
            else if (estirada != null) EscriuCotes(estirada.Mida);
            else cotes.text = "";
            for (int i = 0; i < objectes.Length; i++)
            {
                PosaTaca(objectes[i], taques[i]);
                // Les sondes de llum són on era l'aula abans de deformar-la
                ancores[i].position = AulaAmes.Desfa(objectes[i].transform.position);
            }
        }

        void Sosten()
        {
            Transform c = cam.transform;
            desviacio = Vector3.Slerp(desviacio, Vector3.forward, 1f - Mathf.Exp(-10f * Time.deltaTime)).normalized;
            Quaternion rot = Gir() * rotRelativa;
            Vector3 dir = c.TransformDirection(desviacio);

            alTriedre = false;
            if (peca != null)
            {
                float paret = Physics.Raycast(c.position, dir, out RaycastHit h, distMaxima, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.distance + 0.05f : distMaxima;
                if (triedre.Apunta(new Ray(c.position, dir), paret))
                {
                    alTriedre = true;
                    triedre.Colloca(peca, rot, midaAngular * Vector3.Distance(c.position, triedre.Centre));
                    return;
                }
                triedre.Treu();
            }

            // Tot l'objecte s'escala respecte de l'ull, així que la imatge no canvia
            float k = distMaxima, a1 = midaAngular;
            float prop = float.MaxValue;
            foreach (Vector3 p in agafat.Punts)
            {
                Vector3 v = dir + rot * (p * a1);
                float d = v.magnitude;
                prop = Mathf.Min(prop, d);
                if (Physics.Raycast(c.position, v / d, out RaycastHit toc, distMaxima * d, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    k = Mathf.Min(k, (toc.distance - 0.01f) / d);
            }
            k = Mathf.Max(k, distMinima / prop);
            k = agafat.LimitaEscala(k * a1) / a1;

            agafat.Escala = k * a1;
            agafat.transform.SetPositionAndRotation(c.position + dir * k, rot);
        }

        // ---------- extrusió
        bool ComencaEstirar(Vector2 pos)
        {
            Ray raig = cam.ScreenPointToRay(pos);
            RaycastHit[] tocs = Physics.RaycastAll(raig, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            foreach (RaycastHit t in tocs)
            {
                if (!t.collider.isTrigger) continue;
                PecaPerfil p = t.collider.GetComponentInParent<PecaPerfil>();
                int s = p != null ? p.CostatDe(t.collider.transform) : 0;
                if (s == 0) continue;

                estirada = p;
                costat = s;
                fonsInicial = p.Mida.z;
                p.Estirant = true;
                p.Agafable.Fixa();
                Vector3 cara = p.transform.TransformPoint(p.CentreCara(s));
                eixOrigen = cara;
                eixDir = p.transform.forward * s;
                eixDeCara = Mathf.Abs(Vector3.Dot(eixDir, (cara - cam.transform.position).normalized)) > 0.96f;
                eixInici = PuntDeLEix(pos);
                jugador.enabled = false;
                return true;
            }
            return false;
        }

        void Estira(Vector2 pos)
        {
            float metres = eixDeCara ? (inici.y - pos.y) / Screen.height * 2f : PuntDeLEix(pos) - eixInici;
            float abans = estirada.Mida.z;
            estirada.Extrueix(fonsInicial + metres, costat);
            if (!Mathf.Approximately(abans, estirada.Mida.z)) So?.Invoke("pas");
        }

        // Punt de l'eix més proper al raig que passa pel dit
        float PuntDeLEix(Vector2 pos)
        {
            Ray raig = cam.ScreenPointToRay(pos);
            Vector3 w = eixOrigen - raig.origin;
            float b = Vector3.Dot(eixDir, raig.direction);
            return (b * Vector3.Dot(raig.direction, w) - Vector3.Dot(eixDir, w)) / Mathf.Max(1f - b * b, 0.02f);
        }

        void DeixaEstirar()
        {
            estirada.Estirant = false;
            if (!triedre.Te(estirada)) estirada.Agafable.Solta();
            estirada = null;
            jugador.enabled = true;
        }

        // ---------- pantalla
        void EscriuCotes(Vector3 m) => cotes.text = $"{Cm(m.x)} × {Cm(m.y)} × {Cm(m.z)}";
        static int Cm(float m) => Mathf.RoundToInt(m * 100);

        void MostraBotons(bool si)
        {
            botoGira.gameObject.SetActive(si);
            botoTomba.gameObject.SetActive(si);
        }

        // Ombra suau a sota de cada objecte: ajuda a veure on és i com és de gran
        void PosaTaca(Agafable objecte, Transform ombra)
        {
            bool si = objecte.JaAgafat && !(peca != null && alTriedre && objecte == agafat) && !objecte.Bloquejat;
            if (si)
            {
                Bounds b = objecte.GetComponent<Renderer>().bounds;
                si = Terra(b.center, objecte, out RaycastHit h);
                if (si)
                {
                    ombra.SetPositionAndRotation(h.point + h.normal * 0.006f, Quaternion.FromToRotation(Vector3.up, h.normal));
                    ombra.localScale = new Vector3(b.size.x * 1.45f, 1, b.size.z * 1.45f);
                }
            }
            if (ombra.gameObject.activeSelf != si) ombra.gameObject.SetActive(si);
        }

        static readonly RaycastHit[] avall = new RaycastHit[8];

        static bool Terra(Vector3 des, Agafable propi, out RaycastHit terra)
        {
            int n = Physics.RaycastNonAlloc(des, Vector3.down, avall, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            terra = default;
            float millor = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (avall[i].distance >= millor || avall[i].transform.IsChildOf(propi.transform)) continue;
                millor = avall[i].distance;
                terra = avall[i];
            }
            return n > 0 && millor < float.MaxValue;
        }
    }
}
