using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EETAC;

// Consola física diegètica: connecta les dues palanques 3D amb MVVolPuzzle,
// actualitza els displays digitals, el LED d'estat i el botó «PROVA DE VOL».
public class MVConsolaVol : MonoBehaviour
{
    [SerializeField] MVPalanca palancaVelocitat;
    [SerializeField] MVPalanca palancaAngle;
    [SerializeField] Text displayVelocitat;
    [SerializeField] Text displayAngle;
    [SerializeField] Text displayEstat;
    [SerializeField] Renderer led;
    [SerializeField] Renderer ledPorta;
    [SerializeField] Transform boto;
    [SerializeField] MVVolPuzzle puzzle;
    [SerializeField] Color ledEspera = new Color(0.85f, 0.18f, 0.15f);
    [SerializeField] Color ledError = new Color(1f, 0.28f, 0.18f);
    [SerializeField] Color ledOk = new Color(0.2f, 0.95f, 0.4f);

    Material ledMat;
    Material ledPortaMat;
    Vector3 botoRepos;
    float botoTemporitzador;
    Camera cam;

    void Start()
    {
        cam = Camera.main;
        if (led != null) ledMat = led.material;
        if (ledPorta != null) ledPortaMat = ledPorta.material;
        if (boto != null) botoRepos = boto.localPosition;

        if (palancaVelocitat != null)
        {
            palancaVelocitat.OnCanvi += v =>
            {
                ActualitzaDisplays();
                SincronitzaPuzle();
            };
        }
        if (palancaAngle != null)
        {
            palancaAngle.OnCanvi += a =>
            {
                ActualitzaDisplays();
                SincronitzaPuzle();
            };
        }
        if (puzzle != null) puzzle.OnEstatCanviat += ActualitzaEstat;

        SincronitzaPuzle();
        ActualitzaDisplays();
        ActualitzaEstat("ESPERA", false);
    }

    void Update()
    {
        if (botoTemporitzador > 0f)
        {
            botoTemporitzador -= Time.deltaTime;
            if (boto != null && botoTemporitzador <= 0f) boto.localPosition = botoRepos;
        }

        if (cam == null || boto == null || Mouse.current == null) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit) &&
            (hit.transform == boto || hit.transform.IsChildOf(boto)))
        {
            boto.localPosition = botoRepos - Vector3.up * 0.012f;
            botoTemporitzador = 0.12f;
            if (puzzle != null) puzzle.Comprova();
        }
    }

    void SincronitzaPuzle()
    {
        if (puzzle == null) return;
        float v = palancaVelocitat != null ? palancaVelocitat.Valor : 10f;
        float a = palancaAngle != null ? palancaAngle.Valor : 0f;
        puzzle.FixaValors(v, a);
    }

    void ActualitzaDisplays()
    {
        if (displayVelocitat != null && palancaVelocitat != null)
            displayVelocitat.text = palancaVelocitat.Valor.ToString("0.0") + " m/s";
        if (displayAngle != null && palancaAngle != null)
            displayAngle.text = palancaAngle.Valor.ToString("0.0") + "°";
    }

    void ActualitzaEstat(string missatge, bool ok)
    {
        if (displayEstat != null)
            displayEstat.text = ok ? "VOL ESTABILITZAT" :
                missatge.Contains("STALL") ? "PÈRDUA (STALL)" : "AJUSTA I PROVA";

        Color c = ok ? ledOk : missatge.Contains("STALL") ? ledError : ledEspera;
        AplicaColorLed(ledMat, c);
        AplicaColorLed(ledPortaMat, c);
    }

    static void AplicaColorLed(Material mat, Color c)
    {
        if (mat == null) return;
        mat.color = c;
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", c * 1.4f);
    }
}
