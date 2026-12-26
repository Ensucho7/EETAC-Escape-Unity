using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EETAC;

// Consola física diegètica: connecta les dues palanques 3D amb MVVolPuzzle,
// actualitza els displays, el manòmetre de sustentació, el LED, el so i el botó.
// Roman sense energia fins que s'acciona l'interruptor de la paret.
public class MVConsolaVol : MonoBehaviour
{
    [SerializeField] MVPalanca palancaVelocitat;
    [SerializeField] MVPalanca palancaAngle;
    [SerializeField] Text displayVelocitat;
    [SerializeField] Text displayAngle;
    [SerializeField] Text displayEstat;
    [SerializeField] MVManometre manometre;
    [SerializeField] MVSo so;
    [SerializeField] Renderer led;
    [SerializeField] Renderer ledPorta;
    [SerializeField] Transform boto;
    [SerializeField] MVVolPuzzle puzzle;
    [SerializeField] Color ledApagada = new Color(0.08f, 0.09f, 0.10f);
    [SerializeField] Color ledEspera = new Color(0.85f, 0.18f, 0.15f);
    [SerializeField] Color ledError = new Color(1f, 0.28f, 0.18f);
    [SerializeField] Color ledOk = new Color(0.2f, 0.95f, 0.4f);

    Material ledMat;
    Material ledPortaMat;
    Vector3 botoRepos;
    float botoTemporitzador;
    Camera cam;
    bool alimentada;
    bool stallAnterior;
    bool soConfirmat;

    void Start()
    {
        cam = Camera.main;
        if (led != null) ledMat = led.material;
        if (ledPorta != null) ledPortaMat = ledPorta.material;
        if (boto != null) botoRepos = boto.localPosition;

        if (palancaVelocitat != null)
            palancaVelocitat.OnCanvi += _ => { if (alimentada) { ActualitzaDisplays(); SincronitzaPuzle(); } };
        if (palancaAngle != null)
            palancaAngle.OnCanvi += _ => { if (alimentada) { ActualitzaDisplays(); SincronitzaPuzle(); } };
        if (puzzle != null) puzzle.OnEstatCanviat += ActualitzaEstat;

        alimentada = false;
        if (palancaVelocitat != null) palancaVelocitat.enabled = false;
        if (palancaAngle != null) palancaAngle.enabled = false;
        if (displayVelocitat != null) displayVelocitat.text = "--.- m/s";
        if (displayAngle != null) displayAngle.text = "--,-°";
        if (displayEstat != null) displayEstat.text = "SENSE ENERGIA";
        AplicaColorLed(ledMat, ledApagada);
        AplicaColorLed(ledPortaMat, ledApagada);
        if (manometre != null) manometre.Actualitza(0f, 0f);
        if (so != null) so.ActivaZumbit(false);
    }

    // Accionat per MVInterruptor: desperta la consola i les palanques.
    public void ActivaAlimentacio()
    {
        if (alimentada) return;
        alimentada = true;
        if (palancaVelocitat != null) palancaVelocitat.enabled = true;
        if (palancaAngle != null) palancaAngle.enabled = true;
        if (so != null) { so.Clic(); so.ActivaZumbit(true); }
        ActualitzaDisplays();
        SincronitzaPuzle();
        ActualitzaEstat("AJUSTA I PROVA", false);
    }

    void Update()
    {
        if (botoTemporitzador > 0f)
        {
            botoTemporitzador -= Time.deltaTime;
            if (boto != null && botoTemporitzador <= 0f) boto.localPosition = botoRepos;
        }

        if (!alimentada || cam == null || boto == null || Mouse.current == null) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit) &&
            (hit.transform == boto || hit.transform.IsChildOf(boto)))
        {
            boto.localPosition = botoRepos - Vector3.up * 0.012f;
            botoTemporitzador = 0.12f;
            if (so != null) so.Clic();
            if (puzzle != null) puzzle.Comprova();
        }
    }

    void SincronitzaPuzle()
    {
        if (puzzle == null) return;
        float v = palancaVelocitat != null ? palancaVelocitat.Valor : 10f;
        float a = palancaAngle != null ? palancaAngle.Valor : 0f;
        puzzle.FixaValors(v, a);
        if (manometre != null) manometre.Actualitza(v, a);

        // Pitido de pèrdua només en entrar a la zona de stall (no cada frame).
        bool stall = a >= 15f && !puzzle.Resolt;
        if (stall && !stallAnterior && so != null) so.Stall();
        stallAnterior = stall;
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
        if (!alimentada) return;
        if (displayEstat != null)
            displayEstat.text = ok ? "VOL ESTABILITZAT" :
                missatge.Contains("STALL") ? "PÈRDUA (STALL)" :
                missatge.Contains("exacte") ? "VALOR EXACTE REQUERIT" : "AJUSTA I PROVA";

        Color c = ok ? ledOk : missatge.Contains("STALL") ? ledError : ledEspera;
        AplicaColorLed(ledMat, c);
        AplicaColorLed(ledPortaMat, c);
        if (ok && !soConfirmat)
        {
            soConfirmat = true;
            if (so != null) so.Confirmacio();
        }
    }

    static void AplicaColorLed(Material mat, Color c)
    {
        if (mat == null) return;
        mat.color = c;
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", c * 1.4f);
    }
}
