using UnityEngine;
using EETAC;

// Interruptor de la paret: posa en tensió la consola de palanques.
public class MVInterruptor : MonoBehaviour
{
    [SerializeField] MVConsolaVol consola;
    [SerializeField] Transform tecla;
    [SerializeField] Vector3 posicioEncesa = new Vector3(0f, 0f, -0.012f);
    [SerializeField] MVSo so;

    Vector3 repos;
    bool encès;

    void Start()
    {
        repos = tecla != null ? tecla.localPosition : Vector3.zero;
        MVInteractable inter = GetComponent<MVInteractable>();
        if (inter != null) inter.OnInteract += Commuta;
    }

    void Commuta()
    {
        if (encès) return;
        encès = true;
        if (tecla != null) tecla.localPosition = repos + posicioEncesa;
        if (so != null) so.Clic();
        if (consola != null) consola.ActivaAlimentacio();
    }
}
