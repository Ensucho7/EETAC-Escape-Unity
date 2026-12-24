using UnityEngine;
using EETAC;

// Lector al costat de la porta: en inserir-hi el fragment MV obre la fulla.
public class MVLectorPorta : MonoBehaviour
{
    [SerializeField] MVPorta porta;
    [SerializeField] Renderer led;
    [SerializeField] MVSo so;

    void Start()
    {
        MVInteractable inter = GetComponent<MVInteractable>();
        if (inter != null) inter.OnInteract += Insereix;
    }

    void Insereix()
    {
        MVInteractable inter = GetComponent<MVInteractable>();
        if (inter != null) inter.Actiu = false;
        if (led != null)
        {
            Color verd = new Color(0.2f, 0.95f, 0.4f);
            led.material.color = verd;
            if (led.material.HasProperty("_EmissionColor"))
                led.material.SetColor("_EmissionColor", verd * 1.4f);
        }
        if (so != null) so.Porta();
        if (porta != null) porta.Obra();
    }
}
