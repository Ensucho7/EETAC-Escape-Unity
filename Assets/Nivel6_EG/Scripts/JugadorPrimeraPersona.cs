using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EETAC.EG
{
    // Meitat esquerra de la pantalla: joystick. Meitat dreta: mirar.
    // A l'editor també funciona amb WASD i arrossegant el ratolí.
    [RequireComponent(typeof(CharacterController))]
    public class JugadorPrimeraPersona : MonoBehaviour
    {
        [SerializeField] Transform cap;
        [SerializeField] RectTransform joystickBase;
        [SerializeField] RectTransform joystickPalanca;

        [SerializeField] float velocitat = 2.6f;
        [SerializeField] float sensibilitat = 130f;
        [SerializeField] float limitVertical = 75f;

        CharacterController cos;
        Canvas canvas;
        int ditMoure = -1, ditMirar = -1;
        Vector2 origen, repos, moviment;
        float angleX, caiguda;

        void Awake()
        {
            cos = GetComponent<CharacterController>();
            canvas = joystickBase.GetComponentInParent<Canvas>();
            repos = joystickBase.anchoredPosition;
        }

        void OnEnable() => EnhancedTouchSupport.Enable();

        void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            DeixaJoystick();
            ditMirar = -1;
        }

        void Update()
        {
            Vector2 mirar = LlegeixTocs();
            Vector2 direccio = moviment;

            if (Touch.activeTouches.Count == 0)
            {
                direccio += LlegeixTeclat();
                Mouse ratoli = Mouse.current;
                if (ratoli != null && ratoli.leftButton.isPressed) mirar += ratoli.delta.ReadValue();
            }

            Mira(mirar / Screen.height * sensibilitat);
            Mou(Vector2.ClampMagnitude(direccio, 1f));
        }

        Vector2 LlegeixTocs()
        {
            Vector2 mirar = Vector2.zero;
            bool moureViu = false, mirarViu = false;

            foreach (Touch toc in Touch.activeTouches)
            {
                int id = toc.finger.index;
                bool acaba = toc.phase == TouchPhase.Ended || toc.phase == TouchPhase.Canceled;

                if (toc.phase == TouchPhase.Began)
                {
                    if (toc.screenPosition.x < Screen.width * 0.5f && ditMoure < 0) ComencaJoystick(id, toc.screenPosition);
                    else if (ditMirar < 0) ditMirar = id;
                }

                if (acaba) continue;
                if (id == ditMoure) { moureViu = true; MouJoystick(toc.screenPosition); }
                else if (id == ditMirar) { mirarViu = true; mirar += toc.delta; }
            }

            if (!moureViu && ditMoure >= 0) DeixaJoystick();
            if (!mirarViu) ditMirar = -1;
            return mirar;
        }

        static Vector2 LlegeixTeclat()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return Vector2.zero;
            return new Vector2(
                (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
                (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
        }

        void ComencaJoystick(int id, Vector2 pos)
        {
            ditMoure = id;
            origen = pos;
            joystickBase.position = pos;
        }

        void MouJoystick(Vector2 pos)
        {
            float radi = joystickBase.rect.width * 0.5f * canvas.scaleFactor;
            moviment = Vector2.ClampMagnitude((pos - origen) / radi, 1f);
            joystickPalanca.anchoredPosition = moviment * joystickBase.rect.width * 0.5f;
        }

        void DeixaJoystick()
        {
            ditMoure = -1;
            moviment = Vector2.zero;
            if (joystickBase == null) return;
            joystickBase.anchoredPosition = repos;
            joystickPalanca.anchoredPosition = Vector2.zero;
        }

        void Mira(Vector2 graus)
        {
            transform.Rotate(0f, graus.x, 0f);
            angleX = Mathf.Clamp(angleX - graus.y, -limitVertical, limitVertical);
            cap.localRotation = Quaternion.Euler(angleX, 0f, 0f);
        }

        void Mou(Vector2 direccio)
        {
            caiguda = cos.isGrounded ? -1f : caiguda + Physics.gravity.y * Time.deltaTime;
            Vector3 v = (transform.right * direccio.x + transform.forward * direccio.y) * velocitat;
            v.y = caiguda;
            cos.Move(v * Time.deltaTime);
        }
    }
}
