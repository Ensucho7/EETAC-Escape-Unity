using UnityEngine;
using EETAC;

// Pista llegible: en interactuar-hi obre la fulla de notes corresponent.
public class MVPistaNota : MonoBehaviour
{
    [SerializeField] string titol = "Pista";
    [TextArea] [SerializeField] string cos = "";
    [SerializeField] MVFullaNotes fulla;
    [SerializeField] MVSo so;

    void Start()
    {
        MVInteractable inter = GetComponent<MVInteractable>();
        if (inter != null) inter.OnInteract += Llegeix;
    }

    void Llegeix()
    {
        if (fulla != null) fulla.Mostra(titol, cos);
        if (so != null) so.Clic();
    }
}
