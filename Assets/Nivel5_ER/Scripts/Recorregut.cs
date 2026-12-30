using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Recorregut : MonoBehaviour
{
    [SerializeField] Transform ulls;
    [SerializeField, Range(1, 5)] float velocitat = 2.8f;
    [SerializeField, Range(.1f, 4)] float sensibilitat = 1.8f;
    CharacterController cos;
    float inclinacio;
    Vector3 inici;
    Quaternion orientacio;
    public void CameraInicial(Transform camera) => ulls = camera;
    void Start()
    {
        cos = GetComponent<CharacterController>();
        inici = transform.position;
        orientacio = transform.rotation;
        inclinacio = ulls.localEulerAngles.x;
        Captura(true);
    }
    void Captura(bool activa)
    {
        Cursor.lockState = activa ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !activa;
    }
    void OnDisable() => Captura(false);
    void Update()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape)) Captura(false);
        if (Input.GetMouseButtonDown(0)) Captura(true);
        bool torna = Input.GetKeyDown(KeyCode.R);
        float dx=Input.GetAxisRaw("Mouse X"), dy=Input.GetAxisRaw("Mouse Y");
        float x=Input.GetAxisRaw("Horizontal"), z=Input.GetAxisRaw("Vertical");
#elif ENABLE_INPUT_SYSTEM
        var teclat = UnityEngine.InputSystem.Keyboard.current;
        var ratoli = UnityEngine.InputSystem.Mouse.current;
        if (teclat == null || ratoli == null) return;
        if (teclat.escapeKey.wasPressedThisFrame) Captura(false);
        if (ratoli.leftButton.wasPressedThisFrame) Captura(true);
        bool torna = teclat.rKey.wasPressedThisFrame;
        Vector2 delta=ratoli.delta.ReadValue()*.065f;
        float dx=delta.x, dy=delta.y;
        float x=(teclat.dKey.isPressed || teclat.rightArrowKey.isPressed?1:0) - (teclat.aKey.isPressed || teclat.leftArrowKey.isPressed?1:0);
        float z=(teclat.wKey.isPressed || teclat.upArrowKey.isPressed?1:0) - (teclat.sKey.isPressed || teclat.downArrowKey.isPressed?1:0);
#else
        bool torna=false;
        float dx=0,dy=0,x=0,z=0;
#endif
        if (torna)
        {
            cos.enabled = false;
            transform.SetPositionAndRotation(inici, orientacio);
            cos.enabled = true;
            inclinacio = 6;
            ulls.localRotation = Quaternion.Euler(inclinacio,0,0);
            Captura(true);
            return;
        }
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            transform.Rotate(0, dx * sensibilitat, 0);
            inclinacio = Mathf.Clamp(inclinacio - dy * sensibilitat, -82, 82);
            ulls.localRotation = Quaternion.Euler(inclinacio,0,0);
        }
        Vector3 pas = Vector3.ClampMagnitude(transform.right*x + transform.forward*z, 1);
        cos.Move((pas*velocitat - Vector3.up*2f) * Time.deltaTime);
    }
}
