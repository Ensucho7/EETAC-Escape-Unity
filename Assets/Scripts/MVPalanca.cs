using System;
using UnityEngine;
using UnityEngine.InputSystem;
using EETAC;

// Palanca mecànica 3D: es desllissa per una ranura, es ressalta en apuntar-hi
// i s'ajusta arrossegant amb el clic esquerre o amb la roda del ratolí.
// El clic es detecta per esdeveniment (InputAction) per no perdre's entre frames,
// i es desactiva el JugadorPrimeraPersona mentre s'arrossega perquè la càmera no giri.
[DefaultExecutionOrder(-100)]
public class MVPalanca : MonoBehaviour
{
    [SerializeField] Transform handle;
    [SerializeField] Vector3 direccio = Vector3.right;
    [SerializeField] float cursa = 0.14f;
    [SerializeField] float minim = 0f;
    [SerializeField] float maxim = 60f;
    [SerializeField] float valor = 10f;
    [SerializeField] float pas = 0.1f; // precisió d'un decimal per al calibratge exacte
    [SerializeField] Color colorNormal = new Color(0.25f, 0.5f, 0.85f);
    [SerializeField] Color colorRessaltat = new Color(0.55f, 0.8f, 1f);

    public event Action<float> OnCanvi;
    public float Valor => valor;

    Renderer handleRenderer;
    Vector3 origen;
    Vector3 eix;
    Vector3 eixMon;
    InputAction clic;
    bool arrossegant;
    JugadorPrimeraPersona jugador;
    Camera cam;

    void Awake()
    {
        if (handle == null) handle = transform;
        handleRenderer = handle.GetComponentInChildren<Renderer>(true);
        if (handleRenderer != null) handleRenderer.material = handleRenderer.material; // instància pròpia
        origen = handle.localPosition;
        eix = direccio.normalized;
        eixMon = transform.TransformDirection(eix);
        jugador = UnityEngine.Object.FindAnyObjectByType<JugadorPrimeraPersona>();
        cam = Camera.main;

        clic = new InputAction("ClicPalanca", InputActionType.Button, "<Mouse>/leftButton");
        clic.performed += _ => ProvaComencar();
        clic.Enable();

        AplicaValor(valor);
    }

    void OnDestroy()
    {
        if (clic != null)
        {
            clic.Disable();
            clic.Dispose();
        }
        AlliberaJugador();
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || handle == null) return;
        if (jugador == null) jugador = UnityEngine.Object.FindAnyObjectByType<JugadorPrimeraPersona>();

        bool hover = ApuntaHandle();
        if (handleRenderer != null)
        {
            Color c = (hover || arrossegant) ? colorRessaltat : colorNormal;
            if (handleRenderer.material.color != c) handleRenderer.material.color = c;
        }

        if (Mouse.current == null) return;

        // Roda del ratolí per ajustar fins i tot sense arrossegar.
        if (hover && !arrossegant)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                AplicaValor(valor + Mathf.Sign(scroll) * pas * 10f);
        }

        if (arrossegant)
        {
            if (!Mouse.current.leftButton.isPressed)
            {
                AlliberaJugador();
                return;
            }
            // Projecta el moviment del ratolí sobre l'eix de la ranura en pantalla.
            Vector3 a = cam.WorldToScreenPoint(handle.position - eixMon * cursa * 0.5f);
            Vector3 b = cam.WorldToScreenPoint(handle.position + eixMon * cursa * 0.5f);
            Vector2 eixPantalla = (Vector2)b - (Vector2)a;
            float llarg = eixPantalla.magnitude;
            if (llarg > 1f)
            {
                float delta = Vector2.Dot(Mouse.current.delta.ReadValue(), eixPantalla / llarg)
                              / llarg * (maxim - minim);
                AplicaValor(valor + delta);
            }
        }
    }

    void ProvaComencar()
    {
        if (arrossegant || !ApuntaHandle()) return;
        arrossegant = true;
        if (jugador == null) jugador = UnityEngine.Object.FindAnyObjectByType<JugadorPrimeraPersona>();
        if (jugador != null) jugador.enabled = false;
    }

    void AlliberaJugador()
    {
        arrossegant = false;
        if (jugador != null) jugador.enabled = true;
    }

    // Accepta qualsevol col·lisionador de l'empunyadura (inclosa la zona de clic ampliada)
    // encara que un bord prim de la consola quedi davant del raig, però no a través d'una paret.
    bool ApuntaHandle()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || handle == null || Mouse.current == null) return false;
        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit[] hits = Physics.RaycastAll(ray, 6f);
        if (hits.Length == 0) return false;
        float primera = hits[0].distance;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].distance > primera + 0.20f) break;
            Transform t = hits[i].transform;
            if (t == handle || t.IsChildOf(handle)) return true;
        }
        return false;
    }

    void OnEnable()
    {
        if (clic != null) clic.Enable();
    }

    void OnDisable()
    {
        if (clic != null) clic.Disable();
        AlliberaJugador();
    }

    public void AplicaValor(float nou)
    {
        valor = Mathf.Clamp(nou, minim, maxim);
        if (pas > 0f) valor = Mathf.Round(valor / pas) * pas;
        valor = Mathf.Clamp(valor, minim, maxim);
        if (handle != null)
        {
            float t = maxim > minim ? (valor - minim) / (maxim - minim) : 0f;
            handle.localPosition = origen + eix * ((t - 0.5f) * cursa);
        }
        OnCanvi?.Invoke(valor);
    }
}
