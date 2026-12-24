using UnityEngine;
using UnityEngine.UI;

namespace EETAC
{
    // Nivell 1 - Mecànica de vol: ajusta velocitat i angle d'atac per
    // obtenir sustentació suficient sense entrar en pèrdua (stall).
    public class MVVolPuzzle : MonoBehaviour
    {
        [Header("Panell de control")]
        [SerializeField] Slider sliderVelocitat;
        [SerializeField] Slider sliderAngle;
        [SerializeField] Text textEstat;
        [SerializeField] Button botoProva;

        [Header("Porta / recompensa")]
        [SerializeField] GameObject porta;
        [SerializeField] GameObject fragmentMV;

        [Header("Paràmetres de vol")]
        [SerializeField] float velocitatMinima = 28f;
        [SerializeField] float angleStall = 15f;
        [SerializeField] float angleObjectiu = 5f;

        bool resolt;

        void Start()
        {
            if (sliderVelocitat != null)
            {
                sliderVelocitat.minValue = 0f;
                sliderVelocitat.maxValue = 60f;
                sliderVelocitat.value = 10f;
            }
            if (sliderAngle != null)
            {
                sliderAngle.minValue = 0f;
                sliderAngle.maxValue = 25f;
                sliderAngle.value = 0f;
            }
            if (botoProva != null) botoProva.onClick.AddListener(Comprova);
            if (fragmentMV != null) fragmentMV.SetActive(false);
            Estat("Ajusta V i α i prem «Prova de vol»", false);
        }

        public void Comprova()
        {
            if (resolt) return;
            float v = sliderVelocitat != null ? sliderVelocitat.value : 0f;
            float a = sliderAngle != null ? sliderAngle.value : 0f;

            if (a >= angleStall)
                Estat("STALL: α ≥ " + angleStall + "° · massa inclinació", false);
            else if (v < velocitatMinima)
                Estat("Sustentació insuficient: cal V ≥ " + velocitatMinima + " m/s", false);
            else if (Mathf.Abs(a - angleObjectiu) > 2f)
                Estat("Vol inestable: mantén α ≈ " + angleObjectiu + "°", false);
            else
            {
                resolt = true;
                Estat("Vol estabilitzat · Porta desbloquejada!", true);
                if (porta != null) porta.SetActive(false);
                if (fragmentMV != null) fragmentMV.SetActive(true);
            }
        }

        void Estat(string missatge, bool ok)
        {
            if (textEstat == null) return;
            textEstat.text = missatge;
            textEstat.color = ok ? new Color(0.35f, 0.9f, 0.45f) : new Color(1f, 0.45f, 0.35f);
        }
    }
}
