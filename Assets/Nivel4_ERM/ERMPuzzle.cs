using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace EETAC
{
    public class ERMPuzzle : MonoBehaviour
    {
        [Header("Aula")]
        [SerializeField] Transform cameraAula;
        [SerializeField] Transform vistaFons, vistaPorta;
        [SerializeField] Transform porta;
        [SerializeField] GameObject fragment;
        [SerializeField] GameObject inici, pissarra, sortida, final;
        [SerializeField] Button canviaVista, vesPissarra, tanca, comprova, recull, repeteix;

        [Header("Suports de la biga")]
        [SerializeField] Slider suportA, suportB;
        [SerializeField] Text valorA, valorB, estat;
        [SerializeField] RectTransform fletxaA, fletxaB;

        const int Carrega = 12;   // kN
        const int Longitud = 6;   // m
        const int DistanciaA = 2; // m des del suport A fins a la càrrega

        Vector3 posicioInicial;
        Quaternion rotacioInicial;
        bool miraFons, resolt;

        void Start()
        {
            posicioInicial = cameraAula.position;
            rotacioInicial = cameraAula.rotation;
            canviaVista.onClick.AddListener(CanviaVista);
            vesPissarra.onClick.AddListener(() => MostraPissarra(true));
            tanca.onClick.AddListener(() => MostraPissarra(false));
            suportA.onValueChanged.AddListener(v => Actualitza());
            suportB.onValueChanged.AddListener(v => Actualitza());
            comprova.onClick.AddListener(Comprova);
            recull.onClick.AddListener(Recull);
            repeteix.onClick.AddListener(Reinicia);
            Reinicia();
        }

        void Reinicia()
        {
            resolt = false;
            miraFons = false;
            cameraAula.SetPositionAndRotation(posicioInicial, rotacioInicial);
            porta.localRotation = Quaternion.identity;
            fragment.SetActive(false);
            sortida.SetActive(false);
            final.SetActive(false);
            suportA.value = suportB.value = 0;
            Actualitza();
            MostraPissarra(false);
        }

        void CanviaVista()
        {
            miraFons = !miraFons;
            if (miraFons) cameraAula.SetPositionAndRotation(vistaFons.position, vistaFons.rotation);
            else cameraAula.SetPositionAndRotation(posicioInicial, rotacioInicial);
        }

        void MostraPissarra(bool obre)
        {
            if (obre && miraFons) CanviaVista();
            inici.SetActive(!obre);
            pissarra.SetActive(obre);
        }

        void Actualitza()
        {
            valorA.text = suportA.value + " kN";
            valorB.text = suportB.value + " kN";
            fletxaA.sizeDelta = new Vector2(8, suportA.value * 10);
            fletxaB.sizeDelta = new Vector2(8, suportB.value * 10);
            fletxaA.gameObject.SetActive(suportA.value > 0);
            fletxaB.gameObject.SetActive(suportB.value > 0);
            estat.text = "Arrossega els dos controls i comprova l’equilibri.";
        }

        void Comprova()
        {
            if (resolt) return;
            int a = (int)suportA.value;
            int b = (int)suportB.value;
            if (a + b < Carrega)
                estat.text = "Falta força. Els suports han de sumar " + Carrega + " kN.";
            else if (a + b > Carrega)
                estat.text = "Sobra força. Redueix la suma fins a " + Carrega + " kN.";
            // Moments respecte d’A. La força del suport A té braç zero.
            else if (b * Longitud != Carrega * DistanciaA)
                estat.text = "La biga encara gira. Compara B × 6 amb 12 × 2.";
            else
            {
                resolt = true;
                pissarra.SetActive(false);
                StartCoroutine(ObrePorta());
            }
        }

        IEnumerator ObrePorta()
        {
            for (float t = 0; t < 1; t += Time.deltaTime)
            {
                float pas = Mathf.SmoothStep(0, 1, t);
                cameraAula.position = Vector3.Lerp(posicioInicial, vistaPorta.position, pas);
                cameraAula.rotation = Quaternion.Slerp(rotacioInicial, vistaPorta.rotation, pas);
                porta.localRotation = Quaternion.Euler(0, 86 * pas, 0);
                yield return null;
            }
            cameraAula.SetPositionAndRotation(vistaPorta.position, vistaPorta.rotation);
            porta.localRotation = Quaternion.Euler(0, 86, 0);
            fragment.SetActive(true);
            sortida.SetActive(true);
        }

        void Recull()
        {
            fragment.SetActive(false);
            sortida.SetActive(false);
            final.SetActive(true);
        }
    }
}
