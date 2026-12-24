using UnityEngine;
using EETAC;

// Fragment MV: apareix en resoldre el vol, es recull amb E i habilita el lector de la porta.
public class MVFragment : MonoBehaviour
{
    [SerializeField] MVInteractable lector;
    [SerializeField] MVSo so;

    void Start()
    {
        MVInteractable inter = GetComponent<MVInteractable>();
        if (inter != null) inter.OnInteract += Recollir;
    }

    void Recollir()
    {
        gameObject.SetActive(false);
        if (lector != null) lector.Actiu = true;
        if (so != null) so.Confirmacio();
    }
}
