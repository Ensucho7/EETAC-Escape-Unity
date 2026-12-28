using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EETAC.EG
{
    // Ordre del nivell: tríedre resolt -> el plotter imprimeix la làmina -> els fragments
    // del plànol quadren des del punt de vista V -> la porta dibuixada es torna real.
    public class RepteEG : MonoBehaviour
    {
        public enum Fase { Peca, Imprimint, Lamina, Punt, Obrint, Obert, Fora }

        [SerializeField] JugadorPrimeraPersona jugador;
        [SerializeField] Camera cam;
        [SerializeField] Perspectiva perspectiva;
        [SerializeField] Triedre triedre;
        [SerializeField] SonsEG sons;

        [Header("Plotter i làmina")]
        [SerializeField] Transform lamina;       // full imprès, dins de l'escena
        [SerializeField] Transform laminaMa;     // el mateix full a la mà, fill de la càmera

        [Header("Punt de vista")]
        [SerializeField] Transform puntV;        // posició i direcció exactes de l'ull
        [SerializeField] GameObject marcaV;
        [SerializeField] Transform fragments;
        [SerializeField] float marge = 0.3f;
        [SerializeField] float margeAngle = 6f;

        [Header("Sortida")]
        [SerializeField] GameObject paretFalsa;
        [SerializeField] GameObject porta;
        [SerializeField] Transform fullaEsquerra;
        [SerializeField] Transform fullaDreta;
        [SerializeField] Collider pasPorta;
        [SerializeField] float sortidaX = -1.4f;

        [Header("Pantalla")]
        [SerializeField] Image flaix;
        [SerializeField] GameObject panellFinal;
        [SerializeField] Text textFinal;

        Vector3 posMa;
        Quaternion rotMa;
        float quadrant, inici;

        public Fase Estat { get; private set; }

        void Awake()
        {
            posMa = laminaMa.localPosition;
            rotMa = laminaMa.localRotation;
            lamina.gameObject.SetActive(false);
            laminaMa.gameObject.SetActive(false);
            marcaV.SetActive(false);
            porta.SetActive(false);
            paretFalsa.SetActive(true);
            panellFinal.SetActive(false);
            flaix.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            triedre.Resolt += Imprimeix;
            triedre.VistaBona += SoVista;
            perspectiva.So += sons.Toca;
            perspectiva.TocLliure = TocaLamina;
        }

        void OnDisable()
        {
            triedre.Resolt -= Imprimeix;
            triedre.VistaBona -= SoVista;
            perspectiva.So -= sons.Toca;
            perspectiva.TocLliure = null;
        }

        void Start() => inici = Time.time;

        void SoVista(int i) => sons.Toca("be");

        void Imprimeix() => StartCoroutine(Imprimint());

        IEnumerator Imprimint()
        {
            Estat = Fase.Imprimint;
            yield return new WaitForSeconds(0.6f);
            sons.TocaPlotter(lamina.position);
            lamina.gameObject.SetActive(true);
            // El full penja de la ranura i s'allarga mentre s'imprimeix
            for (float t = 0.02f; t < 1; t += Time.deltaTime / 3f)
            {
                lamina.localScale = new Vector3(1, t, 1);
                yield return null;
            }
            lamina.localScale = Vector3.one;
            Estat = Fase.Lamina;
        }

        bool TocaLamina(Ray raig)
        {
            if (Estat != Fase.Lamina) return false;
            if (!Physics.Raycast(raig, out RaycastHit h, 7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) return false;
            if (!h.transform.IsChildOf(lamina)) return false;
            lamina.gameObject.SetActive(false);
            laminaMa.gameObject.SetActive(true);
            laminaMa.SetLocalPositionAndRotation(posMa + new Vector3(0.1f, -0.4f, 0), rotMa);
            marcaV.SetActive(true);
            sons.Toca("agafa");
            Estat = Fase.Punt;
            return true;
        }

        void Update()
        {
            if (Estat == Fase.Punt) BuscaPunt();
            else if (Estat == Fase.Obert && jugador.transform.position.x < sortidaX) Acaba();
            else if (Estat == Fase.Fora && Torna()) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void BuscaPunt()
        {
            Transform c = cam.transform;
            float d = Vector3.ProjectOnPlane(c.position - puntV.position, Vector3.up).magnitude;
            float a = Vector3.Angle(c.forward, puntV.forward);

            // A prop de V i mirant cap a la paret, el full s'aixeca davant dels ulls
            bool alcat = d < 1.6f && a < 35f;
            Vector3 p = alcat ? posMa : posMa + new Vector3(0.24f, -0.25f, 0.02f);
            Quaternion r = alcat ? rotMa : rotMa * Quaternion.Euler(35, 0, -12);
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);
            laminaMa.SetLocalPositionAndRotation(Vector3.Lerp(laminaMa.localPosition, p, k), Quaternion.Slerp(laminaMa.localRotation, r, k));

            quadrant = d < marge && a < margeAngle ? quadrant + Time.deltaTime : 0f;
            if (quadrant > 0.35f && perspectiva.Agafat == null) StartCoroutine(Obre());
        }

        IEnumerator Obre()
        {
            Estat = Fase.Obrint;
            jugador.enabled = false;
            perspectiva.enabled = false;

            Transform j = jugador.transform, c = cam.transform;
            Vector3 p0 = j.position, p1 = puntV.position + (p0 - c.position);
            Quaternion r0 = c.rotation, rm = laminaMa.localRotation;
            Vector3 m0 = laminaMa.localPosition;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.7f)
            {
                float s = Mathf.SmoothStep(0, 1, t);
                j.position = Vector3.Lerp(p0, p1, s);
                c.rotation = Quaternion.Slerp(r0, puntV.rotation, s);
                laminaMa.SetLocalPositionAndRotation(Vector3.Lerp(m0, posMa, s), Quaternion.Slerp(rm, rotMa, s));
                yield return null;
            }
            j.position = p1;
            c.rotation = puntV.rotation;
            laminaMa.SetLocalPositionAndRotation(posMa, rotMa);
            sons.Toca("final");
            yield return new WaitForSeconds(0.5f);

            flaix.gameObject.SetActive(true);
            for (float t = 0; t < 1; t += Time.deltaTime / 0.45f) { flaix.color = new Color(1, 1, 1, t); yield return null; }
            fragments.gameObject.SetActive(false);
            laminaMa.gameObject.SetActive(false);
            marcaV.SetActive(false);
            paretFalsa.SetActive(false);
            porta.SetActive(true);
            for (float t = 1; t > 0; t -= Time.deltaTime / 0.8f) { flaix.color = new Color(1, 1, 1, t); yield return null; }
            flaix.gameObject.SetActive(false);

            for (float t = 0; t < 1; t += Time.deltaTime / 1.6f)
            {
                float g = Mathf.SmoothStep(0, 95, t);
                fullaEsquerra.localRotation = Quaternion.Euler(0, -g, 0);
                fullaDreta.localRotation = Quaternion.Euler(0, g, 0);
                yield return null;
            }
            pasPorta.enabled = false;

            // El cos ha de mirar cap on mira la càmera abans de tornar el control
            Physics.SyncTransforms();
            j.rotation = Quaternion.Euler(0, puntV.eulerAngles.y, 0);
            jugador.enabled = true;
            perspectiva.enabled = true;
            Estat = Fase.Obert;
        }

        void Acaba()
        {
            Estat = Fase.Fora;
            jugador.enabled = false;
            perspectiva.enabled = false;
            int s = Mathf.RoundToInt(Time.time - inici);
            textFinal.text = $"Has sortit!\n{s / 60:00}:{s % 60:00}\n\n<size=34>Toca per tornar a començar</size>";
            panellFinal.SetActive(true);
            quadrant = Time.unscaledTime;
        }

        bool Torna()
        {
            if (Time.unscaledTime - quadrant < 1f) return false;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable();
            foreach (Touch t in Touch.activeTouches) if (t.phase == TouchPhase.Began) return true;
            return false;
        }
    }
}
