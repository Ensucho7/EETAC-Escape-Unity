using System;
using UnityEngine;

namespace EETAC
{
    // Objecte interactiu amb la tecla E quan s'hi apunta amb la mirilla.
    public class MVInteractable : MonoBehaviour
    {
        [SerializeField] string missatge = "Interactuar";
        [SerializeField] bool actiuInicial = true;

        bool actiu;
        public event Action OnInteract;
        public string Missatge => missatge;
        public bool Actiu { get => actiu; set => actiu = value; }

        void Awake() => actiu = actiuInicial;

        public void Interactua() => OnInteract?.Invoke();
    }
}
