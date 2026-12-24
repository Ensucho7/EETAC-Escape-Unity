using UnityEngine;

namespace EETAC
{
    // Fulla de porta muntada sobre una bisagra vertical: gira suaument cap a
    // dins de l'aula quan MVVolPuzzle valida les condicions de vol.
    public class MVPorta : MonoBehaviour
    {
        [SerializeField] float angleObert = 100f;
        [SerializeField] float duracio = 1.2f;

        bool oberta;
        float progres;

        public bool Oberta => oberta;

        public void Obra()
        {
            if (oberta) return;
            oberta = true;
            progres = 0f;
        }

        public void Tanca()
        {
            oberta = false;
            progres = 0f;
            transform.localRotation = Quaternion.identity;
        }

        void Start() => Tanca();

        void Update()
        {
            if (!oberta || progres >= 1f) return;
            progres = Mathf.Min(1f, progres + Time.deltaTime / Mathf.Max(0.01f, duracio));
            float suau = progres * progres * (3f - 2f * progres); // smoothstep
            transform.localRotation = Quaternion.Euler(0f, angleObert * suau, 0f);
        }
    }
}
