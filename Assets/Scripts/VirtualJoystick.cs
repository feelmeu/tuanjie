using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class VirtualJoystick : MonoBehaviour
{
    public static VirtualJoystick Instance { get; private set; }

    [Header("References")]
    [SerializeField] private GameObject joystickPrefab;
    [SerializeField] private Canvas parentCanvas;

    [Header("Settings")]
    [SerializeField] private float joystickRadius = 100f;

    private GameObject currentJoystick;
    private RectTransform joystickBackground;
    private RectTransform joystickKnob;
    private Vector2 inputDirection;
    private bool isTouchActive;

    public Vector2 InputDirection => inputDirection;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Update()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    HandleTouchBegan(touch);
                    break;
                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    HandleTouchMoved(touch);
                    break;
                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    HandleTouchEnded();
                    break;
            }
        }
    }

    void HandleTouchBegan(Touch touch)
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId))
            return;

        if (currentJoystick != null)
            return;

        if (joystickPrefab == null || parentCanvas == null)
            return;

        Vector2 touchPosition = touch.position;
        currentJoystick = Instantiate(joystickPrefab, touchPosition, Quaternion.identity, parentCanvas.transform);

        CanvasScaler canvasScaler = parentCanvas.GetComponent<CanvasScaler>();
        if (canvasScaler != null)
        {
            Vector2 screenResolution = new Vector2(Screen.width, Screen.height);
            Vector2 canvasResolution = canvasScaler.referenceResolution;
            float scaleFactor = canvasScaler.matchWidthOrHeight == 0
                ? screenResolution.x / canvasResolution.x
                : screenResolution.y / canvasResolution.y;

            touchPosition = touchPosition / scaleFactor;
        }

        RectTransform joystickRect = currentJoystick.GetComponent<RectTransform>();
        if (joystickRect != null)
        {
            joystickRect.anchoredPosition = touchPosition;
        }

        joystickBackground = currentJoystick.transform.Find("Background") as RectTransform;
        joystickKnob = currentJoystick.transform.Find("Knob") as RectTransform;

        if (joystickBackground != null && joystickKnob != null)
        {
            joystickRadius = joystickBackground.sizeDelta.x * 0.5f;
        }

        isTouchActive = true;
        inputDirection = Vector2.zero;
    }

    void HandleTouchMoved(Touch touch)
    {
        if (!isTouchActive || currentJoystick == null || joystickKnob == null || joystickBackground == null)
            return;

        Vector2 touchPosition = touch.position;
        Vector2 joystickCenter = joystickBackground.anchoredPosition;
        Vector2 delta = touchPosition - joystickCenter;

        float maxDistance = joystickRadius;
        delta = Vector2.ClampMagnitude(delta, maxDistance);

        joystickKnob.anchoredPosition = delta;

        inputDirection = delta / maxDistance;
    }

    void HandleTouchEnded()
    {
        if (currentJoystick != null)
        {
            Destroy(currentJoystick);
            currentJoystick = null;
            joystickBackground = null;
            joystickKnob = null;
        }

        isTouchActive = false;
        inputDirection = Vector2.zero;
    }
}
