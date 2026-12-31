using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EETAC
{
    public class ERMAula : MonoBehaviour
    {
        [Header("Jugador i sortida")]
        [SerializeField] ERMVol vol;
        [SerializeField] JugadorPrimeraPersona jugador;
        [SerializeField] Camera vista;
        [SerializeField] Transform porta;
        [SerializeField] GameObject fragment, final;
        [SerializeField] Button repeteix;

        [Header("Biga, pont, cable i pany")]
        [SerializeField] Transform[] punts;
        [SerializeField] RectTransform[] marques;
        [SerializeField] GameObject[] panells;
        [SerializeField] Button[] botonsTancar;
        [SerializeField] GameObject hud, joystick;
        [SerializeField] Button interactua;
        [SerializeField] Text accio, objectiu, pistes, ajuda, resum;

        readonly string[] noms = { "Biga", "Pont", "Cable", "Porta", "Llança l’avió" };
        readonly int[] xifres = new int[3];
        int proper = -1, obert = -1, resolts;
        bool portaOberta;
        float finsAvis;

        void Start()
        {
            vol.Prepara(objectiu,pistes,ajuda,marques,repeteix);
            accio.fontSize = 27;
            foreach (Button boto in botonsTancar) boto.onClick.AddListener(Tanca);
            interactua.onClick.AddListener(Interactua);
            repeteix.onClick.AddListener(() => SceneManager.LoadScene(gameObject.scene.name));
            bool tactil = Application.isMobilePlatform || Touchscreen.current != null;
            joystick.SetActive(tactil);
            ajuda.text = tactil ? "Polze esquerre per caminar i polze dret per mirar."
                                : "WASD per caminar   ·   Arrossega per mirar   ·   E per actuar";
            ActualitzaPistes();
        }

        void LateUpdate()
        {
            if (final.activeSelf) return;
            Keyboard teclat = Keyboard.current;
            if (obert >= 0)
            {
                if (teclat != null && teclat.escapeKey.wasPressedThisFrame) Tanca();
                return;
            }
            if (portaOberta && jugador.transform.position.z > 5.25f)
            {
                jugador.enabled = false;
                hud.SetActive(false);
                fragment.SetActive(false);
                final.SetActive(true);
                vol.Final();
                return;
            }

            if (Time.time >= finsAvis)
                objectiu.text = portaOberta ? "Travessa la porta per recollir el fragment" :
                    resolts == 3 ? "Introdueix el codi a la porta" : "Explora l’aula i resol els tres reptes";

            BuscaPunt();
            if (proper >= 0 && teclat != null && teclat.eKey.wasPressedThisFrame) Interactua();
        }

        void BuscaPunt()
        {
            proper = -1;
            float millor = 0.55f;
            for (int i = 0; !portaOberta && i < punts.Length; i++)
            {
                if (i < 3 && xifres[i] != 0) continue;
                Vector3 p = vista.WorldToViewportPoint(punts[i].position);
                bool visible = p.z > 0 && p.x > .04f && p.x < .96f && p.y > .09f && p.y < .91f;
                marques[i].gameObject.SetActive(visible);
                if (visible)
                {
                    marques[i].anchorMin = marques[i].anchorMax = new Vector2(p.x, p.y);
                    marques[i].anchoredPosition = new Vector2(0, 10 + 3*Mathf.Sin(2.4f*Time.time+i));
                }

                Vector3 direccio = punts[i].position - vista.transform.position;
                float alineacio = Vector3.Dot(vista.transform.forward, direccio.normalized);
                // A tocar de la taula es pot perdre de vista la marca.
                if (direccio.magnitude < .85f)
                    alineacio = Vector3.Dot(jugador.transform.forward, Vector3.ProjectOnPlane(direccio, Vector3.up).normalized);
                if ((visible || direccio.magnitude < .85f) && direccio.magnitude < 2.05f && alineacio > millor)
                {
                    proper = i;
                    millor = alineacio;
                }
            }

            int avio = vol.BuscaAvio(vista);
            if (avio >= 0) proper = 4 + avio;
            interactua.gameObject.SetActive(proper >= 0);
            if (proper >= 0)
            {
                string nom = noms[Mathf.Min(4,proper)];
                accio.text = joystick.activeSelf ? nom : "E   ·   " + nom;
            }
        }

        void Interactua()
        {
            if (proper < 0 || obert >= 0) return;
            if (proper >= 4)
            {
                Avis(vol.Enlaira(proper-4));
                proper = -1;
                interactua.gameObject.SetActive(false);
                return;
            }
            if (portaOberta) return;
            vol.Clic();
            if (proper == 3 && resolts < 3)
            {
                Avis("Porta tancada   ·   Xifres obtingudes  " + resolts + "/3");
                return;
            }
            obert = proper;
            jugador.enabled = false;
            hud.SetActive(false);
            panells[obert].SetActive(true);
        }

        public void Tanca()
        {
            if (obert < 0) return;
            panells[obert].SetActive(false);
            obert = proper = -1;
            interactua.gameObject.SetActive(false);
            hud.SetActive(true);
            jugador.enabled = true;
        }

        void Avis(string text)
        {
            objectiu.text = text;
            finsAvis = Time.time + 3;
        }

        void ActualitzaPistes()
        {
            pistes.text = "";
            for (int i = 0; i < 3; i++)
            {
                if (i > 0) pistes.text += "  ·  ";
                pistes.text += noms[i] + " " + (xifres[i] == 0 ? "?" : xifres[i].ToString());
            }
            resum.text = pistes.text;
        }

        public void Resol(int xifra)
        {
            if (obert < 0 || obert >= 3 || xifres[obert] != 0) return;
            xifres[obert] = xifra;
            resolts++;
            vol.CanviaLlum(resolts,false);
            marques[obert].gameObject.SetActive(false);
            ActualitzaPistes();
            Avis(noms[obert] + "  ·  Xifra obtinguda  " + xifra + "     (" + resolts + "/3)");
            Tanca();
        }

        public bool ProvaCodi(string codi)
        {
            if (obert != 3 || resolts != 3) return false;
            if (codi == "404")
            {
                Tanca();
                Avis(vol.AlternaPlanol() ? "404 · Aula no trobada. Mode plànol" : "Aula restaurada");
                return false;
            }
            if (codi != $"{xifres[2]}{xifres[0]}{xifres[1]}") return false;
            portaOberta = true;
            vol.CanviaLlum(resolts,true);
            marques[3].gameObject.SetActive(false);
            finsAvis = 0;
            Tanca();
            fragment.SetActive(true);
            StartCoroutine(ObrePorta());
            return true;
        }

        IEnumerator ObrePorta()
        {
            for (float t = 0; t < 1; t += Time.deltaTime)
            {
                porta.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 86, t), 0);
                yield return null;
            }
            porta.localRotation = Quaternion.Euler(0, 86, 0);
        }
    }
}
