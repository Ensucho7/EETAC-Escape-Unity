using System;
using UnityEngine;
using UnityEngine.InputSystem;
using EETAC;

// Palanca mecànica 3D: es desllissa per una ranura, es ressalta en apuntar-hi
// i s'ajusta arrossegant amb el clic esquerre o amb la roda del ratolí.
// Mentre s'arrossega es desactiva el JugadorPrimeraPersona perquè la càmera no giri.
public class MVPalanca : MonoBehaviour
{
    [SerializeField] Transform handle;
    [SerializeField] Vector3 direccio = Vector3.right;
    [SerializeField] float cursa = 0.14f;
    [SerializeField] float minim = 0f;
    [SerializeField] float maxim = 60f;
    [SerializeField] float valor = 10f;
    [SerializeField] Color colorNormal = new Color(0.25f, 0.5f, 0.85f);
    [SerializeField] Color colorRessaltat = new Color(0.55f, 0.8f, 1f);

    public event Action<float> OnCanvi;
    public float Valor => valor;

    Renderer handleRenderer;
    Vector3 origen;
    Vector3 eix;
    Vector3 eixMon;
    bool arrossegant;
    JugadorPrimeraPersona jugador;
    Camera cam;

    void Awake()
    {
        if (handle == null) handle = transform;
        handleRenderer = handle.GetComponentInChildren<Renderer>(true);
        origen = handle.localPosition;
        eix = direccio.normalized;
        eixMon = transform.TransformDirection(eix);
        jugador = UnityEngine.Object.FindAnyObjectByType<JugadorPrimeraPersona>();
        cam = Camera.main;
        AplicaValor(valor);
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || handle == null) return;
        if (jugador == null) jugador = UnityEngine.Object.FindAnyObjectByType<JugadorPrimeraPersona>();

        bool hover = false;
        Vector2 punter = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        Ray ray = cam.ScreenPointToRay(punter);
        if (Physics.Raycast(ray, out RaycastHit hit))
            hover = hit.transform == handle || hit.transform.IsChildOf(handle);

        if (handleRenderer != null)
        {
            Color c = (hover || arrossegant) ? colorRessaltat : colorNormal;
            if (handleRenderer.material.color != c) handleRenderer.material.color = c;
        }

        if (Mouse.current == null) return;
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (hover && !arrossegant && Mathf.Abs(scroll) > 0.01f)
            AplicaValor(valor + Mathf.Sign(scroll) * (maxim - minim) / 30f);

        if (arrossegant)
        {
            if (!Mouse.current.leftButton.isPressed)
            {
                arrossegant = false;
                if (jugador != null) jugador.enabled = true;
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
        else if (hover && Mouse.current.leftButton.wasPressedThisFrame)
        {
            arrossegant = true;
            if (jugador != null) jugador.enabled = false;
        }
    }

    void OnDisable()
    {
        if (arrossegant && jugador != null) jugador.enabled = true;
        arrossegant = false;
    }

    public void AplicaValor(float nou)
    {
        valor = Mathf.Clamp(nou, minim, maxim);
        if (handle != null)
        {
            float t = maxim > minim ? (valor - minim) / (maxim - minim) : 0f;
            handle.localPosition = origen + eix * ((t - 0.5f) * cursa);
        }
        OnCanvi?.Invoke(valor);
    }
}
