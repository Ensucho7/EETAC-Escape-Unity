using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EETAC;

// Candado de 3 xifres del calaix del pupitre: codi = V mínima (028).
// En encertar-lo el calaix llisca cap al jugador i habilita la nota interior.
public class MVCandado : MonoBehaviour
{
    [SerializeField] GameObject panell;
    [SerializeField] Text display;
    [SerializeField] string codi = "028";
    [SerializeField] Transform calaix;
    [SerializeField] Vector3 desplaçamentObert = new Vector3(0f, 0f, -0.22f);
    [SerializeField] MVInteractable notaInterior;
    [SerializeField] MVSo so;
    [SerializeField] float duracio = 0.6f;

    Vector3 repos;
    string entrat = "";
    bool resolt, animant;
    float t;
    public static bool Obert { get; private set; }

    void Start()
    {
        repos = calaix != null ? calaix.localPosition : Vector3.zero;
        Tanca();
        MVInteractable inter = GetComponent<MVInteractable>();
        if (inter != null) inter.OnInteract += ObraPanell;
    }

    public void ObraPanell()
    {
        if (resolt) return;
        Obert = true;
        entrat = "";
        if (panell != null) panell.SetActive(true);
        ActualitzaDisplay();
        if (so != null) so.Clic();
    }

    public void Tanca()
    {
        Obert = false;
        if (panell != null) panell.SetActive(false);
    }

    public void PremDigit(string d)
    {
        if (entrat.Length >= codi.Length) return;
        entrat += d;
        ActualitzaDisplay();
        if (so != null) so.Clic();
        if (entrat.Length == codi.Length) Comprova();
    }

    public void Esborra()
    {
        entrat = "";
        ActualitzaDisplay();
        if (so != null) so.Clic();
    }

    void Comprova()
    {
        if (entrat == codi)
        {
            resolt = true;
            Tanca();
            animant = true;
            t = 0f;
            if (notaInterior != null) notaInterior.Actiu = true;
            if (so != null) so.Confirmacio();
            if (display != null) display.text = "OBERT";
        }
        else
        {
            if (so != null) so.Stall();
            entrat = "";
            ActualitzaDisplay();
        }
    }

    void ActualitzaDisplay()
    {
        if (display != null) display.text = entrat.PadRight(codi.Length, '_');
    }

    void Update()
    {
        if (animant && calaix != null)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.01f, duracio));
            float suau = t * t * (3f - 2f * t);
            calaix.localPosition = repos + desplaçamentObert * suau;
            if (t >= 1f) animant = false;
        }
        if (!Obert || Keyboard.current == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame) Tanca();
        if (Keyboard.current.backspaceKey.wasPressedThisFrame) Esborra();
        Key[] digits = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
                         Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        for (int n = 0; n <= 9; n++)
            if (Keyboard.current[digits[n]].wasPressedThisFrame) { PremDigit(n.ToString()); break; }
    }
}
