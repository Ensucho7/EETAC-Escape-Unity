using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EETAC
{
    // Fulla de quadern llegible en pantalla quan s'obre una pista.
    public class MVFullaNotes : MonoBehaviour
    {
        [SerializeField] GameObject fulla;
        [SerializeField] Text titol;
        [SerializeField] Text cos;
        [SerializeField] Text peu;

        public static bool Oberta { get; private set; }

        void Start() => Tanca();

        public void Mostra(string cap, string text)
        {
            Oberta = true;
            if (fulla != null) fulla.SetActive(true);
            if (titol != null) titol.text = cap;
            if (cos != null) cos.text = text;
            if (peu != null) peu.text = "Prem E o ESC per tancar";
        }

        public void Tanca()
        {
            Oberta = false;
            if (fulla != null) fulla.SetActive(false);
        }

        void Update()
        {
            if (!Oberta || Keyboard.current == null) return;
            if (Keyboard.current.eKey.wasPressedThisFrame ||
                Keyboard.current.escapeKey.wasPressedThisFrame ||
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))
                Tanca();
        }
    }
}
