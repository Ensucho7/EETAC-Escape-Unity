using UnityEngine;

namespace EETAC
{
    // Manòmetre analògic de sustentació L (0..6000 N) amb marca verda a W = 4000 N.
    public class MVManometre : MonoBehaviour
    {
        [SerializeField] Transform agulla;
        [SerializeField] float angleMin = -130f;
        [SerializeField] float angleMax = 130f;
        [SerializeField] float escalaMaxima = 6000f;

        public void Actualitza(float velocitat, float angle)
        {
            if (agulla == null) return;
            float cl = 2f * Mathf.PI * angle * Mathf.Deg2Rad; // C_L ≈ 2π·α (α en rad)
            float l = 0.5f * 1.225f * velocitat * velocitat * 16f * cl;
            float t = Mathf.Clamp01(l / escalaMaxima);
            // L=0 a +130° (baix-esquerra) → L=màxim a -130° (baix-dreta), sentit horari.
            agulla.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(angleMax, angleMin, t));
        }
    }
}
