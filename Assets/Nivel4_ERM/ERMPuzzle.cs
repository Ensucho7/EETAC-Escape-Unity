using UnityEngine;
using UnityEngine.UI;

namespace EETAC
{
    public class ERMPuzzle : MonoBehaviour
    {
        [SerializeField] ERMAula aula;
        [SerializeField] Button comprova;
        [SerializeField] Slider suportA, suportB;
        [SerializeField] Text valorA, valorB, estat;
        [SerializeField] RectTransform fletxaA, fletxaB;

        const int Carrega = 12;   // kN
        const int Longitud = 6;   // m
        const int DistanciaA = 2; // m des del suport A fins a la càrrega

        void Start()
        {
            suportA.onValueChanged.AddListener(v => Actualitza());
            suportB.onValueChanged.AddListener(v => Actualitza());
            comprova.onClick.AddListener(Comprova);
            Actualitza();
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
                aula.Resol(a);
        }
    }
}
