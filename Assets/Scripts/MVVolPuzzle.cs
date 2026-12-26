using System;
using UnityEngine;
using UnityEngine.UI;

namespace EETAC
{
    // Nivell 1 - Mecànica de vol: ajusta velocitat i angle d'atac per
    // obtenir sustentació suficient sense entrar en pèrdua (stall).
    // La lògica original (L >= W, stall, objectiu) es manté intacta;
    // només s'afegeixen esdeveniments per a la consola física diegètica.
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
        [SerializeField] float tolerancia = 0.05f; // amb palanques de 0,1: només 28,0 i 5,0 passen

        bool resolt;
        float velocitat = 10f;
        float angle = 0f;

        public event Action<string, bool> OnEstatCanviat;
        public bool Resolt => resolt;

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
            MVPorta portaAnimada = porta != null ? porta.GetComponent<MVPorta>() : null;
            if (portaAnimada != null) portaAnimada.Tanca();
            Estat("Ajusta V i α amb precisió i prem «Prova de vol»", false);
        }

        // La consola de palanques 3D alimenta els mateixos Sliders del puzle.
        public void FixaValors(float novaVelocitat, float nouAngle)
        {
            velocitat = Mathf.Clamp(novaVelocitat, 0f, 60f);
            angle = Mathf.Clamp(nouAngle, 0f, 25f);
            if (sliderVelocitat != null) sliderVelocitat.value = velocitat;
            if (sliderAngle != null) sliderAngle.value = angle;
        }

        public void Comprova()
        {
            if (resolt) return;
            float v = sliderVelocitat != null ? sliderVelocitat.value : velocitat;
            float a = sliderAngle != null ? sliderAngle.value : angle;

            if (a >= angleStall)
                Estat("STALL: α ≥ " + angleStall + "° · massa inclinació", false);
            else if (Mathf.Abs(v - velocitatMinima) > tolerancia)
                Estat("Calibratge exacte: revisa la velocitat V", false);
            else if (Mathf.Abs(a - angleObjectiu) > tolerancia)
                Estat("Calibratge exacte: revisa l'angle α", false);
            else
            {
                resolt = true;
                Estat("Vol estabilitzat · Recull el fragment MV!", true);
                // La porta no s'obre directament: cal recollir el fragment i
                // inserir-lo al lector (MVLectorPorta) per fer girar la fulla.
                if (fragmentMV != null)
                {
                    fragmentMV.SetActive(true);
                    MVInteractable inter = fragmentMV.GetComponent<MVInteractable>();
                    if (inter != null) inter.Actiu = true;
                }
            }
        }

        void Estat(string missatge, bool ok)
        {
            if (textEstat != null)
            {
                textEstat.text = missatge;
                textEstat.color = ok ? new Color(0.35f, 0.9f, 0.45f) : new Color(1f, 0.45f, 0.35f);
            }
            OnEstatCanviat?.Invoke(missatge, ok);
        }
    }
}
