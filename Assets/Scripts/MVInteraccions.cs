using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EETAC;

// Gestiona la interacció en primera persona: apunta amb la mirilla i prem E.
// Ressalta l'objecte apuntat mostra el missatge a la part inferior.
[DefaultExecutionOrder(-90)]
public class MVInteraccions : MonoBehaviour
{
    [SerializeField] Text prompt;
    [SerializeField] float abast = 3.4f;
    [SerializeField] Color colorRessaltat = new Color(1.25f, 1.20f, 1.05f);

    Camera cam;
    MVInteractable actual;
    Renderer[] renderersActual;
    Color[] colorsOriginals;

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ViewportPointToRay(new Vector2(0.5f, 0.5f));
        MVInteractable trobat = null;
        RaycastHit[] hits = Physics.RaycastAll(ray, abast);
        for (int i = 0; i < hits.Length; i++)
        {
            MVInteractable inter = hits[i].transform.GetComponentInParent<MVInteractable>(true);
            if (inter != null && inter.Actiu)
            {
                trobat = inter;
                break;
            }
        }

        if (trobat != actual) CanviaHighlight(trobat);
        if (prompt != null) prompt.text = actual != null ? "E · " + actual.Missatge : "";

        bool panellObert = MVFullaNotes.Oberta || MVCandado.Obert;
        if (!panellObert && actual != null && Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
            actual.Interactua();
    }

    void CanviaHighlight(MVInteractable nou)
    {
        Restaura();
        actual = nou;
        if (actual == null) return;
        renderersActual = actual.GetComponentsInChildren<Renderer>(true);
        colorsOriginals = new Color[renderersActual.Length];
        for (int i = 0; i < renderersActual.Length; i++)
        {
            Material m = renderersActual[i].material; // instància pròpia
            colorsOriginals[i] = m.color;
            m.color = Color.Lerp(m.color, colorRessaltat, 0.35f);
        }
    }

    void Restaura()
    {
        if (renderersActual == null) return;
        for (int i = 0; i < renderersActual.Length; i++)
        {
            if (renderersActual[i] != null && colorsOriginals != null && i < colorsOriginals.Length)
                renderersActual[i].material.color = colorsOriginals[i];
        }
        renderersActual = null;
        colorsOriginals = null;
    }
}
