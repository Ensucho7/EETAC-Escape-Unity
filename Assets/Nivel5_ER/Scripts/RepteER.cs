using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// L'azimut que veu el jugador es mesura des del +Z. La cara de la paràbola mira cap al -Z local.
[RequireComponent(typeof(Recorregut))]
[DefaultExecutionOrder(-50)]
public sealed class RepteER : MonoBehaviour
{
    [SerializeField] Transform azimut, elevacio, torre;
    [SerializeField] Camera vista;
    [SerializeField] Renderer receptor;
    [SerializeField] Vector3 balisaLocal = new Vector3(0, 8.71f, 0);
    [SerializeField, Range(.5f, 5)] float tolerancia = 1.8f;
    [SerializeField, Min(.2f)] float tempsEstable = 1.5f;

    [SerializeField, Range(0,1)] float volum = .65f;
    SoAntenaER so;
    Recorregut passeig;
    PantallaER pantalla;
    readonly PanellER panell = new PanellER();
    Quaternion iniciAz, iniciEl, girDesat;
    Vector3 posicioDesada;
    float fovDesat;
    public bool Ajustant { get; private set; }
    public bool Connectat { get; private set; }
    public float Progres { get; private set; }
    public float Azimut { get; private set; }
    public float Elevacio { get; private set; }
    public float ErrorAngular { get; private set; }
    public float Potencia { get; private set; }
    public float Nivell => Mathf.InverseLerp(-100, -35, Potencia);
    public bool Fi { get; private set; }
    public bool EnMarge => ErrorAngular <= tolerancia;
    public Vector3 Balisa => torre.TransformPoint(balisaLocal);
    public Vector3 Centre => azimut.position;
    public Camera Vista => vista;
    public float Distancia => Vector3.Distance(vista.transform.position, Centre);
    public Vector3 Monitor => receptor.transform.TransformPoint(-.10f,1.41f,.116f);
    public Vector3 Porta => azimut.parent.TransformPoint(-2.4f,1.42f,.34f);
    public bool AlMonitor => Vector3.Distance(vista.transform.position,Monitor)<=1.95f;
    public bool APorta => Vector3.Distance(vista.transform.position,Porta)<=1.75f;
    public bool Filtrant {get; private set;}
    public bool Sintonitzat {get; private set;}
    public bool Obert {get; private set;}
    public int CentreMHz {get; private set;}
    public int Banda {get; private set;}
    public int Esquerra => CentreMHz-Banda/2;
    public int Dreta => CentreMHz+Banda/2;
    public bool Complet => Esquerra<=440 && Dreta>=444;
    public bool Net => Dreta<445 && Esquerra>439;
    public bool Validat {get; private set;}
    Vector2 anterior;
    float repeticio;
    public bool AProp => Distancia <= 2.65f ||
        Vector3.Distance(vista.transform.position, receptor.transform.TransformPoint(-.10f, 1.41f, .116f)) <= 2.1f;

    public void Configura(Transform pivot, Transform emissor, Renderer monitor, Camera camera)
    {
        azimut = pivot;
        elevacio = pivot.Find("Elevacio");
        torre = emissor;
        receptor = monitor;
        vista = camera;
    }

    void Awake()
    {
        passeig = GetComponent<Recorregut>();
        iniciAz = azimut.localRotation;
        iniciEl = elevacio.localRotation;
        so = new SoAntenaER(vista);
        pantalla = new PantallaER(receptor);
        Reinicia();
    }

    public void Reinicia()
    {
        if (Ajustant || Filtrant) Surt();
        Obert=Sintonitzat=Validat=false;
        CentreMHz=436;
        Banda=8;
        passeig.enabled=true;
        so.Atura();
        Connectat = false;
        Fi = false;
        Progres = 0;
        Azimut = Mathf.Repeat(iniciAz.eulerAngles.y + 180, 360);
        Elevacio = Mathf.DeltaAngle(0, iniciEl.eulerAngles.x);
        Mesura();
    }

    void Mesura()
    {
        azimut.localRotation = Quaternion.Euler(0, Azimut - 180, 0);
        elevacio.localRotation = Quaternion.Euler(Elevacio, 0, 0);
        ErrorAngular = Vector3.Angle(-elevacio.forward, Balisa - Centre);
        // Model pedagògic de pèrdua per desapuntament. No representa una mesura real.
        float desviacio = ErrorAngular / 2.5f;
        Potencia = Mathf.Max(-100, -35 - 18 * Mathf.Log10(1 + desviacio * desviacio));
        pantalla.Mostra(Nivell, Connectat);
    }

    public void Interactua()
    {
        if (Obert) return;
        if (Filtrant) {
            Validat=true;
            if(Complet && Net) {
                Sintonitzat=true;
                Surt();
                so.Confirma(volum);
                Debug.Log("[ER] Filtre RX correcte");
            } else so.Error(volum);
            return;
        }
        if (Ajustant) { Surt(); return; }
        if (Sintonitzat && APorta) {
            Obert=true;
            passeig.enabled=false;
            so.Connecta(volum);
            Debug.Log("[ER] Porta desbloquejada");
            return;
        }
        if (Connectat && !Sintonitzat && AlMonitor) {
            Filtrant=true;
            Validat=false;
            anterior=Vector2.zero;
            passeig.enabled=false;
            return;
        }
        if (!AProp || Connectat) return;
        Ajustant = true;
        Fi = false;
        passeig.enabled = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        posicioDesada = vista.transform.localPosition;
        girDesat = vista.transform.localRotation;
        fovDesat = vista.fieldOfView;
        // Vista de la torre i la paràbola des del passadís entre els bancs.
        vista.transform.position = azimut.parent.TransformPoint(-1.6f, 1.36f, 3.85f);
        vista.transform.rotation = azimut.parent.rotation * Quaternion.Euler(-5, 51, 0);
        vista.fieldOfView = Mathf.Clamp(Camera.HorizontalToVerticalFieldOfView(84, vista.aspect), 53, 98);
    }

    public void Surt()
    {
        if(Filtrant){
            Filtrant=false;
            passeig.enabled=true;
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
            return;
        }
        if (!Ajustant) return;
        so.Atura(!Connectat);
        Ajustant = false;
        if (!Connectat) Progres = 0;
        vista.transform.SetLocalPositionAndRotation(posicioDesada, girDesat);
        vista.fieldOfView = fovDesat;
        passeig.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Ajusta(Vector2 entrada, bool fi, float segons)
    {
        if (!Ajustant || Connectat) return;
        float azAnterior=Azimut, elAnterior=Elevacio;
        Fi = fi;
        Azimut = Mathf.Repeat(Azimut + Mathf.Clamp(entrada.x,-1,1) * (fi ? 6 : 48) * segons, 360);
        Elevacio = Mathf.Clamp(Elevacio + Mathf.Clamp(entrada.y,-1,1) * (fi ? 3 : 18) * segons, -10, 55);
        Mesura();
        Progres = EnMarge ? Mathf.Min(1, Progres + segons / tempsEstable) : 0;
        if (Progres >= 1)
        {
            Connectat = true;
            so.Confirma(volum);
            pantalla.Mostra(Nivell, true);
        }
        else so.Actualitza(Nivell, Azimut!=azAnterior || Elevacio!=elAnterior, fi, segons, volum);
    }

    public void Filtra(Vector2 entrada,float dt)
    {
        if(!Filtrant) return;
        repeticio-=dt;
        bool canvi=entrada!=anterior;
        anterior=entrada;
        if(entrada==Vector2.zero || (!canvi && repeticio>0)) return;
        repeticio=canvi?.36f:.14f;
        CentreMHz=Mathf.Clamp(CentreMHz+Mathf.RoundToInt(entrada.x),434,446);
        Banda=Mathf.Clamp(Banda+2*Mathf.RoundToInt(entrada.y),2,8);
        Validat=false;
    }

    void Update()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        bool usar = Input.GetKeyDown(KeyCode.E);
        bool sortir = Input.GetKeyDown(KeyCode.Escape);
        bool reinici = Input.GetKeyDown(KeyCode.R);
        bool fi = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        var entrada = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#elif ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return;
        bool usar = k.eKey.wasPressedThisFrame;
        bool sortir = k.escapeKey.wasPressedThisFrame;
        bool reinici = k.rKey.wasPressedThisFrame;
        bool fi = k.shiftKey.isPressed;
        var entrada = new Vector2((k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) -
                                  (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0),
                                  (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) -
                                  (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0));
#else
        bool usar = false, sortir = false, reinici = false, fi = false;
        var entrada = Vector2.zero;
#endif
        if (reinici) { Reinicia(); return; }
        if (sortir && (Ajustant || Filtrant)) { Surt(); return; }
        if (usar) { Interactua(); return; }
        if (Filtrant) Filtra(entrada,Time.deltaTime);
        if (Ajustant) Ajusta(entrada, fi, Mathf.Min(Time.deltaTime, .08f));
    }

    void OnGUI() { if (Event.current.type == EventType.Repaint) panell.Dibuixa(this); }
    void OnDisable() { Surt(); so?.Atura(); }
    void OnDestroy() { so?.Destrueix(); pantalla?.Destrueix(); }
}
