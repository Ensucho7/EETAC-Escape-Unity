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
        int frameObertura = -1;

        // La fulla neix inactiva des de MVNivellSetup: no cal tancar-la a Start(),
        // perquè Start() s'executaria en activar-la per primer cop i la tancaria.

        public void Mostra(string cap, string text)
        {
            Oberta = true;
            frameObertura = Time.frameCount;
            if (fulla != null) fulla.SetActive(true);
            if (titol != null) titol.text = cap;
            if (cos != null) cos.text = text;
            if (peu != null) peu.text = "Prem E o ESC per tancar";
        }

        public void Tanca()
        {
            Oberta = false;
            frameObertura = -1;
            if (fulla != null) fulla.SetActive(false);
        }

        void Update()
        {
            if (!Oberta || Keyboard.current == null) return;
            // Ignora la pulsació d'E que acaba d'obrir la fulla (MVInteraccions
            // s'executa abans i, sense aquest guard, la tancaria al mateix frame).
            if (Time.frameCount == frameObertura) return;
            if (Keyboard.current.eKey.wasPressedThisFrame ||
                Keyboard.current.escapeKey.wasPressedThisFrame ||
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))
                Tanca();
        }
    }
}
